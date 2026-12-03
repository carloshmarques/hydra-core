using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Hydra.Kernel
{
    public sealed class UserPreferencesSnapshot
    {
        public string Tema { get; set; } = "HydraOS // Pure Obsidian";
        public string PowerMode { get; set; } = "HighPerf";
        public bool EffectsEnabled { get; set; } = true;
        public string UtilizadorPadrao { get; set; } = "carlo";
        public string CodigoUtilizador { get; set; } = "USR-001";
    }

    public sealed class PreferenceDriverService
    {
        private readonly string _defaultsPath;

        public PreferenceDriverService(string activeDataDir)
        {
            _defaultsPath = Path.Combine(activeDataDir, "defaults.cfg");
        }

        public UserPreferencesSnapshot Load()
        {
            var prefs = new UserPreferencesSnapshot();
            if (!File.Exists(_defaultsPath)) return prefs;

            try
            {
                string raw = File.ReadAllText(_defaultsPath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw)) return prefs;

                JObject root = JObject.Parse(raw);
                JObject p = root["preferencias"] as JObject ?? root;

                prefs.Tema = p["tema"]?.ToString() ?? p["theme"]?.ToString() ?? prefs.Tema;
                prefs.PowerMode = p["power_mode"]?.ToString() ?? p["powerMode"]?.ToString() ?? prefs.PowerMode;
                prefs.EffectsEnabled = p["effects_enabled"]?.Value<bool>()
                                       ?? p["effectsEnabled"]?.Value<bool>()
                                       ?? prefs.EffectsEnabled;
                prefs.UtilizadorPadrao = p["utilizador_padrao"]?.ToString() ?? prefs.UtilizadorPadrao;
                prefs.CodigoUtilizador = p["codigo_utilizador"]?.ToString() ?? prefs.CodigoUtilizador;
            }
            catch
            {
                // Mantém valores por omissão seguros em caso de ficheiro parcial
            }

            return prefs;
        }

        public void Save(UserPreferencesSnapshot prefs)
        {
            if (prefs == null) return;

            JObject root = new JObject();
            if (File.Exists(_defaultsPath))
            {
                try
                {
                    string existing = File.ReadAllText(_defaultsPath, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(existing))
                        root = JObject.Parse(existing);
                }
                catch { root = new JObject(); }
            }

            root["first_use"] = false;
            root["preferencias"] = new JObject
            {
                ["tema"] = prefs.Tema,
                ["power_mode"] = prefs.PowerMode,
                ["effects_enabled"] = prefs.EffectsEnabled,
                ["utilizador_padrao"] = prefs.UtilizadorPadrao,
                ["codigo_utilizador"] = prefs.CodigoUtilizador,
                ["atualizado_em"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };

            Directory.CreateDirectory(Path.GetDirectoryName(_defaultsPath));
            File.WriteAllText(_defaultsPath, root.ToString(Formatting.Indented), Encoding.UTF8);
        }
    }
}
