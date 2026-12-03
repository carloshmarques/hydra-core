using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Hydra.Kernel;

namespace Hydra
{
    public partial class TerminalControl : UserControl
    {
        private enum TerminalState
        {
            BootNarrative,
            AwaitingUsername,
            AwaitingPassword,
            DialingStargate,
            InteractiveShell
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);
        private const int WM_SETREDRAW = 0x0b;

        private readonly RichTextBox _rtb;
        private readonly Timer _narrativeTimer;
        private readonly Timer _stargateTimer;
        private readonly Timer _cursorTimer;
        private readonly Queue<string> _narrativeQueue = new Queue<string>();
        private readonly Queue<ChevronLockStep> _stargateQueue = new Queue<ChevronLockStep>();
        private readonly List<string> _lineBuffer = new List<string>();
        private readonly HydraVoiceService _voice;
        private readonly SessionManager _session;
        private readonly TerminalCommandService _commands;
        private readonly EventHorizonService _events;
        private readonly CryptoVaultService _vault = new CryptoVaultService();
        private readonly StargateChevronAuth _stargate = new StargateChevronAuth();
        private readonly string _sqlitePath;
        private readonly bool _isFastBoot;

        private List<string> _activeDecodeFrames = null;
        private int _activeDecodeIndex = 0;

        private TerminalState _state = TerminalState.BootNarrative;
        private string _currentInput = string.Empty;
        private string _pendingUsername = string.Empty;
        private string _authenticatedUserToLaunch = string.Empty;
        private bool _isFirstTimeSetup = false;
        private bool _cursorVisible = true;

        public event Action<string> LoginSucceeded;
        public event Action LogoutRequested;
        public event Action RebootRequested;
        public event Action PowerOffRequested;
        public event Action<int, string> ChevronStepEngaged;


        public TerminalControl(
            HydraVoiceService voice = null,
            SessionManager session = null,
            TerminalCommandService commands = null,
            EventHorizonService events = null)
        {
            InitializeComponent();

            _voice = voice ?? new HydraVoiceService();
            _session = session ?? new SessionManager();
            _events = events ?? new EventHorizonService();
            _commands = commands ?? new TerminalCommandService(_session, new EmphaticPauseService());
            _isFastBoot = Environment.GetCommandLineArgs().Any(a => a.Equals("--fast", StringComparison.OrdinalIgnoreCase));

            var driver = new HostDriverService();
            _sqlitePath = driver.SqlitePath;

            this.BackColor = Color.Black;
            this.ForeColor = Color.White;
            this.DoubleBuffered = true;

            _rtb = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Black,
                ForeColor = Color.FromArgb(215, 225, 235),
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                ScrollBars = RichTextBoxScrollBars.None,
                WordWrap = false,
                TabStop = true,
                Font = new Font("Consolas", 11F, FontStyle.Regular)
            };

            _rtb.KeyPress += Rtb_KeyPress;
            _rtb.KeyDown += Rtb_KeyDown;
            this.Controls.Add(_rtb);

            _narrativeTimer = new Timer { Interval = 140 };
            _narrativeTimer.Tick += NarrativeTimer_Tick;

            _stargateTimer = new Timer { Interval = _isFastBoot ? 65 : 260 };
            _stargateTimer.Tick += StargateTimer_Tick;

            _cursorTimer = new Timer { Interval = 530 };
            _cursorTimer.Tick += (s, e) =>
            {
                if (_state != TerminalState.BootNarrative && _state != TerminalState.DialingStargate)
                {
                    _cursorVisible = !_cursorVisible;
                    RenderBuffer();
                }
            };

            this.Resize += (s, e) => RenderBuffer();
        }

        private void BeginUpdate()
        {
            if (_rtb.IsHandleCreated)
                SendMessage(_rtb.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
        }

        private void EndUpdate()
        {
            if (_rtb.IsHandleCreated)
            {
                SendMessage(_rtb.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
                _rtb.Invalidate();
            }
        }

        public static (int MaxLines, int MaxChars) GetTerminalCapacity(Font font, Size containerSize)
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                SizeF charSize = g.MeasureString("W", font);
                int maxLines = Math.Max(4, (int)(containerSize.Height / charSize.Height) - 1);
                int maxChars = Math.Max(20, (int)(containerSize.Width / charSize.Width) - 2);
                return (maxLines, maxChars);
            }
        }

