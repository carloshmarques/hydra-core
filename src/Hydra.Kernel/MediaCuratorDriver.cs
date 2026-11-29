using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Hydra.Kernel
{
    public sealed class MediaTrackInfo
    {
        public string Title { get; set; }
        public string FullPath { get; set; }
        public string Category { get; set; }
        public bool IsVideo { get; set; }
    }

    public sealed class MediaCuratorDriver
    {
        private static readonly string[] AudioExtensions = { ".mp3", ".wav", ".flac", ".m4a", ".ogg", ".wma" };
        private static readonly string[] VideoExtensions = { ".mp4", ".mkv", ".avi", ".webm", ".mov" };
        private readonly Random _rng = new Random();

        public List<string> GetMediaSearchRoots()
        {
            var roots = new List<string>();

            string music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            string videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string oneDriveVideos = Path.Combine(userProfile, "OneDrive", "Videos");
            string oneDriveMusic = Path.Combine(userProfile, "OneDrive", "Music");

            foreach (var dir in new[] { music, videos, oneDriveVideos, oneDriveMusic })
            {
                if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir) && !roots.Contains(dir))
                    roots.Add(dir);
            }

            return roots;
        }

        public List<MediaTrackInfo> ScanCatalog(int maxFilesPerRoot = 120)
        {
            var catalog = new List<MediaTrackInfo>();

            foreach (string root in GetMediaSearchRoots())
            {
                try
                {
                    var files = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
                        .Where(f =>
                        {
                            string ext = Path.GetExtension(f).ToLowerInvariant();
                            return AudioExtensions.Contains(ext) || VideoExtensions.Contains(ext);
                        })
                        .Take(maxFilesPerRoot);

                    foreach (string file in files)
                    {
                        string ext = Path.GetExtension(file).ToLowerInvariant();
                        catalog.Add(new MediaTrackInfo
                        {
                            Title = Path.GetFileNameWithoutExtension(file),
                            FullPath = file,
                            Category = new DirectoryInfo(Path.GetDirectoryName(file)).Name,
                            IsVideo = VideoExtensions.Contains(ext)
                        });
                    }
                }
                catch
                {
                    // Ignora pastas sem permissão de leitura
                }
            }

            return catalog;
        }

        public MediaTrackInfo PickTrackForMood(OsirisMoodSnapshot mood)
        {
            var catalog = ScanCatalog();
            if (catalog.Count == 0) return null;

            if (mood != null && !string.IsNullOrWhiteSpace(mood.SuggestedMediaFolder))
            {
                var moodMatches = catalog
                    .Where(t => t.FullPath.IndexOf(mood.SuggestedMediaFolder, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                if (moodMatches.Count > 0)
                    return moodMatches[_rng.Next(moodMatches.Count)];
            }

            return catalog[_rng.Next(catalog.Count)];
        }
    }
}
