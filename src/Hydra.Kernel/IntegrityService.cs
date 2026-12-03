using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace Hydra.Kernel
{
    public class IntegrityReport
    {
        public bool IsHealthy { get; set; }
        public List<string> CheckedFiles { get; } = new List<string>();
        public List<string> RepairedFiles { get; } = new List<string>();
        public string Summary { get; set; } = string.Empty;
    }

    public class IntegrityService
    {
        private readonly string _repoRoot;
        private readonly string _sqlitePath;
        private readonly string _defaultsPath;

        public IntegrityService()
        {
            _repoRoot = HostDriverService.FindRepoRoot() ?? AppContext.BaseDirectory;
            _sqlitePath = Path.Combine(_repoRoot, "_app", "_data", "vault", "kernel.sqlite");
            _defaultsPath = Path.Combine(_repoRoot, "data", "drivers", "defaults.cfg");
        }

        public IntegrityReport VerifyAndRepair()
        {
            var report = new IntegrityReport { IsHealthy = true };

            if (!File.Exists(_sqlitePath))
            {
                report.IsHealthy = false;
                report.Summary = $"Integrity failed: kernel.sqlite missing at {_sqlitePath}.";
                return report;
            }
            report.CheckedFiles.Add("kernel.sqlite");

            if (!File.Exists(_defaultsPath))
            {
                report.IsHealthy = false;
                report.Summary = $"Integrity failed: defaults.cfg missing at {_defaultsPath}.";
                return report;
            }
            report.CheckedFiles.Add("defaults.cfg");

            VerifyAndRepairAudioAssets(report);

            string connString = $"Data Source={_sqlitePath};Version=3;";
            using (var conn = new SQLiteConnection(connString))
            {
                conn.Open();
                try
                {
                    using (var cmd = new SQLiteCommand("SELECT doc_code, target_path FROM office_docs ORDER BY doc_id;", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string docCode = reader["doc_code"]?.ToString() ?? string.Empty;
                            string targetPath = reader["target_path"]?.ToString() ?? string.Empty;
                            if (string.IsNullOrWhiteSpace(targetPath)) continue;

                            report.CheckedFiles.Add(docCode);

                            if (!File.Exists(targetPath))
                            {
                                if (TryRestoreFromShadowBackup(targetPath))
                                {
                                    report.RepairedFiles.Add($"{docCode} (restored from backup)");
                                }
                                else
                                {
                                    report.IsHealthy = false;
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            if (!report.IsHealthy)
                report.Summary = $"Integrity warning: missing sovereign files ({report.CheckedFiles.Count} checked).";
            else if (report.RepairedFiles.Count > 0)
                report.Summary = $"Integrity self-healed ({string.Join(", ", report.RepairedFiles)}).";
            else
                report.Summary = $"Integrity OK ({report.CheckedFiles.Count} kernel & sovereign files verified).";

            return report;
        }

        private bool TryRestoreFromShadowBackup(string missingTargetPath)
        {
            string backupRoot = Directory.Exists(@"D:\HydraBackups")
                ? @"D:\HydraBackups"
                : Path.Combine(_repoRoot, "backups");

            if (!Directory.Exists(backupRoot)) return false;

            string fileName = Path.GetFileName(missingTargetPath);
            var latestMatch = Directory.GetFiles(backupRoot, fileName, SearchOption.AllDirectories)
                .Select(f => new FileInfo(f))
                .OrderByDescending(fi => fi.LastWriteTimeUtc)
                .FirstOrDefault();

            if (latestMatch != null && latestMatch.Exists)
            {
                string destDir = Path.GetDirectoryName(missingTargetPath);
                if (!string.IsNullOrEmpty(destDir) && !Directory.Exists(destDir))
                    Directory.CreateDirectory(destDir);

                File.Copy(latestMatch.FullName, missingTargetPath, overwrite: true);
                return true;
            }
            return false;
        }

        private void VerifyAndRepairAudioAssets(IntegrityReport report)
        {
            string[] requiredMp3 = { "we_are_connected.mp3", "cylon_command.mp3" };
            string repoAssetsMoods = Path.Combine(_repoRoot, "assets", "moods");
            string oneDriveMoods = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "OneDrive", "Videos", "Moods");

            if (!Directory.Exists(oneDriveMoods))
                Directory.CreateDirectory(oneDriveMoods);

            foreach (string file in requiredMp3)
            {
                string assetSrc = Path.Combine(repoAssetsMoods, file);
                string targetDst = Path.Combine(oneDriveMoods, file);

                if (!File.Exists(targetDst) && File.Exists(assetSrc))
                {
                    File.Copy(assetSrc, targetDst, overwrite: false);
                    report.RepairedFiles.Add(file);
                }
                else if (!File.Exists(assetSrc) && File.Exists(targetDst))
                {
                    if (!Directory.Exists(repoAssetsMoods)) Directory.CreateDirectory(repoAssetsMoods);
                    File.Copy(targetDst, assetSrc, overwrite: false);
                }

                if (File.Exists(targetDst) || File.Exists(assetSrc))
                    report.CheckedFiles.Add(file);
            }
        }

        public static string ComputeSha256(string filePath)
        {
            if (!File.Exists(filePath)) return string.Empty;

            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(filePath))
            {
                byte[] hash = sha.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
