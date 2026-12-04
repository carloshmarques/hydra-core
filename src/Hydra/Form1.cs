using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Hydra.Kernel;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Hydra
{
    public partial class Form1 : Form
    {
        [DllImport("winmm.dll")]
        private static extern long mciSendString(string command, StringBuilder returnValue, int returnLength, IntPtr winHandle);

        private readonly HostDriverService _driver = new HostDriverService();
        private readonly IntegrityService _integrity = new IntegrityService();
        private readonly EventHorizonService _events = new EventHorizonService();
        private readonly HydraVoiceService _voice = new HydraVoiceService();
        private readonly SessionManager _session = new SessionManager();
        private readonly EmphaticPauseService _emphaticPause = new EmphaticPauseService();
        private readonly TerminalCommandService _commands;
        private readonly StargateChevronAuth _stargate = new StargateChevronAuth();

        private readonly List<string> _bootLogBuffer = new List<string>();
        private readonly PictureBox[] _chevronBoxes = new PictureBox[8];
        private TerminalControl _terminal;
        private string _authenticatedUser = "carlo";
        private int _driverStep = 0;
        private bool _handoverToDesktop = false;

        public Form1()
        {
            InitializeComponent();

            _commands = new TerminalCommandService(_session, _emphaticPause);

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.Bounds = Screen.PrimaryScreen.Bounds;
            this.KeyPreview = true;
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };

            pictureBox2.Visible = false;
            progressBar1.Minimum = 0;
            progressBar1.Maximum = 100;
            progressBar1.Value = 0;
            progressBar1.Visible = false;

            BuildStargateChevronGrid();

            this.Shown += Form1_Shown;
            this.Resize += (s, e) => CenterLayoutToCameraAxis();
            this.FormClosing += Form1_FormClosing;
        }

        private void BuildStargateChevronGrid()
        {
            for (int i = 0; i < 8; i++)
            {
                Panel hostPanel = (i < 4) ? panel1 : panel2;
                var box = new PictureBox
                {
                    Size = new Size(76, 76),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = Color.FromArgb(6, 10, 14),
                    BorderStyle = BorderStyle.FixedSingle,
                    Image = RenderHydraGlyphBitmap(i, active: false)
                };
                _chevronBoxes[i] = box;
                hostPanel.Controls.Add(box);
            }
            LayoutChevronBoxes();
        }

        private void LayoutChevronBoxes()
        {
            if (_chevronBoxes[0] == null) return;
            for (int side = 0; side < 2; side++)
            {
                Panel p = side == 0 ? panel1 : panel2;
                int boxSize = 76;
                int gap = 24;
                int totalHeight = (boxSize * 4) + (gap * 3);
                int startY = Math.Max(40, (p.ClientSize.Height - totalHeight) / 2);
                int x = (p.ClientSize.Width - boxSize) / 2;

                for (int row = 0; row < 4; row++)
                {
                    int idx = (side * 4) + row;
                    _chevronBoxes[idx].Location = new Point(x, startY + row * (boxSize + gap));
                }
            }
        }

        private void ResetStargateVisuals()
        {
            for (int i = 0; i < 8; i++)
            {
                if (_chevronBoxes[i] != null)
                {
                    var old = _chevronBoxes[i].Image;
                    _chevronBoxes[i].Image = RenderHydraGlyphBitmap(i, active: false);
                    old?.Dispose();
                }
            }
        }

        private void OnTerminalChevronEngaged(int stepIndex, string codeName)
        {
            if (stepIndex == 1)
            {
                string scanGif = ResolveAssetFile("img", "gif", "Scanning Artificial Intelligence GIF by xponentialdesign.gif");
                if (File.Exists(scanGif))
                {
                    pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
                    pictureBox1.ImageLocation = scanGif;
                    pictureBox1.Visible = true;
                }
            }

            if (stepIndex >= 1 && stepIndex <= 8)
            {
                int boxIdx = stepIndex - 1;
                var old = _chevronBoxes[boxIdx].Image;
                _chevronBoxes[boxIdx].Image = RenderHydraGlyphBitmap(boxIdx, active: true);
                old?.Dispose();
            }
            else if (stepIndex == 10)
            {
                pictureBox1.ImageLocation = null;
                var old = pictureBox1.Image;
                int boxSize = pictureBox1.Width > 0 ? pictureBox1.Width : 120;
                string activeUser = string.IsNullOrWhiteSpace(_session.ActiveUsername) ? _authenticatedUser : _session.ActiveUsername;
                var vault = new CryptoVaultService();
                string avatarPath = vault.GetUserAvatarPath(activeUser, _driver.SqlitePath);

                if (!string.IsNullOrWhiteSpace(avatarPath) && File.Exists(avatarPath))
                    pictureBox1.Image = RenderUserAvatarOnEventHorizon(avatarPath, boxSize);
                else
                    pictureBox1.Image = RenderGenericLoginIconOnObsidian(boxSize);

                old?.Dispose();
            }

        }

        private static Bitmap RenderUserAvatarOnEventHorizon(string avatarPath, int size)
        {
            int s = Math.Max(80, size);
            var canvas = new Bitmap(s, s);
            using (var g = Graphics.FromImage(canvas))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Black);

                using (var fs = new FileStream(avatarPath, FileMode.Open, FileAccess.Read))
                using (var raw = Image.FromStream(fs))
                {
                    int pad = 8;
                    int d = s - (pad * 2);
                    using (var path = new GraphicsPath())
                    {
                        path.AddEllipse(pad, pad, d, d);
                        g.SetClip(path);
                        g.DrawImage(raw, pad, pad, d, d);
                        g.ResetClip();
                    }
                }

                using (var pen = new Pen(Color.MediumSpringGreen, 2.5f))
                {
                    g.DrawEllipse(pen, 5, 5, s - 11, s - 11);
                }
            }
            return canvas;
        }


        private static string ResolveAssetFile(params string[] relativeParts)
        {
            DirectoryInfo dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(new[] { dir.FullName, "assets" }.Concat(relativeParts).ToArray());
                if (File.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            return string.Empty;
        }

        private static Bitmap RenderHydraGlyphBitmap(int index, bool active)
        {
            string[] glyphs = { "⟁", "⧖", "⟠", "⌬", "⧇", "⟐", "⧓", "⟇" };
            string[] codes = { "CH-01", "CH-02", "CH-03", "CH-04", "CH-05", "CH-06", "CH-07", "CH-08" };

            var bmp = new Bitmap(76, 76);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(active ? Color.FromArgb(8, 22, 32) : Color.FromArgb(4, 6, 10));

                Color border = active ? Color.Gold : Color.FromArgb(24, 52, 68);
                Color glyphColor = active ? Color.FromArgb(95, 195, 225) : Color.FromArgb(35, 65, 82);

                using (var pen = new Pen(border, active ? 2f : 1f))
                {
                    g.DrawRectangle(pen, 2, 2, 71, 71);
                    if (active)
                        g.DrawEllipse(pen, 11, 8, 53, 53);
                }

                using (var fnt = new Font("Segoe UI Symbol", 22F, FontStyle.Bold))
                using (var brush = new SolidBrush(glyphColor))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(glyphs[index % glyphs.Length], fnt, brush, new RectangleF(0, 4, 76, 54), sf);
                }

                using (var subFnt = new Font("Consolas", 7.5F, FontStyle.Bold))
                using (var subBrush = new SolidBrush(active ? Color.Gold : Color.FromArgb(45, 75, 90)))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                {
                    g.DrawString(codes[index % codes.Length], subFnt, subBrush, new RectangleF(0, 58, 76, 15), sf);
                }
            }
            return bmp;
        }

        private static Bitmap RenderGenericLoginIconOnObsidian(int size)
        {
            int s = Math.Max(80, size);
            var canvas = new Bitmap(s, s);
            using (var g = Graphics.FromImage(canvas))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Black);

                string icoPath = ResolveAssetFile("img", "svg", "usr-ico.png");
                if (File.Exists(icoPath))
                {
                    using (var raw = new Bitmap(icoPath))
                    {
                        var converted = new Bitmap(raw.Width, raw.Height);
                        for (int y = 0; y < raw.Height; y++)
                        {
                            for (int x = 0; x < raw.Width; x++)
                            {
                                Color px = raw.GetPixel(x, y);
                                int brightness = (px.R + px.G + px.B) / 3;
                                if (brightness > 200)
                                    converted.SetPixel(x, y, Color.Black);
                                else
                                    converted.SetPixel(x, y, Color.FromArgb(95, 195, 225));
                            }
                        }
                        int pad = s / 6;
                        g.DrawImage(converted, pad, pad, s - pad * 2, s - pad * 2);
                        converted.Dispose();
                    }
                }

                using (var pen = new Pen(Color.MediumSpringGreen, 2.2f))
                {
                    g.DrawEllipse(pen, 4, 4, s - 9, s - 9);
                }
            }
            return canvas;
        }

        private void Form1_Shown(object sender, EventArgs e)
        {
            this.ActiveControl = null;
            CenterLayoutToCameraAxis();

            timer1.Interval = 420;
            timer1.Tick += timer1_Tick;
            timer1.Start();
        }

        private void CenterLayoutToCameraAxis()
        {
            int sideWidth = 220;
            panel1.Width = sideWidth;
            panel2.Width = sideWidth;
            panel11.Width = this.ClientSize.Width - (sideWidth * 2);

            if (label1.Parent != null)
                label1.Left = (label1.Parent.ClientSize.Width - label1.Width) / 2;
            if (pictureBox1.Parent != null)
                pictureBox1.Left = (pictureBox1.Parent.ClientSize.Width - pictureBox1.Width) / 2;
            if (label3.Parent != null)
                label3.Left = (label3.Parent.ClientSize.Width - label3.Width) / 2;
            LayoutChevronBoxes();
        }
        private void timer1_Tick(object sender, EventArgs e)
        {
            try
            {
                switch (_driverStep)
                {
                    case 0:
                        string step1 = _driver.Step1_EnsureDirectoriesAndCloneTemplate();
                        _bootLogBuffer.Add($"[OK] {step1}");
                        _session.LogEvent("BOOT_STEP_1", step1);
                        _events.Record("SYS_BOOT", step1);
                        progressBar1.Value = 25;
                        _driverStep++;
                        break;
                    case 1:
                        string step2 = _driver.Step2_WriteInitialHostFromDefaults();
                        _bootLogBuffer.Add($"[OK] {step2}");
                        _session.LogEvent("BOOT_STEP_2", step2);
                        progressBar1.Value = 50;
                        _driverStep++;
                        break;
                    case 2:
                        string step3 = _driver.Step3_SyncWithSqlite();
                        _bootLogBuffer.Add($"[OK] {step3}");
                        _session.LogEvent("BOOT_STEP_3", step3);
                        progressBar1.Value = 75;
                        _driverStep++;
                        break;
                    case 3:
                        IntegrityReport integrity = _integrity.VerifyAndRepair();
                        _bootLogBuffer.Add($"[OK] {integrity.Summary}");
                        _session.LogEvent("INTEGRITY_CHECK", integrity.Summary);
                        _events.Record(integrity.IsHealthy ? "SYS_INTEGRITY_OK" : "SYS_INTEGRITY_WARN", integrity.Summary);
                        progressBar1.Value = 90;
                        _driverStep++;
                        break;
                    case 4:
                        progressBar1.Value = 100;
                        timer1.Stop();
                        progressBar1.Visible = false;
                        pictureBox2.Visible = false;
                        pictureBox2.SendToBack();
                        MountTerminalInPanel11();
                        break;
                }
            }
            catch (Exception ex)
            {
                timer1.Stop();
                _bootLogBuffer.Add($"[DRIVER ERROR] {ex.Message}");
                _session.LogEvent("DRIVER_ERROR", ex.Message);
                _events.Record("SYS_BOOT_ERR", ex.Message);
                Debug.WriteLine($"[DRIVER ERROR] {ex}");
                progressBar1.Visible = false;
                pictureBox2.Visible = true;
                MountTerminalInPanel11();
            }
        }
        private void MountTerminalInPanel11()
        {
            panel11.Controls.Clear();
            _terminal = new TerminalControl(_voice, _session, _commands, _events)
            {
                Dock = DockStyle.Fill
            };
            _terminal.ChevronStepEngaged += OnTerminalChevronEngaged;
            _terminal.LoginSucceeded += OnTerminalLoginSucceeded;
            _terminal.LogoutRequested += () =>
            {
                ResetStargateVisuals();
                _terminal.ResetToLoginPrompt();
            };
            _terminal.RebootRequested += () => Application.Restart();
            _terminal.PowerOffRequested += () => Application.Exit();
            panel11.Controls.Add(_terminal);
            _terminal.StartNarrative(_bootLogBuffer);
        }
        private void OnTerminalLoginSucceeded(string username)
        {
            _authenticatedUser = string.IsNullOrWhiteSpace(username) ? "carlo" : username.Trim();
            string displayUser = _authenticatedUser.Substring(0, 1).ToUpperInvariant() + _authenticatedUser.Substring(1);

            StargateAuthResult auth = _stargate.EngageDialSequence(_authenticatedUser, _authenticatedUser);
            _session.LogEvent("STARGATE_LOCK", $"Token={auth.StellarSessionToken} | Origin={auth.OriginCoordinate}");
            _events.Record("SYS_STARGATE_OPEN", $"Event horizon locked for {displayUser} [{auth.StellarSessionToken}]");

            var mediaDriver = new MediaCuratorDriver();
            string moodsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "OneDrive", "Videos", "Moods");

            string voivodSample = ResolveAudioAsset(moodsDir, mediaDriver, "we_are_connected.mp3");
            string cylonMp3 = ResolveAudioAsset(moodsDir, mediaDriver, "cylon_command.mp3");

            if (!string.IsNullOrEmpty(voivodSample))
            {
                Task.Run(() => PlaySingleMp3(voivodSample, "hydra_voivod"));
            }
            else
            {
                _voice.SpeakAsync("Point of origin engaged. We are connected.", interruptCurrent: true);
            }

            var mountTimer = new System.Windows.Forms.Timer { Interval = 7000 };

            mountTimer.Tick += (s, e) =>
            {
                mountTimer.Stop();
                mountTimer.Dispose();

                _handoverToDesktop = true;
                var desktop = new Desktop(_session, _emphaticPause, _voice, _events);
                desktop.Shown += (ds, de) =>
                {
                    if (!string.IsNullOrEmpty(cylonMp3))
                    {
                        Task.Run(() => PlaySingleMp3(cylonMp3, "hydra_cylon"));
                    }
                };
                desktop.FormClosed += (ds, de) =>
                {
                    if (_session.CurrentState == SessionState.Restarting)
                        Application.Restart();
                    else
                        Application.Exit();
                };
                desktop.Show();
                this.Hide();
            };
            mountTimer.Start();
        }

        private static string ResolveAudioAsset(string moodsDir, MediaCuratorDriver mediaDriver, string fileName)
        {
            string oneDriveCandidate = Path.Combine(moodsDir, fileName);
            if (File.Exists(oneDriveCandidate)) return oneDriveCandidate;

            string driverCandidate = mediaDriver.ResolveSoundAssetPath(fileName);
            if (!string.IsNullOrEmpty(driverCandidate) && File.Exists(driverCandidate)) return driverCandidate;

            string localAsset = ResolveAssetFile("sounds", fileName);
            if (!string.IsNullOrEmpty(localAsset) && File.Exists(localAsset)) return localAsset;

            localAsset = ResolveAssetFile("audio", fileName);
            if (!string.IsNullOrEmpty(localAsset) && File.Exists(localAsset)) return localAsset;

            return string.Empty;
        }

        private static void PlaySingleMp3(string path, string alias)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            try
            {
                mciSendString($"close {alias}", null, 0, IntPtr.Zero);
                long err = mciSendString($"open \"{path}\" alias {alias}", null, 0, IntPtr.Zero);
                if (err == 0)
                {
                    mciSendString($"play {alias} wait", null, 0, IntPtr.Zero);
                    mciSendString($"close {alias}", null, 0, IntPtr.Zero);
                    return;
                }
            }
            catch { }

            try
            {
                string escaped = path.Replace("'", "''");
                var psi = new ProcessStartInfo("powershell",
                    $"-NoProfile -WindowStyle Hidden -Command \"Add-Type -AssemblyName presentationCore; $p = New-Object System.Windows.Media.MediaPlayer; $p.Open([uri]'{escaped}'); $p.Volume = 1.0; $p.Play(); Start-Sleep -Milliseconds 6800; $p.Stop()\"")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                using (var proc = Process.Start(psi))
                {
                    proc?.WaitForExit(7500);
                }
            }
            catch { }
        }


        private void PlayAudioChainAsync(string firstPath, string secondPath)
        {
            Task.Run(() =>
            {
                try
                {
                    if (!string.IsNullOrEmpty(firstPath) && File.Exists(firstPath))
                    {
                        mciSendString("close hydra_s1", null, 0, IntPtr.Zero);
                        mciSendString($"open \"{firstPath}\" type mpegvideo alias hydra_s1", null, 0, IntPtr.Zero);
                        mciSendString("play hydra_s1 wait", null, 0, IntPtr.Zero);
                        mciSendString("close hydra_s1", null, 0, IntPtr.Zero);
                    }
                    if (!string.IsNullOrEmpty(secondPath) && File.Exists(secondPath))
                    {
                        mciSendString("close hydra_s2", null, 0, IntPtr.Zero);
                        mciSendString($"open \"{secondPath}\" type mpegvideo alias hydra_s2", null, 0, IntPtr.Zero);
                        mciSendString("play hydra_s2", null, 0, IntPtr.Zero);
                    }
                }
                catch { }
            });
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_handoverToDesktop)
            {
                _session.LogOut();
            }
        }
    }
}
