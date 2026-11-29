using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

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
        private readonly string _templateRoot;
        private readonly string _dataRoot;
        private void VerifyAndRepairAudioAssets(List<string> notes)
        {
            string[] requiredMp3 = { "we_are_connected.mp3", "cylon_command.mp3" };
            string repoRoot = Directory.GetParent(_dataRoot)?.FullName ?? _dataRoot;
            string repoAssetsMoods = Path.Combine(repoRoot, "assets", "moods");
            string oneDriveMoods = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "OneDrive", "Videos", "Moods");

            if (!Directory.Exists(oneDriveMoods))
                Directory.CreateDirectory(oneDriveMoods);

            int verified = 0;
            foreach (string file in requiredMp3)
            {
                string assetSrc = Path.Combine(repoAssetsMoods, file);
                string targetDst = Path.Combine(oneDriveMoods, file);

                if (!File.Exists(targetDst) && File.Exists(assetSrc))
                {
                    File.Copy(assetSrc, targetDst, overwrite: false);
                    notes.Add($"Restored audio {file} from assets/moods");
                }
                else if (!File.Exists(assetSrc) && File.Exists(targetDst))
                {
                    if (!Directory.Exists(repoAssetsMoods)) Directory.CreateDirectory(repoAssetsMoods);
                    File.Copy(targetDst, assetSrc, overwrite: false);
                }

                if (File.Exists(targetDst) || File.Exists(assetSrc))
                    verified++;
            }

            notes.Add($"Audio assets ({verified}/{requiredMp3.Length}) synced");
        }

        public IntegrityService(string templateRoot = null, string dataRoot = null)
        {
            if (!string.IsNullOrEmpty(templateRoot) && !string.IsNullOrEmpty(dataRoot))
            {
                _templateRoot = templateRoot;
                _dataRoot = dataRoot;
                return;
            }

            string repoRoot = FindRepoRoot();
            if (!string.IsNullOrEmpty(repoRoot))
            {
                _templateRoot = Path.Combine(repoRoot, "_data");
                _dataRoot = Path.Combine(repoRoot, "data");
            }
            else
            {
                string baseDir = AppContext.BaseDirectory;
                _templateRoot = Path.Combine(baseDir, "_data");
                _dataRoot = Path.Combine(baseDir, "data");
            }
        }

        private static string FindRepoRoot()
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

        public IntegrityReport VerifyAndRepair()
        {
            var report = new IntegrityReport { IsHealthy = true };

            if (!Directory.Exists(_dataRoot))
                Directory.CreateDirectory(_dataRoot);

            string[] requiredFiles = { "defaults.cfg", "moods.json", "sistema.sqlite" };

            foreach (string fileName in requiredFiles)
            {
                string srcPath = Path.Combine(_templateRoot, fileName);
                string dstPath = Path.Combine(_dataRoot, fileName);

                report.CheckedFiles.Add(fileName);

                if (fileName.EndsWith(".cfg", StringComparison.OrdinalIgnoreCase) ||
                    fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                {
                    if (!File.Exists(srcPath) || new FileInfo(srcPath).Length == 0)
                    {
                        Directory.CreateDirectory(_templateRoot);
                        File.WriteAllText(srcPath, "{\r\n}\r\n", Encoding.UTF8);
                    }
                }

                if (!File.Exists(dstPath) || new FileInfo(dstPath).Length == 0)
                {
                    if (File.Exists(srcPath) && new FileInfo(srcPath).Length > 0)
                    {
                        File.Copy(srcPath, dstPath, overwrite: true);
                        report.RepairedFiles.Add(fileName);
                    }
                    else
                    {
                        report.IsHealthy = false;
                    }
                }
            }

            if (!report.IsHealthy)
                report.Summary = $"Integrity check failed: missing files in {_templateRoot}.";
            else if (report.RepairedFiles.Count > 0)
                report.Summary = $"Integrity repaired ({string.Join(", ", report.RepairedFiles)} restored).";
            else
                report.Summary = $"Integrity OK ({report.CheckedFiles.Count} core files verified).";

            return report;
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
