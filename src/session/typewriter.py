# -*- coding: utf-8 -*-
import atexit
from datetime import datetime
import os
from pathlib import Path
import re
import subprocess
import sys
import threading
import time
import winsound

_VOICE_PROC = None


def _get_voice_pipe():
    global _VOICE_PROC
    if _VOICE_PROC is None or _VOICE_PROC.poll() is not None:
        startupinfo = subprocess.STARTUPINFO()
        startupinfo.dwFlags |= subprocess.STARTF_USESHOWWINDOW
        startupinfo.wShowWindow = 0

        ps_loop = (
            "Add-Type -AssemblyName System.Speech; "
            "$s = New-Object System.Speech.Synthesis.SpeechSynthesizer; "
            "$s.Rate = 2; "
            "while (($line = [Console]::In.ReadLine()) -ne $null) { "
            "if ($line -ne '') { $s.Speak($line); [Console]::Out.WriteLine('DONE'); [Console]::Out.Flush() } "
            "}"
        )
        _VOICE_PROC = subprocess.Popen(
            ["powershell", "-NoProfile", "-Command", ps_loop],
            stdin=subprocess.PIPE,
            stdout=subprocess.PIPE,
            stderr=subprocess.DEVNULL,
            text=True,
            encoding="utf-8",
            startupinfo=startupinfo,
            creationflags=subprocess.CREATE_NO_WINDOW,
        )
        atexit.register(_close_voice_pipe)
    return _VOICE_PROC


def _close_voice_pipe():
    global _VOICE_PROC
    if _VOICE_PROC is not None and _VOICE_PROC.poll() is None:
        _VOICE_PROC.terminate()
        _VOICE_PROC = None


def _clean_for_speech(text: str) -> str:
    msg = re.sub(r"^\[[A-Z]+\]\s*", "", text)
    msg = re.sub(r"^Report:\s*", "", msg)
    msg = re.sub(r"[A-Za-z]:\\[^\s'\"]+", "local directory", msg)
    msg = msg.replace("->", "to").replace("...", ".").replace("'", "")
    return msg.strip()


def _speak_line_thread(spoken_text: str) -> threading.Thread | None:
    if not spoken_text:
        return None

    def runner():
        proc = _get_voice_pipe()
        if proc and proc.stdin and proc.stdout:
            try:
                proc.stdin.write(spoken_text + "\n")
                proc.stdin.flush()
                proc.stdout.readline()
            except Exception:
                pass

    t = threading.Thread(target=runner, daemon=True)
    t.start()
    return t


def typewriter(
    text: str,
    log_file: Path,
    delay: float = 0.015,
    voice: bool = True,
    key_sound: bool = True,
) -> None:
    timestamp = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    full_line = f"[{timestamp}] {text}"

    log_file.parent.mkdir(parents=True, exist_ok=True)
    with log_file.open("a", encoding="utf-8") as f:
        f.write(full_line + "\n")

    if os.environ.get("HYDRA_FAST") == "1":
        print(text, flush=True)
        return

    speech_thread = _speak_line_thread(_clean_for_speech(text)) if voice else None

    for i, char in enumerate(text):
        sys.stdout.write(char)
        sys.stdout.flush()
        if key_sound and char not in (" ", "\n") and i % 2 == 0:
            winsound.Beep(950, 8)
        if delay > 0:
            time.sleep(delay)
    print()

    if speech_thread is not None:
        speech_thread.join()
