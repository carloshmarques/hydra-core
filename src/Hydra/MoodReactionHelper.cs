using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Hydra.Kernel;

namespace Hydra
{
    public static class MoodReactionHelper
    {
        private sealed class MoodTriggerRule
        {
            public string[] Keywords { get; set; }
            public string MediaHint { get; set; }
            public string Quip { get; set; }
        }

        private static readonly List<MoodTriggerRule> Rules = new List<MoodTriggerRule>
        {
            new MoodTriggerRule
            {
                Keywords = new[] { "tabaco", "cigarro", "cigarros", "fumar", "maço" },
                MediaHint = "gandalf",
                Quip = "GANDALF: P'ra tabaco há sempre dinheiro, meu caro Hobbit..."
            },
            new MoodTriggerRule
            {
                Keywords = new[] { "café", "cafe", "delta", "fava", "bica" },
                MediaHint = "cafe",
                Quip = "OSIRIS: Combustível nuclear carregado. Agora já podemos falar."
            },
            new MoodTriggerRule
            {
                Keywords = new[] { "dentista", "sns", "hff", "fisioterapia", "consulta" },
                MediaHint = "saude",
                Quip = "KEELIX: Coragem, comandante — dói menos do que um merge conflict!"
            },
            new MoodTriggerRule
            {
                Keywords = new[] { "pingo doce", "continente", "compras", "supermercado" },
                MediaHint = "compras",
                Quip = "KEELIX: Leva a lista ou voltas com o dobro e metade do que precisavas."
            },
            new MoodTriggerRule
            {
                Keywords = new[] { "serenal", "dormir", "sesta", "preguiça", "cansaço" },
                MediaHint = "sleep",
                Quip = "OSIRIS: Modo de repouso detetado — até os Cylons precisam de recarregar."
            }
        };

        private static Timer _revertTimer;

        public static void EvaluateTextAndReact(string inputText, PictureBox picUser, Action<string> onQuip)
        {
            if (string.IsNullOrWhiteSpace(inputText) || picUser == null) return;
            string lower = inputText.ToLowerInvariant();

            var matched = Rules.FirstOrDefault(r => r.Keywords.Any(k => lower.Contains(k)));
            if (matched == null) return;

            onQuip?.Invoke(matched.Quip);
            string mediaFile = FindMatchingMediaFile(matched.MediaHint);
            if (!string.IsNullOrEmpty(mediaFile) && File.Exists(mediaFile))
                if (!string.IsNullOrEmpty(mediaFile) && File.Exists(mediaFile))
            {
                try
                {
                    Image prev = picUser.Image;
                    picUser.Image = Image.FromFile(mediaFile);
                    picUser.SizeMode = PictureBoxSizeMode.Zoom;

                    _revertTimer?.Stop();
                    _revertTimer?.Dispose();
                    _revertTimer = new Timer { Interval = 12000 };
                    _revertTimer.Tick += (s, e) =>
                    {
                        _revertTimer.Stop();
                        if (!picUser.IsDisposed)
                        {
                            picUser.Image = prev;
                        }
                    };
                    _revertTimer.Start();
                }
                catch { }
            }
        }

        private static string FindMatchingMediaFile(string hint)
        {
            var host = new HostDriverService();
            string[] candidateDirs = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "moods"),
                Path.Combine(host.RepoRoot, "assets", "moods"),
                Path.Combine(host.RepoRoot, "src", "Hydra", "assets", "moods")
            };

            string[] exts = new[] { ".gif", ".png", ".jpg", ".jpeg", ".webp" };
            foreach (string dir in candidateDirs)
            {
                if (!Directory.Exists(dir)) continue;
                var files = Directory.GetFiles(dir);
                var hit = files.FirstOrDefault(f =>
                    exts.Contains(Path.GetExtension(f).ToLowerInvariant()) &&
                    Path.GetFileNameWithoutExtension(f).ToLowerInvariant().Contains(hint));
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
