using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Hydra.Kernel
{
    public sealed class ChevronLockStep
    {
        public int Index { get; set; }
        public string CodeName { get; set; }
        public string Telemetry { get; set; }
        public string VoiceCue { get; set; }
    }

    public sealed class StargateAuthResult
    {
        public bool IsAuthenticated { get; set; }
        public string StellarSessionToken { get; set; }
        public string OriginCoordinate { get; set; }
        public List<ChevronLockStep> Sequence { get; } = new List<ChevronLockStep>();
    }

    public sealed class StargateChevronAuth
    {
        private const long SpeedOfLightMs = 299792458L;

        private static readonly (string Star, double LightYears)[] AnchorStars =
        {
            ("SIRIUS-A", 8.60),
            ("VEGA-LYR", 25.04),
            ("BETELGEUSE", 548.00)
        };

        public StargateAuthResult EngageDialSequence(string username, string passphrase)
        {
            string cleanUser = string.IsNullOrWhiteSpace(username) ? "carlo" : username.Trim().ToLowerInvariant();
            string cleanPass = passphrase ?? string.Empty;
            string localIp = ResolveLocalIp();
            string machine = Environment.MachineName.ToUpperInvariant();

            string masterSeed = $"{SpeedOfLightMs}|{AnchorStars[0].LightYears}:{AnchorStars[1].LightYears}:{AnchorStars[2].LightYears}|{localIp}|{machine}|{cleanUser}|{cleanPass}";
            string fullHash = ComputeSha256(masterSeed);

            var result = new StargateAuthResult
            {
                IsAuthenticated = !string.IsNullOrWhiteSpace(cleanUser),
                StellarSessionToken = fullHash.Substring(0, 24).ToUpperInvariant(),
                OriginCoordinate = $"TERRA-PT // {localIp} // {machine}"
            };

            for (int i = 0; i < 3; i++)
            {
                var star = AnchorStars[i];
                double lightSeconds = Math.Round(star.LightYears * 31557600.0, 0);
                string hexSlice = fullHash.Substring(i * 4, 4).ToUpperInvariant();

                result.Sequence.Add(new ChevronLockStep
                {
                    Index = i + 1,
                    CodeName = $"CHEVRON {i + 1} // {star.Star}",
                    Telemetry = $"d={star.LightYears:0.00}ly | c·t={lightSeconds:E2}s | [{hexSlice}]",
                    VoiceCue = $"Chevron {i + 1} encoded."
                });
            }

            string[] hostVectors = { $"IP:{localIp}", $"NODE:{machine}", $"CULTURE:PT-PT" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i + 4;
                string hexSlice = fullHash.Substring((idx - 1) * 4, 4).ToUpperInvariant();
                result.Sequence.Add(new ChevronLockStep
                {
                    Index = idx,
                    CodeName = $"CHEVRON {idx} // {hostVectors[i]}",
                    Telemetry = $"VECTOR-LOCK [{hexSlice}]",
                    VoiceCue = $"Chevron {idx} encoded."
                });
            }

            string[] userVectors = { $"USR:{cleanUser.ToUpperInvariant()}", "ROLE:SUPERUSER", "VAULT:SHA256" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i + 7;
                string hexSlice = fullHash.Substring((idx - 1) * 4, 4).ToUpperInvariant();
                result.Sequence.Add(new ChevronLockStep
                {
                    Index = idx,
                    CodeName = $"CHEVRON {idx} // {userVectors[i]}",
                    Telemetry = $"KEY-SIG [{hexSlice}]",
                    VoiceCue = idx == 7 ? "Chevron 7 locked!" : $"Chevron {idx} encoded."
                });
            }

            result.Sequence.Add(new ChevronLockStep
            {
                Index = 10,
                CodeName = "POINT OF ORIGIN // EVENT HORIZON",
                Telemetry = $"TOKEN [{result.StellarSessionToken}]",
                VoiceCue = "Point of origin locked. Event horizon established."
            });

            return result;
        }

        private static string ResolveLocalIp()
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

        private static string ComputeSha256(string raw)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