        public void StartNarrative(IEnumerable<string> bootLogs)
        {
            _lineBuffer.Clear();
            _narrativeQueue.Clear();
            _stargateQueue.Clear();
            _activeDecodeFrames = null;
            _activeDecodeIndex = 0;
            _currentInput = string.Empty;
            _state = TerminalState.BootNarrative;

            _narrativeQueue.Enqueue("HYDRA OS Kernel Shell v0.1.0 [tty1]");
            _narrativeQueue.Enqueue("--------------------------------------------------");

            if (bootLogs != null)
            {
                foreach (var log in bootLogs)
                    _narrativeQueue.Enqueue(log);
            }

            _isFirstTimeSetup = !_vault.HasVault;
            _narrativeQueue.Enqueue("[OK] Core services initialized.");
            _narrativeQueue.Enqueue(_isFirstTimeSetup
                ? "[READY] First-time cryptographic vault setup required."
                : "[READY] Stargate authentication required to mount Desktop.");

            _cursorTimer.Start();

            if (_isFastBoot)
            {
                while (_narrativeQueue.Count > 0)
                    AppendLine(_narrativeQueue.Dequeue());
                TransitionToUsernamePrompt();
                _rtb.Focus();
                return;
            }

            _narrativeTimer.Interval = 120;
            _narrativeTimer.Start();
            _rtb.Focus();
        }

        public void ResetToLoginPrompt()
        {
            _currentInput = string.Empty;
            _pendingUsername = string.Empty;
            _isFirstTimeSetup = !_vault.HasVault;
            AppendLine("[READY] Session closed. Authentication required.");
            TransitionToUsernamePrompt();
            _rtb.Focus();
        }

        private void NarrativeTimer_Tick(object sender, EventArgs e)
        {
            if (_activeDecodeFrames != null && _activeDecodeIndex < _activeDecodeFrames.Count)
            {
                if (_lineBuffer.Count > 0)
                {
                    _lineBuffer[_lineBuffer.Count - 1] = _activeDecodeFrames[_activeDecodeIndex];
                    RenderBuffer();
                }

                _activeDecodeIndex++;
                if (_activeDecodeIndex >= _activeDecodeFrames.Count)
                {
                    _activeDecodeFrames = null;
                    _narrativeTimer.Interval = 160;
                }
                return;
            }

            if (_narrativeQueue.Count > 0)
            {
                string nextLine = _narrativeQueue.Dequeue();
                var (_, maxChars) = GetTerminalCapacity(_rtb.Font, _rtb.ClientSize);
                if (nextLine.Length > maxChars)
                    nextLine = nextLine.Substring(0, maxChars - 3) + "...";

                if (nextLine.StartsWith("---"))
                {
                    AppendLine(nextLine);
                }
                else
                {
                    _activeDecodeFrames = HydraLanguageService.BuildDecodeFrames(nextLine, 7);
                    _activeDecodeIndex = 1;
                    _lineBuffer.Add(_activeDecodeFrames[0]);
                    RenderBuffer();
                    _narrativeTimer.Interval = 26;
                }
            }
            else
            {
                _narrativeTimer.Stop();
                TransitionToUsernamePrompt();
            }
        }

        private void TransitionToUsernamePrompt()
        {
            AppendLine("Type -h or help to see available commands (poweroff, restart).");
            _state = TerminalState.AwaitingUsername;
            _currentInput = string.Empty;
            _cursorVisible = true;
            _session.BeginAuthentication();

            if (!_isFastBoot)
            {
                if (_isFirstTimeSetup)
                    _voice.SpeakAsync("Welcome to Hydra Core. Please create your master username.");
                else
                    _voice.SpeakAsync("Hydra core online. Please identify yourself.");
            }

            RenderBuffer();
        }

