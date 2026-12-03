# -*- coding: utf-8 -*-
import ctypes
import subprocess
from datetime import datetime
from pathlib import Path
from codex import get_entry
from typewriter import typewriter, _close_voice_pipe


class Session:
    def __init__(self, base_dir: Path, db_path: Path):
        self.base_dir = base_dir
        self.db_path = db_path
        self.started_at = datetime.now()
        self.session_id = self.started_at.strftime("%Y%m%d_%H%M%S")
        self.logs_root = base_dir / "data" / "logs"
        self.session_dir = self.logs_root / self.session_id
        self.log_file = self.session_dir / "session_logs.txt"
        self._tray_proc = None

    def report(self, code: str, action_msg: str, result_msg: str) -> None:
        tag_action = get_entry(self.db_path, code)["code"]
        tag_ok = get_entry(self.db_path, "OK")["code"]

        typewriter(f"[{tag_action}] {action_msg}", self.log_file)
        typewriter(f"[{tag_ok}] Report: {result_msg}", self.log_file)

    def start(self) -> None:
        self.session_dir.mkdir(parents=True, exist_ok=True)

        date_ampm = self.started_at.strftime("%d/%m/%Y-%p")
        time_hms = self.started_at.strftime("%H:%M:%S")
        tag_log = get_entry(self.db_path, "LOG")["code"]

        typewriter(
            f"[{tag_log}] On {date_ampm}, HydraOS started at {time_hms} ({self.started_at.hour} hours, {self.started_at.minute} min, {self.started_at.second} sec).",
            self.log_file,
        )

        self.report(
            "SYS",
            f"Session directory '{self.session_id}' is being created at {self.session_dir}...",
            f"Session log initialized -> {self.log_file.name}",
        )

    def send_to_tray(self) -> None:
        hwnd = ctypes.windll.kernel32.GetConsoleWindow()
        if hwnd:
            ctypes.windll.user32.ShowWindow(hwnd, 0)

        if self._tray_proc is None or self._tray_proc.poll() is not None:
            ps_tray = (
                "Add-Type -AssemblyName System.Windows.Forms; "
                "Add-Type -AssemblyName System.Drawing; "
                "$ni = New-Object System.Windows.Forms.NotifyIcon; "
                "$ni.Icon = [System.Drawing.SystemIcons]::Shield; "
                f"$ni.Text = 'HydraOS Kernel ({self.session_id}) - Standby'; "
                "$menu = New-Object System.Windows.Forms.ContextMenuStrip; "
                "$exitItem = $menu.Items.Add('Encerrar HydraOS Kernel'); "
                "$exitItem.Add_Click({ $ni.Visible = $false; $ni.Dispose(); [System.Windows.Forms.Application]::Exit() }); "
                "$ni.ContextMenuStrip = $menu; "
                "$ni.Visible = $true; "
                "$ni.ShowBalloonTip(3000, 'HydraOS 777', 'Kernel em standby na System Tray.', [System.Windows.Forms.ToolTipIcon]::Info); "
                "[System.Windows.Forms.Application]::Run(); "
                "$ni.Visible = $false; $ni.Dispose();"
            )
            self._tray_proc = subprocess.Popen(
                ["powershell", "-NoProfile", "-Command", ps_tray],
                stdout=subprocess.DEVNULL,
                stderr=subprocess.DEVNULL,
                creationflags=subprocess.CREATE_NO_WINDOW,
            )

            def restore_from_tray(self) -> None:
                if self._tray_proc is not None and self._tray_proc.poll() is None:
                    subprocess.run(
                        ["taskkill", "/F", "/T", "/PID", str(self._tray_proc.pid)],
                        stdout=subprocess.DEVNULL,
                        stderr=subprocess.DEVNULL,
                    )
                    self._tray_proc = None

            subprocess.run(
                [
                    "powershell",
                    "-NoProfile",
                    "-Command",
                    "Get-Process powershell -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -eq 0 } | Stop-Process -Force",
                ],
                stdout=subprocess.DEVNULL,
                stderr=subprocess.DEVNULL,
                creationflags=subprocess.CREATE_NO_WINDOW,
            )

        hwnd = ctypes.windll.kernel32.GetConsoleWindow()
        if hwnd:
            ctypes.windll.user32.ShowWindow(hwnd, 5)
            ctypes.windll.user32.ShowWindow(hwnd, 9)
            ctypes.windll.user32.BringWindowToTop(hwnd)
            ctypes.windll.user32.SetForegroundWindow(hwnd)

        hwnd = ctypes.windll.kernel32.GetConsoleWindow()
        if hwnd:
            ctypes.windll.user32.ShowWindow(hwnd, 9)
            ctypes.windll.user32.SetForegroundWindow(hwnd)

    def open_vscode(self) -> None:
        subprocess.Popen(["code", str(self.base_dir)], shell=True)

    def end(self) -> None:
        _close_voice_pipe()
        self.restore_from_tray()
        ended_at = datetime.now()
        elapsed = ended_at - self.started_at
        mins, secs = divmod(int(elapsed.total_seconds()), 60)
        hours, mins = divmod(mins, 60)

        tag_log = get_entry(self.db_path, "LOG")["code"]
        typewriter(
            f"[{tag_log}] HydraOS session '{self.session_id}' closed at {ended_at.strftime('%H:%M:%S')} (Duration: {hours}h {mins}m {secs}s).",
            self.log_file,
        )
