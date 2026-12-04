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

        public void EnsureProfileTables(SQLiteConnection conn)
        {
            string sqlPerfil = @"
                CREATE TABLE IF NOT EXISTS utilizador_perfil (
                    perfil_id         INTEGER PRIMARY KEY AUTOINCREMENT,
                    utilizador_id     INTEGER NOT NULL UNIQUE,
                    user_code         TEXT,
                    first_name        TEXT,
                    last_name         TEXT,
                    age_group         TEXT,
                    occupation        TEXT,
                    date_of_birth     TEXT,
                    email             TEXT,
                    home_phone        TEXT,
                    mobile_phone      TEXT,
                    address           TEXT,
                    city              TEXT,
                    state_province    TEXT,
                    zip_code          TEXT,
                    country_region    TEXT,
                    physician_name    TEXT,
                    physician_phone   TEXT,
                    allergies         TEXT,
                    medications       TEXT,
                    insurance_carrier TEXT,
                    insurance_number  TEXT,
                    notes             TEXT,
                    updated_at        TEXT,
                    FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id)
                );";

            string sqlCircumstances = @"
                CREATE TABLE IF NOT EXISTS utilizador_special_circumstances (
                    circumstance_id INTEGER PRIMARY KEY AUTOINCREMENT,
                    utilizador_id   INTEGER NOT NULL,
                    titulo          TEXT NOT NULL,
                    descricao       TEXT,
                    severidade      TEXT DEFAULT 'moderada',
                    ativo           INTEGER NOT NULL DEFAULT 1,
                    created_at      TEXT,
                    FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id)
                );";

            using (var cmd1 = new SQLiteCommand(sqlPerfil, conn))
                cmd1.ExecuteNonQuery();

            using (var cmd2 = new SQLiteCommand(sqlCircumstances, conn))
                cmd2.ExecuteNonQuery();
            string sqlGuardians = @"
                CREATE TABLE IF NOT EXISTS utilizador_contactos_emergencia (
                    contacto_id        INTEGER PRIMARY KEY AUTOINCREMENT,
                    utilizador_id      INTEGER NOT NULL,
                    access_guardian_id INTEGER,
                    first_name         TEXT,
                    last_name          TEXT,
                    relationship       TEXT,
                    company            TEXT,
                    job_title          TEXT,
                    email              TEXT,
                    business_phone     TEXT,
                    home_phone         TEXT,
                    mobile_phone       TEXT,
                    fax_number         TEXT,
                    address            TEXT,
                    city               TEXT,
                    state_province     TEXT,
                    zip_code           TEXT,
                    country_region     TEXT,
                    web_page           TEXT,
                    notes              TEXT,
                    avatar_path        TEXT,
                    updated_at         TEXT,
                    FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id),
                    UNIQUE(utilizador_id, access_guardian_id)
                );";

            using (var cmd3 = new SQLiteCommand(sqlGuardians, conn))
                cmd3.ExecuteNonQuery();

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
            string bkpAvatarsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "HydraOS", "Docs", "BKP", "avatars");
            Directory.CreateDirectory(bkpAvatarsDir);
            string ext = Path.GetExtension(sourceImagePath);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".png";
            string cleanUser = string.IsNullOrWhiteSpace(username) ? "user" : username.Trim().ToLowerInvariant();
            string fileName = $"{cleanUser}_avatar{ext}";
            string destPath = Path.Combine(avatarsDir, fileName);
            string bkpPath = Path.Combine(bkpAvatarsDir, fileName);
            if (!Path.GetFullPath(sourceImagePath).Equals(Path.GetFullPath(destPath), StringComparison.OrdinalIgnoreCase))
                File.Copy(sourceImagePath, destPath, true);
            File.Copy(destPath, bkpPath, true);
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
            UpdateAccessAttachment(GetAccessProfileDbPath(), destPath);
            return destPath;
        }
        private static void UpdateAccessAttachment(string accdbPath, string imageFilePath)
        {
            if (!File.Exists(accdbPath) || !File.Exists(imageFilePath)) return;
            try
            {
                Type daoType = Type.GetTypeFromProgID("DAO.DBEngine.120");
                if (daoType == null) return;
                dynamic dbEngine = Activator.CreateInstance(daoType);
                dynamic db = dbEngine.OpenDatabase(accdbPath);
                dynamic rs = db.OpenRecordset("SELECT TOP 1 * FROM [Students];");
                if (!rs.EOF)
                {
                    string attachFieldName = null;
                    for (int i = 0; i < rs.Fields.Count; i++)
                    {
                        int fieldType = (int)rs.Fields[i].Type;
                        if (fieldType == 101)
                        {
                            attachFieldName = (string)rs.Fields[i].Name;
                            break;
                        }
                    }
                    if (!string.IsNullOrEmpty(attachFieldName))
                    {
                        rs.Edit();
                        dynamic rsAttach = rs.Fields[attachFieldName].Value;
                        while (!rsAttach.EOF)
                        {
                            rsAttach.Delete();
                            rsAttach.MoveNext();
                        }
                        rsAttach.AddNew();
                        rsAttach.Fields["FileData"].LoadFromFile(imageFilePath);
                        rsAttach.Update();
                        rsAttach.Close();
                        rs.Update();
                    }
                }
                rs.Close();
                db.Close();
            }
            catch { }
        }
        public void SyncProfileFromAccessToSqlite(string username, string sqlitePath)
        {
            if (!File.Exists(sqlitePath)) return;
            string connString = $"Data Source={sqlitePath};Version=3;";
            using (var conn = new SQLiteConnection(connString))
            {
                conn.Open();
                EnsureUsersTable(conn);
                EnsureProfileTables(conn);
                long userId = 1;
                using (var uCmd = new SQLiteCommand("SELECT utilizador_id FROM utilizadores WHERE LOWER(username) = LOWER(@usr) LIMIT 1;", conn))
                {
                    uCmd.Parameters.AddWithValue("@usr", username.Trim());
                    object res = uCmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value)
                        userId = Convert.ToInt64(res);
                }
                string accdbPath = GetAccessProfileDbPath();
                if (!File.Exists(accdbPath)) return;
                try
                {
                    string oleConnStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accdbPath};Mode=Read;";
                    using (var oleConn = new System.Data.OleDb.OleDbConnection(oleConnStr))
                    {
                        oleConn.Open();
                        using (var cmd = new System.Data.OleDb.OleDbCommand("SELECT TOP 1 * FROM [Students] ORDER BY [ID] ASC;", oleConn))
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string ReadCol(string colName)
                                {
                                    for (int i = 0; i < reader.FieldCount; i++)
                                    {
                                        if (reader.GetName(i).Equals(colName, StringComparison.OrdinalIgnoreCase))
                                        {
                                            object v = reader.GetValue(i);
                                            if (v == null || v == DBNull.Value) return string.Empty;
                                            if (v is DateTime dt) return dt.ToString("yyyy-MM-dd");
                                            return v.ToString().Trim();
                                        }
                                    }
                                    return string.Empty;
                                }
                                string upsert = @"
                                    INSERT INTO utilizador_perfil (
                                        utilizador_id, user_code, first_name, last_name, age_group, occupation,
                                        date_of_birth, email, home_phone, mobile_phone, address, city,
                                        state_province, zip_code, country_region, physician_name, physician_phone,
                                        allergies, medications, insurance_carrier, insurance_number, notes, updated_at
                                    ) VALUES (
                                        @uid, @ucode, @fn, @ln, @age, @occ,
                                        @dob, @mail, @hphone, @mphone, @addr, @city,
                                        @state, @zip, @country, @pname, @pphone,
                                        @allerg, @meds, @inscar, @insnum, @notes, @upd
                                    )
                                    ON CONFLICT(utilizador_id) DO UPDATE SET
                                        user_code         = excluded.user_code,
                                        first_name        = excluded.first_name,
                                        last_name         = excluded.last_name,
                                        age_group         = excluded.age_group,
                                        occupation        = excluded.occupation,
                                        date_of_birth     = excluded.date_of_birth,
                                        email             = excluded.email,
                                        home_phone        = excluded.home_phone,
                                        mobile_phone      = excluded.mobile_phone,
                                        address           = excluded.address,
                                        city              = excluded.city,
                                        state_province    = excluded.state_province,
                                        zip_code          = excluded.zip_code,
                                        country_region    = excluded.country_region,
                                        physician_name    = excluded.physician_name,
                                        physician_phone   = excluded.physician_phone,
                                        allergies         = excluded.allergies,
                                        medications       = excluded.medications,
                                        insurance_carrier = excluded.insurance_carrier,
                                        insurance_number  = excluded.insurance_number,
                                        notes             = excluded.notes,
                                        updated_at        = excluded.updated_at;";
                                using (var ins = new SQLiteCommand(upsert, conn))
                                {
                                    ins.Parameters.AddWithValue("@uid", userId);
                                    ins.Parameters.AddWithValue("@ucode", ReadCol("Student ID"));
                                    ins.Parameters.AddWithValue("@fn", ReadCol("First Name"));
                                    ins.Parameters.AddWithValue("@ln", ReadCol("Last Name"));
                                    ins.Parameters.AddWithValue("@age", ReadCol("Level"));
                                    ins.Parameters.AddWithValue("@occ", ReadCol("Room"));
                                    ins.Parameters.AddWithValue("@dob", ReadCol("Date of Birth"));
                                    ins.Parameters.AddWithValue("@mail", ReadCol("E-mail Address"));
                                    ins.Parameters.AddWithValue("@hphone", ReadCol("Home Phone"));
                                    ins.Parameters.AddWithValue("@mphone", ReadCol("Mobile Phone"));
                                    ins.Parameters.AddWithValue("@addr", ReadCol("Address"));
                                    ins.Parameters.AddWithValue("@city", ReadCol("City"));
                                    ins.Parameters.AddWithValue("@state", ReadCol("State/Province"));
                                    ins.Parameters.AddWithValue("@zip", ReadCol("ZIP/Postal Code"));
                                    ins.Parameters.AddWithValue("@country", ReadCol("Country/Region"));
                                    ins.Parameters.AddWithValue("@pname", ReadCol("Physician Name"));
                                    ins.Parameters.AddWithValue("@pphone", ReadCol("Physician Phone Number"));
                                    ins.Parameters.AddWithValue("@allerg", ReadCol("Allergies"));
                                    ins.Parameters.AddWithValue("@meds", ReadCol("Medications"));
                                    ins.Parameters.AddWithValue("@inscar", ReadCol("Insurance Carrier"));
                                    ins.Parameters.AddWithValue("@insnum", ReadCol("Insurance Number"));
                                    ins.Parameters.AddWithValue("@notes", ReadCol("Notes"));
                                    ins.Parameters.AddWithValue("@upd", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                                    ins.ExecuteNonQuery();
                                }
                            }
                        }

                        var relMap = new Dictionary<int, string>();
                        try
                        {
                            using (var relCmd = new System.Data.OleDb.OleDbCommand("SELECT [Guardian], [Relationship] FROM [Students and Guardians];", oleConn))
                            using (var relReader = relCmd.ExecuteReader())
                            {
                                while (relReader.Read())
                                {
                                    if (relReader[0] != DBNull.Value)
                                    {
                                        int gId = Convert.ToInt32(relReader[0]);
                                        string rel = relReader[1] == DBNull.Value ? string.Empty : relReader[1].ToString().Trim();
                                        relMap[gId] = rel;
                                    }
                                }
                            }
                        }
                        catch { }

                        using (var gCmd = new System.Data.OleDb.OleDbCommand("SELECT * FROM [Guardians] ORDER BY [ID] ASC;", oleConn))
                        using (var gReader = gCmd.ExecuteReader())
                        {
                            while (gReader.Read())
                            {
                                string ReadGCol(string colName)
                                {
                                    for (int i = 0; i < gReader.FieldCount; i++)
                                    {
                                        if (gReader.GetName(i).Equals(colName, StringComparison.OrdinalIgnoreCase))
                                        {
                                            object v = gReader.GetValue(i);
                                            return (v == null || v == DBNull.Value) ? string.Empty : v.ToString().Trim();
                                        }
                                    }
                                    return string.Empty;
                                }
                                int accessId = int.TryParse(ReadGCol("ID"), out int parsedId) ? parsedId : 0;
                                string relationship = relMap.TryGetValue(accessId, out string rVal) ? rVal : string.Empty;
                                string guardianAvatar = ExtractGuardianAttachment(accdbPath, accessId);
                                string upsertG = @"
INSERT INTO utilizador_contactos_emergencia (
utilizador_id, access_guardian_id, first_name, last_name, relationship,
company, job_title, email, business_phone, home_phone, mobile_phone,
fax_number, address, city, state_province, zip_code, country_region,
web_page, notes, avatar_path, updated_at
) VALUES (
@uid, @aid, @fn, @ln, @rel,
@comp, @job, @mail, @bphone, @hphone, @mphone,
@fax, @addr, @city, @state, @zip, @country,
@web, @notes, @av, @upd
)
ON CONFLICT(utilizador_id, access_guardian_id) DO UPDATE SET
first_name     = excluded.first_name,
last_name      = excluded.last_name,
relationship   = excluded.relationship,
company        = excluded.company,
job_title      = excluded.job_title,
email          = excluded.email,
business_phone = excluded.business_phone,
home_phone     = excluded.home_phone,
mobile_phone   = excluded.mobile_phone,
fax_number     = excluded.fax_number,
address        = excluded.address,
city           = excluded.city,
state_province = excluded.state_province,
zip_code       = excluded.zip_code,
country_region = excluded.country_region,
web_page       = excluded.web_page,
notes          = excluded.notes,
avatar_path    = CASE WHEN excluded.avatar_path <> '' THEN excluded.avatar_path ELSE utilizador_contactos_emergencia.avatar_path END,
updated_at     = excluded.updated_at;";
                                using (var insG = new SQLiteCommand(upsertG, conn))
                                {
                                    insG.Parameters.AddWithValue("@uid", userId);
                                    insG.Parameters.AddWithValue("@aid", accessId);
                                    insG.Parameters.AddWithValue("@fn", ReadGCol("First Name"));
                                    insG.Parameters.AddWithValue("@ln", ReadGCol("Last Name"));
                                    insG.Parameters.AddWithValue("@rel", relationship);
                                    insG.Parameters.AddWithValue("@comp", ReadGCol("Company"));
                                    insG.Parameters.AddWithValue("@job", ReadGCol("Job Title"));
                                    insG.Parameters.AddWithValue("@mail", ReadGCol("E-mail Address"));
                                    insG.Parameters.AddWithValue("@bphone", ReadGCol("Business Phone"));
                                    insG.Parameters.AddWithValue("@hphone", ReadGCol("Home Phone"));
                                    insG.Parameters.AddWithValue("@mphone", ReadGCol("Mobile Phone"));
                                    insG.Parameters.AddWithValue("@fax", ReadGCol("Fax Number"));
                                    insG.Parameters.AddWithValue("@addr", ReadGCol("Address"));
                                    insG.Parameters.AddWithValue("@city", ReadGCol("City"));
                                    insG.Parameters.AddWithValue("@state", ReadGCol("State/Province"));
                                    insG.Parameters.AddWithValue("@zip", ReadGCol("ZIP/Postal Code"));
                                    insG.Parameters.AddWithValue("@country", ReadGCol("Country/Region"));
                                    insG.Parameters.AddWithValue("@web", ReadGCol("Web Page"));
                                    insG.Parameters.AddWithValue("@notes", ReadGCol("Notes"));
                                    insG.Parameters.AddWithValue("@av", guardianAvatar);
                                    insG.Parameters.AddWithValue("@upd", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                                    insG.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                }
                catch { }
            }
        }
        private string ExtractGuardianAttachment(string accdbPath, int guardianId)
        {
            if (guardianId <= 0 || !File.Exists(accdbPath)) return string.Empty;
            try
            {
                Type daoType = Type.GetTypeFromProgID("DAO.DBEngine.120");
                if (daoType == null) return string.Empty;
                string avatarsDir = Path.Combine(VaultDirectory, "avatars");
                Directory.CreateDirectory(avatarsDir);
                string destPath = Path.Combine(avatarsDir, $"guardian_{guardianId}.png");
                dynamic dbEngine = Activator.CreateInstance(daoType);
                dynamic db = dbEngine.OpenDatabase(accdbPath, false, true);
                dynamic rs = db.OpenRecordset($"SELECT * FROM [Guardians] WHERE [ID] = {guardianId};");
                string resultPath = string.Empty;
                if (!rs.EOF)
                {
                    dynamic rsAttach = rs.Fields["Attachments"].Value;
                    if (!rsAttach.EOF)
                    {
                        if (File.Exists(destPath)) File.Delete(destPath);
                        rsAttach.Fields["FileData"].SaveToFile(destPath);
                        resultPath = destPath;
                    }
                    rsAttach.Close();
                }
                rs.Close();
                db.Close();
                return resultPath;
            }
            catch
            {
                return string.Empty;
            }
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
                    EnsureProfileTables(conn);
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
                        EnsureProfileTables(conn);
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
                    //SyncProfileFromAccessToSqlite(cleanUser, sqlitePath);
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
