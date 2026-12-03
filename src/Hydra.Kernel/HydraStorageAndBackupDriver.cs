using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace Hydra.Kernel
{
    public sealed class HydraDriveSnapshot
    {
        public string Letter { get; set; }
        public string VolumeLabel { get; set; }
        public string RoleTag { get; set; } // MASTER, CORE, HOT-PLUGGED
        public string DriveFormat { get; set; }
        public string DriveTypeLabel { get; set; }
        public double TotalGb { get; set; }
        public double UsedGb { get; set; }
        public double FreeGb { get; set; }
        public int UsedPercent { get; set; }
        public bool IsHotPlugged { get; set; }
    }

    public sealed class HydraBackupResult
    {
        public bool Success { get; set; }
        public string DestinationFolder { get; set; }
        public string Summary { get; set; }
    }

    public sealed class HydraStorageAndBackupDriver
    {
        private readonly string _activeDataDir;

        public HydraStorageAndBackupDriver(string activeDataDir)
        {
            _activeDataDir = activeDataDir;
        }

        public List<HydraDriveSnapshot> ScanAllDrives()
        {
            var list = new List<HydraDriveSnapshot>();

            foreach (var d in DriveInfo.GetDrives())
            {
                if (!d.IsReady) continue;

                string letter = d.Name.Substring(0, 2).ToUpperInvariant();
                double totalGb = Math.Round(d.TotalSize / 1073741824.0, 1);
                double freeGb = Math.Round(d.AvailableFreeSpace / 1073741824.0, 1);
                double usedGb = Math.Round(totalGb - freeGb, 1);
                int pct = totalGb > 0 ? (int)Math.Round((usedGb / totalGb) * 100.0) : 0;

                bool isMaster = letter == "C:";
                bool isExternal = d.DriveType == DriveType.Removable ||
                                  (!isMaster && d.DriveType != DriveType.Fixed);

                string role = isMaster
                    ? "MASTER // OS CORE"
                    : (isExternal ? "HOT-PLUGGED // EXT" : "CORE STORAGE");

                list.Add(new HydraDriveSnapshot
                {
                    Letter = letter,
                    VolumeLabel = string.IsNullOrWhiteSpace(d.VolumeLabel) ? (isMaster ? "System" : "Volume") : d.VolumeLabel,
                    RoleTag = role,
                    DriveFormat = d.DriveFormat,
                    DriveTypeLabel = d.DriveType.ToString(),
                    TotalGb = totalGb,
                    UsedGb = usedGb,
                    FreeGb = freeGb,
                    UsedPercent = pct,
                    IsHotPlugged = isExternal
                });
            }

            // Garante que C: aparece sempre em primeiro, seguido dos discos fixos e depois os hot-plugged
            return list
                .OrderBy(x => x.Letter == "C:" ? 0 : (x.IsHotPlugged ? 2 : 1))
                .ThenBy(x => x.Letter)
                .ToList();
        }

        public List<string> GetHotPluggedWarnings()
        {
            var warnings = new List<string>();
            foreach (var d in ScanAllDrives().Where(x => x.IsHotPlugged))
            {
                warnings.Add($"Unidade externa ligada: {d.Letter} [{d.VolumeLabel}] ({d.FreeGb:0.0} GB livres) — lembra-te de ejetar antes de desligar.");
            }
            return warnings;
        }

        public string QueryShadowCopiesSummary()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "vssadmin.exe",
                    Arguments = "list shadows",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                using (var proc = Process.Start(psi))
                {
                    string output = proc.StandardOutput.ReadToEnd();
                    string err = proc.StandardError.ReadToEnd();
                    proc.WaitForExit(3000);

                    if (!string.IsNullOrWhiteSpace(err) && err.IndexOf("administrator", StringComparison.OrdinalIgnoreCase) >= 0)
                        return "VSS Shadow Copies: requer execução como Administrador para listar pontos de restauro.";

                    if (string.IsNullOrWhiteSpace(output) || output.IndexOf("No items found", StringComparison.OrdinalIgnoreCase) >= 0)
                        return "VSS Shadow Copies: nenhuma cópia sombra ativa detetada neste momento.";

                    int count = output.Split(new[] { "Shadow Copy ID:" }, StringSplitOptions.None).Length - 1;
                    return $"VSS Shadow Copies: {Math.Max(1, count)} ponto(s) de restauro detetado(s) no sistema.";
                }
            }
            catch (Exception ex)
            {
                return $"VSS Shadow Copies: consulta indisponível ({ex.Message}).";
            }
        }

        public HydraBackupResult CreateAtomicBackup(string preferredRootDrive = "D:")
        {
            try
            {
                string backupBase;
                string preferredPath = preferredRootDrive.TrimEnd('\\') + "\\";

                if (Directory.Exists(preferredPath))
                {
                    backupBase = Path.Combine(preferredPath, "HydraBackups");
                }
                else
                {
                    backupBase = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                        "HydraBackups");
                }

                string stamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmss");
                string targetDir = Path.Combine(backupBase, $"HYDRA_BKP_{stamp}");
                Directory.CreateDirectory(targetDir);

                int copiedFiles = 0;

                // 1. Backup atómico seguro do SQLite vivo (sem bloquear a app)
                string liveSqlite = Path.Combine(_activeDataDir, "sistema.sqlite");
                if (File.Exists(liveSqlite))
                {
                    string destSqlite = Path.Combine(targetDir, "sistema.sqlite");
                    using (var srcConn = new SQLiteConnection($"Data Source={liveSqlite};Version=3;"))
                    using (var dstConn = new SQLiteConnection($"Data Source={destSqlite};Version=3;"))
                    {
                        srcConn.Open();
                        dstConn.Open();
                        srcConn.BackupDatabase(dstConn, "main", "main", -1, null, 0);
                    }
                    copiedFiles++;
                }

                // 2. Copia ficheiros de configuração (.cfg, .json)
                foreach (string file in Directory.GetFiles(_activeDataDir))
                {
                    string name = Path.GetFileName(file);
                    if (name.Equals("sistema.sqlite", StringComparison.OrdinalIgnoreCase) ||
                        name.EndsWith("-journal", StringComparison.OrdinalIgnoreCase))
                        continue;

                    File.Copy(file, Path.Combine(targetDir, name), overwrite: true);
                    copiedFiles++;
                }

                // 3. Copia pasta logs/ se existir
                string logsDir = Path.Combine(_activeDataDir, "logs");
                if (Directory.Exists(logsDir))
                {
                    string destLogs = Path.Combine(targetDir, "logs");
                    Directory.CreateDirectory(destLogs);
                    foreach (string logFile in Directory.GetFiles(logsDir))
                    {
                        File.Copy(logFile, Path.Combine(destLogs, Path.GetFileName(logFile)), overwrite: true);
                        copiedFiles++;
                    }
                }

                return new HydraBackupResult
                {
                    Success = true,
                    DestinationFolder = targetDir,
                    Summary = $"Backup soberano concluído ({copiedFiles} ficheiros) em {targetDir}"
                };
            }
            catch (Exception ex)
            {
                return new HydraBackupResult
                {
                    Success = false,
                    Summary = $"Falha no backup: {ex.Message}"
                };
            }
        }
    }
}
