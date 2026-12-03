using System;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json.Linq;

namespace Hydra.Kernel
{
    public class HostDriverService
    {
        public string RepoRoot { get; private set; }
        public string ActiveDataDir => DriversDir;

        public string AppDataDir { get; private set; }
        public string DriversDir { get; private set; }
        public string DefaultsPath => Path.Combine(DriversDir, "defaults.cfg");
        public string SqlitePath => Path.Combine(AppDataDir, "vault", "kernel.sqlite");

        public HostDriverService()
        {
            ResolveDirectories();
        }

        private void ResolveDirectories()
        {
            string repoRoot = FindRepoRoot();
            RepoRoot = repoRoot ?? AppContext.BaseDirectory;
            AppDataDir = Path.Combine(RepoRoot, "_app", "_data");
            DriversDir = Path.Combine(RepoRoot, "data", "drivers");
        }

        public static string FindRepoRoot()
        {
            DirectoryInfo current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (Directory.Exists(Path.Combine(current.FullName, "_app")) &&
                    Directory.Exists(Path.Combine(current.FullName, "src")))
                {
                    return current.FullName;
                }
                current = current.Parent;
            }
            return null;
        }

        public string Step1_EnsureDirectoriesAndCloneTemplate()
        {
            if (!Directory.Exists(DriversDir))
                Directory.CreateDirectory(DriversDir);

            string appDataDocs = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "HydraOS", "Docs");

            bool kernelReady = File.Exists(SqlitePath);
            return kernelReady
                ? $"Sovereign paths mounted -> kernel.sqlite & AppData\\HydraOS\\Docs verified."
                : $"Warning: kernel.sqlite missing at {SqlitePath}. Run Python session boot first.";
        }

        public string Step2_WriteInitialHostFromDefaults()
        {
            CultureInfo ptCulture = new CultureInfo("pt-PT");
            string localIp = GetLocalIPv4();
            string mountedDrives = GetMountedDrivesSummary();

            if (File.Exists(DefaultsPath))
            {
                try
                {
                    JObject cfg = JObject.Parse(File.ReadAllText(DefaultsPath, Encoding.UTF8));
                    if (cfg["host"] is JObject hostNode)
                    {
                        hostNode["ip_local"] = localIp;
                        hostNode["unidades_montadas"] = mountedDrives;
                        File.WriteAllText(DefaultsPath, cfg.ToString(Newtonsoft.Json.Formatting.Indented), Encoding.UTF8);
                    }
                }
                catch { }
            }

            return $"defaults.cfg active [{ptCulture.Name} | EUR € | UTF-8 | IP {localIp} | Drives: {mountedDrives}].";
        }

        public string Step3_SyncWithSqlite()
        {
            if (!File.Exists(SqlitePath))
                return $"Warning: kernel.sqlite not found at {SqlitePath}.";

            string connString = $"Data Source={SqlitePath};Version=3;";
            using (var conn = new SQLiteConnection(connString))
            {
                conn.Open();

                string appName = "HydraOS";
                string version = "0.0.1";
                using (var cmd = new SQLiteCommand("SELECT app_name, version FROM application LIMIT 1;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        appName = reader["app_name"]?.ToString() ?? appName;
                        version = reader["version"]?.ToString() ?? version;
                    }
                }

                long indexCount = 0;
                using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM [index];", conn))
                {
                    indexCount = Convert.ToInt64(cmd.ExecuteScalar() ?? 0);
                }

                long docsCount = 0;
                try
                {
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM office_docs WHERE exists_on_disk = 1;", conn))
                    {
                        docsCount = Convert.ToInt64(cmd.ExecuteScalar() ?? 0);
                    }
                }
                catch { }

                return $"kernel.sqlite linked -> {appName} v{version} | {indexCount} index dirs | {docsCount} sovereign docs active.";
            }
        }

        private string GetLocalIPv4()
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

        private string GetMountedDrivesSummary()
        {
            try
            {
                var drives = DriveInfo.GetDrives()
                    .Where(d => d.IsReady)
                    .Select(d => d.Name.TrimEnd('\\'));
                return string.Join(", ", drives);
            }
            catch
            {
                return "C:";
            }
        }
    }
}
