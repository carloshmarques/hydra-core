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

        public string GetPrimaryVideoVaultRoot()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string[] candidates =
            {
                Path.Combine(userProfile, "OneDrive", "Vídeos"),
                Path.Combine(userProfile, "OneDrive", "Videos"),
                Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)
            };

            return candidates.FirstOrDefault(Directory.Exists) ?? Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
        }

        public List<string> GetMediaSearchRoots()
        {
            var roots = new List<string>();
            string primary = GetPrimaryVideoVaultRoot();
            if (!string.IsNullOrWhiteSpace(primary) && Directory.Exists(primary))
                roots.Add(primary);

            string music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            if (!string.IsNullOrWhiteSpace(music) && Directory.Exists(music) && !roots.Contains(music))
                roots.Add(music);

            return roots;
        }

        public string ResolveSoundAssetPath(string relativeOrFileName)
        {
            if (string.IsNullOrWhiteSpace(relativeOrFileName)) return null;

            foreach (string root in GetMediaSearchRoots())
            {
                string direct = Path.Combine(root, relativeOrFileName);
                if (File.Exists(direct)) return direct;

                string inMoods = Path.Combine(root, "Moods", relativeOrFileName);
                if (File.Exists(inMoods)) return inMoods;
            }

            return null;
        }

        public MediaTrackInfo PickTrackForMood(OsirisMoodSnapshot mood)
        {
            string vaultRoot = GetPrimaryVideoVaultRoot();

            // 1. Tenta primeiro as faixas exatas definidas no moods.json
            if (mood != null && mood.SuggestedTracks.Count > 0 && Directory.Exists(vaultRoot))
            {
                var foundExplicit = new List<MediaTrackInfo>();
                foreach (string trackName in mood.SuggestedTracks)
                {
                    string full = Path.Combine(vaultRoot, trackName);
                    if (File.Exists(full))
                    {
                        foundExplicit.Add(new MediaTrackInfo
                        {
                            Title = Path.GetFileNameWithoutExtension(full),
                            FullPath = full,
                            Category = mood.Code,
                            IsVideo = VideoExtensions.Contains(Path.GetExtension(full).ToLowerInvariant())
                        });
                    }
                }

                if (foundExplicit.Count > 0)
                    return foundExplicit[_rng.Next(foundExplicit.Count)];
            }

            // 2. Caso contrário, escolhe qualquer faixa local disponível
            var all = new List<MediaTrackInfo>();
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
                        .Take(150);

                    foreach (string f in files)
                    {
                        all.Add(new MediaTrackInfo
                        {
                            Title = Path.GetFileNameWithoutExtension(f),
                            FullPath = f,
                            Category = new DirectoryInfo(Path.GetDirectoryName(f)).Name,
                            IsVideo = VideoExtensions.Contains(Path.GetExtension(f).ToLowerInvariant())
                        });
                    }
                }
                catch { }
            }

            return all.Count > 0 ? all[_rng.Next(all.Count)] : null;
        }
    }
}