        private void BeginStargateSequence(string username, string password)
        {
            _stargateQueue.Clear();
            var dialResult = _stargate.EngageDialSequence(username, password);
            foreach (var step in dialResult.Sequence)
                _stargateQueue.Enqueue(step);

            _authenticatedUserToLaunch = username;
            _state = TerminalState.DialingStargate;
            AppendLine($"[SYS] Engaging Stargate dial sequence ({dialResult.OriginCoordinate})...");
            _stargateTimer.Interval = _isFastBoot ? 65 : 260;
            _stargateTimer.Start();
        }

        private void StargateTimer_Tick(object sender, EventArgs e)
        {
            if (_stargateQueue.Count > 0)
            {
                var step = _stargateQueue.Dequeue();
                string prefix = step.Index == 10 ? "[READY]" : "[CHEVRON]";
                AppendLine($"{prefix} {step.CodeName} -> {step.Telemetry}");
                if (!_isFastBoot && (step.Index == 7 || step.Index == 10))
                    _voice.SpeakAsync(step.VoiceCue, interruptCurrent: true);
                ChevronStepEngaged?.Invoke(step.Index, step.CodeName);
                return;
            }

            _stargateTimer.Stop();
            AppendLine($"[OK] Access granted. Welcome back, {_authenticatedUserToLaunch} [su].");
            AppendLine("[OK] Mounting Desktop environment...");
            _voice.SpeakAsync($"Event horizon established. Welcome back, {_authenticatedUserToLaunch}.", interruptCurrent: true);
            _state = TerminalState.InteractiveShell;
            RenderBuffer();
            LoginSucceeded?.Invoke(_authenticatedUserToLaunch);
        }
        private void Rtb_KeyDown(object sender, KeyEventArgs e)
        {
            if (_state == TerminalState.BootNarrative || _state == TerminalState.DialingStargate)
            {
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Back)
            {
                if (_currentInput.Length > 0)
                {
                    _currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
                    _cursorVisible = true;
                    RenderBuffer();
                }
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                HandleEnterKey();
            }
        }
        private void Rtb_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (_state == TerminalState.BootNarrative || _state == TerminalState.DialingStargate)
            {
                e.Handled = true;
                

                return;
            }
            if (!char.IsControl(e.KeyChar))
            {
                _currentInput += e.KeyChar;
                _cursorVisible = true;
                RenderBuffer();
                e.Handled = true;
            }
        }
        private void HandleEnterKey()
        {
            string submitted = _currentInput.Trim();
            if (_state == TerminalState.AwaitingUsername)
            {
                AppendLine($"{GetPromptPrefix()}{submitted}");
                _currentInput = string.Empty;
                if (string.IsNullOrWhiteSpace(submitted))
                {
                    AppendLine("[!] Username cannot be empty.");
                    RenderBuffer();
                    return;
                }
                string cmdLower = submitted.ToLowerInvariant();
                if (cmdLower == "-h" || cmdLower == "help")
                {
                    AppendLine("Available pre-login commands:");
                    AppendLine("  poweroff  - Shut down HydraOS session safely");
                    AppendLine("  restart   - Restart HydraOS Kernel Shell");
                    AppendLine("      - Enter username to authenticate");
                    RenderBuffer();
                    return;
                }
                if (cmdLower == "poweroff")
                {
                    AppendLine("[SYS] Initiating HydraOS poweroff...");
                    _events.Record("SYS_POWEROFF", "System poweroff requested at login prompt");
                    RenderBuffer();
                    PowerOffRequested?.Invoke();
                    return;
                }
                if (cmdLower == "restart" || cmdLower == "reboot")
                {
                    AppendLine("[SYS] Rebooting HydraOS Kernel Shell...");
                    _events.Record("SYS_REBOOT", "System reboot requested at login prompt");
                    RenderBuffer();
                    RebootRequested?.Invoke();
                    return;
                }
                _pendingUsername = submitted;
                _state = TerminalState.AwaitingPassword;
                if (_isFirstTimeSetup)
                {
                    AppendLine("[!] Enter master password (min 8 chars) or type 'genpass' for a random key.");
                }
                if (!_isFastBoot)
                    _voice.SpeakAsync(_isFirstTimeSetup ? "Set your encryption key." : "Enter access key.");
                RenderBuffer();
            }
            else if (_state == TerminalState.AwaitingPassword)
            {
                string masked = new string('*', submitted.Length);
                AppendLine($"{GetPromptPrefix()}{masked}");
                _currentInput = string.Empty;
                if (string.IsNullOrWhiteSpace(submitted))
                {
                    AppendLine("[!] Password cannot be empty.");
                    RenderBuffer();
                    return;
                }
                if (_isFirstTimeSetup)
                {
                    string finalPassword = submitted;
                    if (submitted.Equals("genpass", StringComparison.OrdinalIgnoreCase) ||
                    submitted.Equals("random", StringComparison.OrdinalIgnoreCase))
                    {
                        finalPassword = CryptoVaultService.GenerateStrongPassword(16);
                        AppendLine($"[OK] Generated random 16-char master key: {finalPassword}");
                        AppendLine("[!] Save this key securely! Key custody is solely the user's responsibility.");
                    }
                    else if (finalPassword.Length < 8)
                    {
                        AppendLine("[!] Security policy: password must be at least 8 characters long (or type 'genpass').");
                        AppendLine("    Note: Key custody is solely the user's responsibility.");
                        if (!_isFastBoot)
                            _voice.SpeakAsync("Password must be at least eight characters.");
                        RenderBuffer();
                        return;
                    }
                    _vault.InitializeFirstSuperUser(_pendingUsername, finalPassword, _sqlitePath);
                    _session.StartSession(_pendingUsername, "su");
                    _events.Record("SYS_VAULT_INIT", $"Master vault created for {_pendingUsername}");
                    AppendLine($"[OK] Vault encrypted. Superuser '{_pendingUsername}' registered.");
                    BeginStargateSequence(_pendingUsername, finalPassword);
                }
                else
                {
                    if (_vault.AuthenticateAndTouchSqlite(_pendingUsername, submitted, _sqlitePath))
                    {
                        _session.StartSession(_pendingUsername, "su");
                        _events.Record("SYS_LOGIN_OK", $"User {_pendingUsername} [su] authenticated");
                        BeginStargateSequence(_pendingUsername, submitted);
                    }
                    else
                    {
                        _session.LogEvent("AUTH_FAILED", $"Invalid credentials for '{_pendingUsername}'");
                        _events.Record("SYS_LOGIN_FAIL", $"Failed login attempt for {_pendingUsername}");
                        AppendLine("[DENIED] Chevron lock failed: invalid username or password.");
                        if (!_isFastBoot)
                            _voice.SpeakAsync("Access denied.");
                        _state = TerminalState.AwaitingUsername;
                        RenderBuffer();
                    }
                }
            }
            else if (_state == TerminalState.InteractiveShell)
            {
                AppendLine($"{GetPromptPrefix()}{submitted}");
                _currentInput = string.Empty;
                if (!string.IsNullOrWhiteSpace(submitted))
                {
                    var result = _commands.Execute(submitted);
                    if (result.Action == TerminalAction.ClearScreen)
                    {
                        _lineBuffer.Clear();
                        RenderBuffer();
                        return;
                    }
                    if (!string.IsNullOrWhiteSpace(result.Output))
                    {
                        foreach (string line in result.Output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                            AppendLine(line);
                    }
                    if (!string.IsNullOrWhiteSpace(result.SpeechText))
                        _voice.SpeakAsync(result.SpeechText);
                    RenderBuffer();
                    switch (result.Action)
                    {
                        case TerminalAction.LogOut:
                            _events.Record("SYS_LOGOUT", "User logged out via CLI");
                            LogoutRequested?.Invoke();
                            break;
                        case TerminalAction.Reboot:
                            _events.Record("SYS_REBOOT", "System reboot requested via CLI");
                            RebootRequested?.Invoke();
                            break;
                        case TerminalAction.PowerOff:
                            _events.Record("SYS_POWEROFF", "System poweroff requested via CLI");
                            PowerOffRequested?.Invoke();
                            break;
                    }
                }
            }
        }
        private string GetPromptPrefix()
        {
            if (_state == TerminalState.AwaitingUsername) return "username: ";
            if (_state == TerminalState.AwaitingPassword) return "password: ";
            string u = string.IsNullOrWhiteSpace(_session.ActiveUsername) ? "carlo" : _session.ActiveUsername;
            return $"{u}@HydraOS:~$ ";
        }
        private void AppendLine(string line)
        {
            _lineBuffer.Add(line);
            RenderBuffer();
        }
        private void RenderBuffer()
        {
            if (_rtb == null || _rtb.IsDisposed) return;
            var (maxLines, _) = GetTerminalCapacity(_rtb.Font, _rtb.ClientSize);
            var visible = _lineBuffer.Skip(Math.Max(0, _lineBuffer.Count - (maxLines - 1))).ToList();
            bool showInputLine = (_state != TerminalState.BootNarrative && _state != TerminalState.DialingStargate);
            BeginUpdate();
            _rtb.Clear();
            for (int i = 0; i < visible.Count; i++)
            {
                AppendColoredTerminalLine(visible[i]);
                if (i < visible.Count - 1 || showInputLine)
                    _rtb.AppendText(Environment.NewLine);
            }
            if (showInputLine)
            {
                string prompt = GetPromptPrefix();
                string inputDisplay = _state == TerminalState.AwaitingPassword
                ? new string('*', _currentInput.Length)
                : _currentInput;
                string cursor = _cursorVisible ? "_" : " ";
                AppendColoredSegment(prompt, Color.FromArgb(95, 195, 225), FontStyle.Bold);
                AppendColoredSegment(inputDisplay, Color.White, FontStyle.Regular);
                AppendColoredSegment(cursor, Color.MediumSpringGreen, FontStyle.Bold);
            }
            EndUpdate();
        }
        private void AppendColoredTerminalLine(string line)
        {
            if (line.StartsWith("[OK]"))
            {
                AppendColoredSegment("[OK]", Color.MediumSpringGreen, FontStyle.Bold);
                AppendColoredSegment(line.Substring(4), Color.FromArgb(215, 225, 235), FontStyle.Regular);
            }
            else if (line.StartsWith("[READY]"))
            {
                AppendColoredSegment("[READY]", Color.FromArgb(95, 195, 225), FontStyle.Bold);
                AppendColoredSegment(line.Substring(7), Color.FromArgb(215, 225, 235), FontStyle.Regular);
            }
            else if (line.StartsWith("[CHEVRON]"))
            {
                AppendColoredSegment("[CHEVRON]", Color.Gold, FontStyle.Bold);
                AppendColoredSegment(line.Substring(9), Color.FromArgb(200, 230, 255), FontStyle.Regular);
            }
            else if (line.StartsWith("[SYS]"))
            {
                AppendColoredSegment("[SYS]", Color.DeepSkyBlue, FontStyle.Bold);
                AppendColoredSegment(line.Substring(5), Color.FromArgb(215, 225, 235), FontStyle.Regular);
            }
            else if (line.StartsWith("[!]"))
            {
                AppendColoredSegment("[!]", Color.Gold, FontStyle.Bold);
                AppendColoredSegment(line.Substring(3), Color.Gold, FontStyle.Regular);
            }
            else if (line.StartsWith("[DENIED]"))
            {
                AppendColoredSegment("[DENIED]", Color.IndianRed, FontStyle.Bold);
                AppendColoredSegment(line.Substring(8), Color.IndianRed, FontStyle.Regular);
            }
            else if (line.StartsWith("HYDRA OS Kernel Shell"))
            {
                AppendColoredSegment(line, Color.FromArgb(95, 195, 225), FontStyle.Bold);
            }
            else
            {
                AppendColoredSegment(line, Color.FromArgb(215, 225, 235), FontStyle.Regular);
            }
        }
        private void AppendColoredSegment(string text, Color color, FontStyle style)
        {
            _rtb.SelectionStart = _rtb.TextLength;
            _rtb.SelectionLength = 0;
            _rtb.SelectionColor = color;
            _rtb.SelectionFont = new Font(_rtb.Font, style);
            _rtb.AppendText(text);
        }
    }
}