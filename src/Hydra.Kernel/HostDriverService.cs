using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Hydra.Kernel
{
    public class HostDriverService
    {
        public string TemplateDir { get; private set; }
        public string ActiveDataDir { get; private set; }
        public string DefaultsPath => Path.Combine(ActiveDataDir, "defaults.cfg");
        public string HostJsonPath => Path.Combine(ActiveDataDir, "host.json");
        public string RepoRoot { get; private set; }

        public string SqlitePath => Path.Combine(ActiveDataDir, "sistema.sqlite");

        public HostDriverService()
        {
            ResolveDirectories();
        }

        private void ResolveDirectories()
        {
            string repoRoot = FindRepoRoot();
            RepoRoot = repoRoot ?? AppContext.BaseDirectory;

            if (!string.IsNullOrEmpty(repoRoot))
            {
                TemplateDir = Path.Combine(repoRoot, "_data");
                ActiveDataDir = Path.Combine(repoRoot, "data");
            }
            else
            {
                TemplateDir = Path.Combine(AppContext.BaseDirectory, "_data");
                ActiveDataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Hydra", "data");
            }
        }

        private string FindRepoRoot()
        {
            DirectoryInfo current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (Directory.Exists(Path.Combine(current.FullName, "_data")))
                    return current.FullName;
                current = current.Parent;
            }
            return null;
        }

        public string Step1_EnsureDirectoriesAndCloneTemplate()
        {
            if (!Directory.Exists(ActiveDataDir))
                Directory.CreateDirectory(ActiveDataDir);

            bool dbAlreadyExists = File.Exists(SqlitePath);
            bool firstUse = !dbAlreadyExists && CheckFirstUseInTemplate();

            if (Directory.Exists(TemplateDir))
            {
                foreach (string srcFile in Directory.GetFiles(TemplateDir))
                {
                    string fileName = Path.GetFileName(srcFile);
                    // Ignora ficheiros temporários/journal do SQLite
                    if (fileName.EndsWith("-journal", StringComparison.OrdinalIgnoreCase) ||
                        fileName.EndsWith(".sqbpro", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string destFile = Path.Combine(ActiveDataDir, fileName);

                    // Proteção absoluta: nunca sobrescreve sistema.sqlite vivo se já existir
                    if (fileName.Equals("sistema.sqlite", StringComparison.OrdinalIgnoreCase) && dbAlreadyExists)
                        continue;

                    if (firstUse || !File.Exists(destFile))
                        File.Copy(srcFile, destFile, overwrite: true);
                }
            }

            string docsDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string musicDir = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            string videosDir = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

            return firstUse
                ? $"First use: _data cloned to data | Folders mapped (Docs, Music, Videos, Desktop)."
                : $"Active data verified | SpecialFolders mounted ({Path.GetFileName(docsDir)}, {Path.GetFileName(musicDir)}, {Path.GetFileName(videosDir)}, {Path.GetFileName(desktopDir)}).";
        }

        private bool CheckFirstUseInTemplate()
        {
            string templateDefaults = Path.Combine(TemplateDir, "defaults.cfg");
            if (!File.Exists(templateDefaults)) return true;

            try
            {
                string raw = File.ReadAllText(templateDefaults).Trim();
                if (string.IsNullOrWhiteSpace(raw) || raw == "{}") return true;
                return JObject.Parse(raw)["first_use"]?.Value<bool>() ?? true;
            }
            catch
            {
                return true;
            }
        }

        public string Step2_WriteInitialHostFromDefaults()
        {
            JObject defaultsObj = (File.Exists(DefaultsPath) && File.ReadAllText(DefaultsPath).Trim().Length > 2)
                ? JObject.Parse(File.ReadAllText(DefaultsPath))
                : new JObject();

            CultureInfo ptCulture = new CultureInfo("pt-PT");
            string localIp = GetLocalIPv4();
            string mountedDrives = GetMountedDrivesSummary();

            JObject hostObj = new JObject
            {
                ["first_use"] = false,
                ["aplicacao"] = defaultsObj["aplicacao"] ?? new JObject(),
                ["host"] = new JObject
                {
                    ["hostname"] = Environment.MachineName,
                    ["utilizador_so"] = Environment.UserName,
                    ["sistema_operativo"] = "Windows 11",
                    ["cultura"] = ptCulture.Name,
                    ["moeda"] = "EUR (€)",
                    ["indicativo_tel"] = "+351",
                    ["encoding"] = Encoding.UTF8.WebName.ToUpperInvariant(),
                    ["ip_local"] = localIp,
                    ["localizacao"] = "2720 Amadora, Portugal",
                    ["unidades_montadas"] = mountedDrives,
                    ["pastas_especiais"] = new JObject
                    {
                        ["MyDocuments"] = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                        ["MyMusic"] = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
                        ["MyVideos"] = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                        ["Desktop"] = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                    }
                }
            };

            File.WriteAllText(HostJsonPath, hostObj.ToString(Formatting.Indented), Encoding.UTF8);
            return $"host.json initialized [{ptCulture.Name} | EUR € | UTF-8 | IP {localIp} | Drives: {mountedDrives}].";
        }

        public string Step3_SyncWithSqlite()
        {
            if (!File.Exists(SqlitePath))
                return "Warning: sistema.sqlite not found.";

            string connString = $"Data Source={SqlitePath};Version=3;";
            using (var conn = new SQLiteConnection(connString))
            {
                conn.Open();

                JObject hostObj = File.Exists(HostJsonPath)
                    ? JObject.Parse(File.ReadAllText(HostJsonPath))
                    : new JObject();

                hostObj["first_use"] = false;

                // 1. Sync aplicacao table
                string sqlApp = "SELECT aplicacao_id, nome, versao, caminho_base, ativa, atualizada_em FROM aplicacao LIMIT 1;";
                using (var cmd = new SQLiteCommand(sqlApp, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        hostObj["aplicacao"] = new JObject
                        {
                            ["aplicacao_id"] = Convert.ToInt32(reader["aplicacao_id"]),
                            ["nome"] = reader["nome"]?.ToString(),
                            ["versao"] = reader["versao"]?.ToString(),
                            ["caminho_base"] = reader["caminho_base"]?.ToString(),
                            ["ativa"] = Convert.ToInt32(reader["ativa"]),
                            ["atualizada_em"] = reader["atualizada_em"]?.ToString()
                        };
                    }
                }

                // 2. Update live machine hostname/user in SQLite host table and preserve regional metadata
                string liveHost = Environment.MachineName;
                string liveUser = Environment.UserName;
                string nowStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                string updateHostSql = "UPDATE host SET hostname = @hn, utilizador_so = @usr, idioma = 'pt-PT', atualizado_em = @dt WHERE host_id = 1;";
                using (var upCmd = new SQLiteCommand(updateHostSql, conn))
                {
                    upCmd.Parameters.AddWithValue("@hn", liveHost);
                    upCmd.Parameters.AddWithValue("@usr", liveUser);
                    upCmd.Parameters.AddWithValue("@dt", nowStr);
                    upCmd.ExecuteNonQuery();
                }

                string sqlHost = "SELECT host_id, hostname, utilizador_so, sistema_operativo, idioma, fuso_horario, atualizado_em FROM host LIMIT 1;";
                using (var cmd = new SQLiteCommand(sqlHost, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        JObject existingHost = hostObj["host"] as JObject ?? new JObject();
                        existingHost["host_id"] = Convert.ToInt32(reader["host_id"]);
                        existingHost["hostname"] = reader["hostname"]?.ToString();
                        existingHost["utilizador_so"] = reader["utilizador_so"]?.ToString();
                        existingHost["sistema_operativo"] = reader["sistema_operativo"]?.ToString();
                        existingHost["idioma"] = reader["idioma"]?.ToString();
                        existingHost["fuso_horario"] = reader["fuso_horario"]?.ToString();
                        existingHost["atualizado_em"] = reader["atualizado_em"]?.ToString();
                        hostObj["host"] = existingHost;
                    }
                }
                File.WriteAllText(HostJsonPath, hostObj.ToString(Formatting.Indented), Encoding.UTF8);
            }
            return "SQLite tables (aplicacao + host) synced to host.json [pt-PT / UTF-8].";
        }
        private static string GetLocalIPv4()
        {
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                var ip = host.AddressList.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
                return ip?.ToString() ?? "127.0.0.1";
            }
            catch
            {
                return "127.0.0.1";
            }
        }
        private static string GetMountedDrivesSummary()
        {
            try
            {
                var drives = DriveInfo.GetDrives()
    .Where(d => d.IsReady)
    .Select(d => d.Name.Substring(0, 2));


                return string.Join(", ", drives);
            }
            catch
            {
                return "C:";
            }
        }
    }

}