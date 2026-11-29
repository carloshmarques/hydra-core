using System;
using System.Collections.Generic;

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
        public OsirisMoodState State { get; set; }
        public string Label { get; set; }
        public string Subtitle { get; set; }
        public string WeatherBulletin { get; set; }
        public string PhilosophicalQuote { get; set; }
        public string SuggestedMediaFolder { get; set; }
    }

    public sealed class OsirisMoodCycler
    {
        private readonly List<OsirisMoodSnapshot> _states;
        private int _currentIndex;

        public OsirisMoodCycler()
        {
            _states = new List<OsirisMoodSnapshot>
            {
                new OsirisMoodSnapshot
                {
                    State = OsirisMoodState.FocoSereno,
                    Label = "SERENE CRUISE // Deep Flow",
                    Subtitle = "FOCO SERENO — Fluxo contínuo e mente limpa",
                    WeatherBulletin = "AMADORA 16°C // Nuvens altas sobre Sintra, vento calmo.",
                    PhilosophicalQuote = "\"Nenhum homem pode entrar duas vezes no mesmo rio.\" — Heraclitus",
                    SuggestedMediaFolder = "Ambient"
                },
                new OsirisMoodSnapshot
                {
                    State = OsirisMoodState.EmpreitadaAtiva,
                    Label = "ACTIVE BUILD // High Velocity",
                    Subtitle = "EMPREITADA ATIVA — Construção direta no núcleo",
                    WeatherBulletin = "REPÓRTER ESTRÁBICO // Rajadas de código fresco com probabilidade de café forte.",
                    PhilosophicalQuote = "\"O que resiste ao fluxo perde a forma; o que navega nele constrói.\" — Hydra Log",
                    SuggestedMediaFolder = "RockPT"
                },
                new OsirisMoodSnapshot
                {
                    State = OsirisMoodState.VigiliaNoturna,
                    Label = "NIGHT WATCH // Sovereign Silence",
                    Subtitle = "VIGÍLIA NOTURNA — Conforto visual máximo em Pure Obsidian",
                    WeatherBulletin = "AMADORA NOITE // Silêncio relativo no largo; radares em escuta passiva.",
                    PhilosophicalQuote = "\"Aqueles que estão acordados partilham um cosmos único.\" — Heraclitus",
                    SuggestedMediaFolder = "Nocturne"
                },
                new OsirisMoodSnapshot
                {
                    State = OsirisMoodState.ManhaClara,
                    Label = "CLEAR DAWN // Fresh Horizon",
                    Subtitle = "MANHÃ CLARA — Arranque orgânico e alinhamento diário",
                    WeatherBulletin = "AMADORA MANHÃ // Horizonte limpo entre a Reboleira e a Serra.",
                    PhilosophicalQuote = "\"Nunca fomos feitos para ser engrenagens de uma máquina fria.\" — D. H. Lawrence",
                    SuggestedMediaFolder = "Acoustic"
                }
            };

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

        private static int DetectInitialIndexByHour(int hour)
        {
            if (hour >= 6 && hour < 12) return 3;  // Manhã Clara
            if (hour >= 12 && hour < 19) return 0; // Foco Sereno
            if (hour >= 19 && hour < 23) return 1; // Empreitada Ativa
            return 2;                              // Vigília Noturna
        }
    }
}
