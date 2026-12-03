using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Hydra.Kernel
{
    public class CryptoVaultService
    {
        private const int SaltSize = 16;
        private const int IvSize = 16;
        private const int HmacSize = 32;
        private const int KeySize = 32;
        private const int Iterations = 480000;

        public string VaultDirectory { get; }
        public string VaultFilePath => Path.Combine(VaultDirectory, "auth.vault");
        public bool HasVault => File.Exists(VaultFilePath);

        public CryptoVaultService()
        {
            VaultDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Hydra");
        }

        public static string GenerateStrongPassword(int length = 16)
        {
            if (length < 8) length = 8;
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lower = "abcdefghijkmnopqrstuvwxyz";
            const string digits = "23456789";
            const string symbols = "!@#$%&*-_+=";
            string all = upper + lower + digits + symbols;

            char[] chars = new char[length];
            byte[] buf = new byte[length * 2];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(buf);
            }

            chars[0] = upper[buf[0] % upper.Length];
            chars[1] = lower[buf[1] % lower.Length];
            chars[2] = digits[buf[2] % digits.Length];
            chars[3] = symbols[buf[3] % symbols.Length];

            for (int i = 4; i < length; i++)
                chars[i] = all[buf[i] % all.Length];

            for (int i = length - 1; i > 0; i--)
            {
                int j = buf[length + i] % (i + 1);
                char tmp = chars[i];
                chars[i] = chars[j];
                chars[j] = tmp;
            }

            return new string(chars);
        }

        public List<string> BuildStargateChevronSequence(string username, string password)
        {
            var glyphs = new List<string>();
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes($"{username.Trim().ToLowerInvariant()}::{password}"));
                for (int i = 0; i < 8; i++)
                {
                    ushort addr = BitConverter.ToUInt16(hash, i * 2);
                    glyphs.Add($"0x{addr:X4}");
                }
            }
            return glyphs;
        }

        private byte[] DeriveKey(string password, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
            {
                return kdf.GetBytes(KeySize);
            }
        }

        public void EncryptBytesToFile(byte[] plainBytes, string outputPath, string password)
        {
            byte[] salt = new byte[SaltSize];
            byte[] iv = new byte[IvSize];

            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
                rng.GetBytes(iv);
            }

            byte[] masterKey = DeriveKey(password, salt);
            byte[] cipherBytes;

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = masterKey;
                aes.IV = iv;

                using (var encryptor = aes.CreateEncryptor())
                {
                    cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
                }
            }

            byte[] payload = new byte[SaltSize + IvSize + cipherBytes.Length];
            Buffer.BlockCopy(salt, 0, payload, 0, SaltSize);
            Buffer.BlockCopy(iv, 0, payload, SaltSize, IvSize);
            Buffer.BlockCopy(cipherBytes, 0, payload, SaltSize + IvSize, cipherBytes.Length);

            byte[] hmac;
            using (var hmacSha256 = new HMACSHA256(masterKey))
            {
                hmac = hmacSha256.ComputeHash(payload);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
            {
                fs.Write(payload, 0, payload.Length);
                fs.Write(hmac, 0, hmac.Length);
            }
        }

        public byte[] DecryptFileToBytes(string encryptedPath, string password)
        {
            byte[] fileData = File.ReadAllBytes(encryptedPath);
            int headerAndHmacLen = SaltSize + IvSize + HmacSize;

            if (fileData.Length <= headerAndHmacLen)
                throw new CryptographicException("Invalid or corrupted vault file.");

            int payloadLen = fileData.Length - HmacSize;
            byte[] payload = new byte[payloadLen];
            byte[] storedHmac = new byte[HmacSize];

            Buffer.BlockCopy(fileData, 0, payload, 0, payloadLen);
            Buffer.BlockCopy(fileData, payloadLen, storedHmac, 0, HmacSize);

            byte[] salt = new byte[SaltSize];
            byte[] iv = new byte[IvSize];
            int cipherLen = payloadLen - SaltSize - IvSize;
            byte[] cipherBytes = new byte[cipherLen];

            Buffer.BlockCopy(payload, 0, salt, 0, SaltSize);
            Buffer.BlockCopy(payload, SaltSize, iv, 0, IvSize);
            Buffer.BlockCopy(payload, SaltSize + IvSize, cipherBytes, 0, cipherLen);

            byte[] masterKey = DeriveKey(password, salt);

            using (var hmacSha256 = new HMACSHA256(masterKey))
            {
                byte[] computedHmac = hmacSha256.ComputeHash(payload);
                if (!FixedTimeEquals(storedHmac, computedHmac))
                    throw new CryptographicException("Authentication failed: invalid credentials.");
            }

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = masterKey;
                aes.IV = iv;

                using (var decryptor = aes.CreateDecryptor())
                {
                    return decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
                }
            }
        }

        private void EnsureUsersTable(SQLiteConnection conn)
        {
            string createSql = @"
                CREATE TABLE IF NOT EXISTS utilizadores (
                    utilizador_id INTEGER PRIMARY KEY AUTOINCREMENT,
                    username      TEXT NOT NULL UNIQUE,
                    nome_exibicao TEXT NOT NULL,
                    perfil        TEXT NOT NULL DEFAULT 'su',
                    ativo         INTEGER NOT NULL DEFAULT 1,
                    ultimo_login  TEXT,
                    avatar_path   TEXT
                );";
            using (var cmd = new SQLiteCommand(createSql, conn))
            {
                cmd.ExecuteNonQuery();
            }

            try
            {
                using (var alterCmd = new SQLiteCommand("ALTER TABLE utilizadores ADD COLUMN avatar_path TEXT;", conn))
                {
                    alterCmd.ExecuteNonQuery();
                }
            }
            catch { }
        }

        private static string GetAccessProfileDbPath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "HydraOS", "Docs", "USR", "USR-0001_PROFILE_DOSSIER.accdb");
        }

        public string GetUserAvatarPath(string username, string sqlitePath)
        {
            string foundPath = null;

            if (File.Exists(sqlitePath) && !string.IsNullOrWhiteSpace(username))
            {
                string connString = $"Data Source={sqlitePath};Version=3;";
                using (var conn = new SQLiteConnection(connString))
                {
                    conn.Open();
                    EnsureUsersTable(conn);
                    using (var cmd = new SQLiteCommand("SELECT avatar_path FROM utilizadores WHERE LOWER(username) = LOWER(@usr) LIMIT 1;", conn))
                    {
                        cmd.Parameters.AddWithValue("@usr", username.Trim());
                        object val = cmd.ExecuteScalar();
                        if (val != null && val != DBNull.Value)
                            foundPath = val.ToString();
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(foundPath) && File.Exists(foundPath))
                return foundPath;

            string accdbPath = GetAccessProfileDbPath();
            if (File.Exists(accdbPath))
            {
                try
                {
                    string oleConnStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accdbPath};";
                    using (var oleConn = new System.Data.OleDb.OleDbConnection(oleConnStr))
                    {
                        oleConn.Open();
                        var tables = oleConn.GetOleDbSchemaTable(System.Data.OleDb.OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
                        if (tables != null && tables.Rows.Count > 0)
                        {
                            string tbl = tables.Rows[0]["TABLE_NAME"].ToString();
                            var cols = oleConn.GetOleDbSchemaTable(System.Data.OleDb.OleDbSchemaGuid.Columns, new object[] { null, null, tbl, null });
                            string picCol = null;
                            if (cols != null)
                            {
                                foreach (System.Data.DataRow r in cols.Rows)
                                {
                                    string cName = r["COLUMN_NAME"].ToString();
                                    if (cName.IndexOf("foto", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        cName.IndexOf("photo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        cName.IndexOf("avatar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        cName.IndexOf("pic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        cName.IndexOf("imagem", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        picCol = cName;
                                        break;
                                    }
                                }
                            }

                            if (!string.IsNullOrEmpty(picCol))
                            {
                                using (var cmd = new System.Data.OleDb.OleDbCommand($"SELECT TOP 1 [{picCol}] FROM [{tbl}] WHERE [{picCol}] IS NOT NULL;", oleConn))
                                {
                                    object val = cmd.ExecuteScalar();
                                    string accPath = val?.ToString();
                                    if (!string.IsNullOrWhiteSpace(accPath) && File.Exists(accPath))
                                        return accPath;
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            return foundPath;
        }

        public string SaveUserAvatarPath(string username, string sourceImagePath, string sqlitePath)
        {
            if (string.IsNullOrWhiteSpace(sourceImagePath) || !File.Exists(sourceImagePath)) return null;

            string avatarsDir = Path.Combine(VaultDirectory, "avatars");
            Directory.CreateDirectory(avatarsDir);
            string ext = Path.GetExtension(sourceImagePath);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".png";
            string cleanUser = string.IsNullOrWhiteSpace(username) ? "user" : username.Trim().ToLowerInvariant();
            string destPath = Path.Combine(avatarsDir, $"{cleanUser}_avatar{ext}");

            if (!Path.GetFullPath(sourceImagePath).Equals(Path.GetFullPath(destPath), StringComparison.OrdinalIgnoreCase))
                File.Copy(sourceImagePath, destPath, true);

            if (File.Exists(sqlitePath))
            {
                string connString = $"Data Source={sqlitePath};Version=3;";
                using (var conn = new SQLiteConnection(connString))
                {
                    conn.Open();
                    EnsureUsersTable(conn);
                    string sql = @"
                        INSERT INTO utilizadores (username, nome_exibicao, perfil, ativo, avatar_path)
                        VALUES (@usr, @usr, 'su', 1, @av)
                        ON CONFLICT(username) DO UPDATE SET
                            avatar_path = excluded.avatar_path;";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@usr", cleanUser);
                        cmd.Parameters.AddWithValue("@av", destPath);
                        cmd.ExecuteNonQuery();
                    }
                }
            }

            string accdbPath = GetAccessProfileDbPath();
            if (File.Exists(accdbPath))
            {
                try
                {
                    string oleConnStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accdbPath};";
                    using (var oleConn = new System.Data.OleDb.OleDbConnection(oleConnStr))
                    {
                        oleConn.Open();
                        var tables = oleConn.GetOleDbSchemaTable(System.Data.OleDb.OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
                        if (tables != null && tables.Rows.Count > 0)
                        {
                            string tbl = tables.Rows[0]["TABLE_NAME"].ToString();
                            var cols = oleConn.GetOleDbSchemaTable(System.Data.OleDb.OleDbSchemaGuid.Columns, new object[] { null, null, tbl, null });
                            string picCol = null;
                            if (cols != null)
                            {
                                foreach (System.Data.DataRow r in cols.Rows)
                                {
                                    string cName = r["COLUMN_NAME"].ToString();
                                    if (cName.IndexOf("foto", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        cName.IndexOf("photo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        cName.IndexOf("avatar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        cName.IndexOf("pic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        cName.IndexOf("imagem", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        picCol = cName;
                                        break;
                                    }
                                }
                            }

                            if (!string.IsNullOrEmpty(picCol))
                            {
                                using (var cmd = new System.Data.OleDb.OleDbCommand($"UPDATE [{tbl}] SET [{picCol}] = ?;", oleConn))
                                {
                                    cmd.Parameters.AddWithValue("@p1", destPath);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            return destPath;
        }



        public void InitializeFirstSuperUser(string username, string password, string sqlitePath)
        {
            string cleanUser = username.Trim();

            var payloadObj = new JObject
            {
                ["username"] = cleanUser,
                ["role"] = "su",
                ["created_at"] = DateTime.UtcNow.ToString("o")
            };
            byte[] plainBytes = Encoding.UTF8.GetBytes(payloadObj.ToString(Formatting.None));
            EncryptBytesToFile(plainBytes, VaultFilePath, password);

            if (File.Exists(sqlitePath))
            {
                string connString = $"Data Source={sqlitePath};Version=3;";
                using (var conn = new SQLiteConnection(connString))
                {
                    conn.Open();
                    EnsureUsersTable(conn);
                    string sql = @"
                        INSERT OR REPLACE INTO utilizadores (utilizador_id, username, nome_exibicao, perfil, ativo, ultimo_login)
                        VALUES (1, @usr, @disp, 'su', 1, @dt);";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@usr", cleanUser);
                        cmd.Parameters.AddWithValue("@disp", cleanUser);
                        cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        public bool AuthenticateAndTouchSqlite(string username, string password, string sqlitePath)
        {
            if (!HasVault) return false;

            try
            {
                string cleanUser = username.Trim();
                byte[] plainBytes = DecryptFileToBytes(VaultFilePath, password);
                JObject payloadObj = JObject.Parse(Encoding.UTF8.GetString(plainBytes));
                string storedUser = payloadObj["username"]?.ToString() ?? string.Empty;

                if (!storedUser.Equals(cleanUser, StringComparison.OrdinalIgnoreCase))
                    return false;

                if (File.Exists(sqlitePath))
                {
                    string connString = $"Data Source={sqlitePath};Version=3;";
                    using (var conn = new SQLiteConnection(connString))
                    {
                        conn.Open();
                        EnsureUsersTable(conn);
                        string sql = @"
                            INSERT INTO utilizadores (username, nome_exibicao, perfil, ativo, ultimo_login)
                            VALUES (@usr, @usr, 'su', 1, @dt)
                            ON CONFLICT(username) DO UPDATE SET
                            ultimo_login = excluded.ultimo_login,
                            ativo = 1;";
                        using (var cmd = new SQLiteCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@usr", cleanUser);
                            cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}