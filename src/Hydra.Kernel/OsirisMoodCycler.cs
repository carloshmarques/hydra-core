using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;

namespace Hydra.Kernel
{
    public enum OsirisMoodState
    {
        ManhaClara,
        FocoSereno,
        EmpreitadaAtiva,
        VigiliaNoturna
    }

    public sealed class OsirisMoodSnapshot
    {
        public string Code { get; set; }
        public OsirisMoodState State { get; set; }
        public string Label { get; set; }
        public string Subtitle { get; set; }
        public string AccentHex { get; set; }
        public string WeatherBulletin { get; set; }
        public string PhilosophicalQuote { get; set; }
        public string SuggestedMediaFolder { get; set; }
        public string GifHighlight { get; set; }
        public string SoundEffectFile { get; set; }
        public List<string> SuggestedTracks { get; } = new List<string>();
    }

    public sealed class OsirisMoodCycler
    {
        private readonly List<OsirisMoodSnapshot> _states = new List<OsirisMoodSnapshot>();
        private int _currentIndex;

        public OsirisMoodCycler(string activeDataDir = null)
        {
            TryLoadFromJson(activeDataDir);
            if (_states.Count == 0)
                LoadBuiltInStates();

            _currentIndex = DetectInitialIndexByHour(DateTime.Now.Hour);
        }

        public OsirisMoodSnapshot Current => _states[_currentIndex];

        public OsirisMoodSnapshot Next()
        {
            _currentIndex = (_currentIndex + 1) % _states.Count;
            return Current;
        }

        public OsirisMoodSnapshot SetMood(OsirisMoodState target)
        {
            int found = _states.FindIndex(s => s.State == target);
            if (found >= 0) _currentIndex = found;
            return Current;
        }

        private void TryLoadFromJson(string activeDataDir)
        {
            try
            {
                string dataDir = activeDataDir ?? new HostDriverService().ActiveDataDir;
                string path = Path.Combine(dataDir, "moods.json");
                if (!File.Exists(path)) return;

                string raw = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw)) return;

                JObject root = JObject.Parse(raw);
                if (!(root["moods"] is JArray arr)) return;

                foreach (JObject m in arr)
                {
                    string code = m["codigo"]?.ToString() ?? "FOCO_SERENO";
                    string nome = m["nome"]?.ToString() ?? "Foco Sereno";
                    string msg = m["mensagem"]?.ToString() ?? string.Empty;
                    JObject media = m["media"] as JObject;

                    var snap = new OsirisMoodSnapshot
                    {
                        Code = code,
                        State = ParseState(code),
                        Label = $"{code} // {nome}",
                        Subtitle = $"{nome.ToUpperInvariant()} — {msg}",
                        AccentHex = m["acento_hex"]?.ToString() ?? "#5FC3E1",
                        WeatherBulletin = $"AMADORA // {msg}",
                        PhilosophicalQuote = msg,
                        SuggestedMediaFolder = media?["pasta_visual"]?.ToString() ?? "Moods",
                        GifHighlight = media?["gif_destaque"]?.ToString() ?? string.Empty,
                        SoundEffectFile = media?["efeito_sonoro"]?.ToString() ?? "cylon_command.mp3"
                    };

                    if (media?["faixas_sugeridas"] is JArray tracks)
                    {
                        foreach (var t in tracks)
                            snap.SuggestedTracks.Add(t.ToString());
                    }

                    _states.Add(snap);
                }
            }
            catch
            {
                _states.Clear();
            }
        }

        private static OsirisMoodState ParseState(string code)
        {
            switch ((code ?? "").ToUpperInvariant())
            {
                case "EMPREITADA_ATIVA": return OsirisMoodState.EmpreitadaAtiva;
                case "VIGILIA_NOTURNA": return OsirisMoodState.VigiliaNoturna;
                case "MANHA_CLARA": return OsirisMoodState.ManhaClara;
                default: return OsirisMoodState.FocoSereno;
            }
        }

        private void LoadBuiltInStates()
        {
            _states.Add(new OsirisMoodSnapshot
            {
                Code = "FOCO_SERENO",
                State = OsirisMoodState.FocoSereno,
                Label = "SERENE CRUISE // Deep Flow",
                Subtitle = "FOCO SERENO — Fluxo contínuo e mente limpa",
                AccentHex = "#5FC3E1",
                WeatherBulletin = "AMADORA 16°C // Nuvens altas sobre Sintra, vento calmo.",
                PhilosophicalQuote = "\"Nenhum homem pode entrar duas vezes no mesmo rio.\" — Heraclitus",
                SuggestedMediaFolder = "Moods\\CITAÇÕES",
                SoundEffectFile = "By your command... Cylon saying 'By your command'.mp3"
            });
            _states.Add(new OsirisMoodSnapshot
            {
                Code = "EMPREITADA_ATIVA",
                State = OsirisMoodState.EmpreitadaAtiva,
                Label = "ACTIVE BUILD // High Velocity",
                Subtitle = "EMPREITADA ATIVA — Construção direta no núcleo",
                AccentHex = "#00FA9A",
                WeatherBulletin = "REPÓRTER ESTRÁBICO // Rajadas de código fresco com probabilidade de café forte.",
                PhilosophicalQuote = "\"O que resiste ao fluxo perde a forma; o que navega nele constrói.\" — Hydra Log",
                SuggestedMediaFolder = "Moods\\D'oh",
                GifHighlight = "Moods\\homer_use_the_forks.gif",
                SoundEffectFile = "cylon_command.mp3"
            });
            _states.Add(new OsirisMoodSnapshot
            {
                Code = "VIGILIA_NOTURNA",
                State = OsirisMoodState.VigiliaNoturna,
                Label = "NIGHT WATCH // Sovereign Silence",
                Subtitle = "VIGÍLIA NOTURNA — Conforto visual máximo em Pure Obsidian",
                AccentHex = "#DA70D6",
                WeatherBulletin = "AMADORA NOITE // Silêncio relativo no largo; radares em escuta passiva.",
                PhilosophicalQuote = "\"Aqueles que estão acordados partilham um cosmos único.\" — Heraclitus",
                SuggestedMediaFolder = "Moods\\Gloomy sunday",
                SoundEffectFile = "By your command... Cylon saying 'By your command'.mp3"
            });
            _states.Add(new OsirisMoodSnapshot
            {
                Code = "MANHA_CLARA",
                State = OsirisMoodState.ManhaClara,
                Label = "CLEAR DAWN // Fresh Horizon",
                Subtitle = "MANHÃ CLARA — Arranque orgânico e alinhamento diário",
                AccentHex = "#009688",
                WeatherBulletin = "AMADORA MANHÃ // Horizonte limpo entre a Reboleira e a Serra.",
                PhilosophicalQuote = "\"Nunca fomos feitos para ser engrenagens de uma máquina fria.\" — D. H. Lawrence",
                SuggestedMediaFolder = "Moods\\WALLPAPERS",
                SoundEffectFile = "cylon_command.mp3"
            });
        }

        private static int DetectInitialIndexByHour(int hour)
        {
            if (hour >= 6 && hour < 12) return 3;  // Manhã Clara
            if (hour >= 12 && hour < 19) return 0; // Foco Sereno
            if (hour >= 19 && hour < 23) return 1; // Empreitada Ativa
            return 2;                              // Vigília Noturna
        }
    }
}
