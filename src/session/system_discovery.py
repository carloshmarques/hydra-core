# -*- coding: utf-8 -*-
from datetime import datetime
import getpass
import json
import locale
import os
from pathlib import Path
import platform
import shutil
import socket
import sqlite3
import string
import subprocess
from codex import get_entry


def _git_info(base_dir: Path) -> tuple[bool, str, str]:
    if not (base_dir / ".git").exists() or not shutil.which("git"):
        return False, "", ""
    try:
        branch = subprocess.check_output(
            ["git", "branch", "--show-current"], cwd=base_dir, text=True, timeout=3
        ).strip()
        remote = subprocess.check_output(
            ["git", "remote", "get-url", "origin"], cwd=base_dir, text=True, timeout=3
        ).strip()
        return True, branch, remote
    except Exception:
        return True, "", ""


def _storage_drives() -> list[dict]:
    drives = []
    for letter in string.ascii_uppercase:
        drive_path = Path(f"{letter}:/")
        if drive_path.exists():
            usage = shutil.disk_usage(drive_path)
            drives.append({
                "drive": f"{letter}:\\",
                "total_gb": round(usage.total / (1024**3), 2),
                "free_gb": round(usage.free / (1024**3), 2),
            })
    return drives


def run_discovery(base_dir: Path, db_path: Path, app: dict) -> dict:
    tpl_dir = base_dir / "_app" / "_data" / "templates" / "application"
    out_dir = base_dir / "data" / "drivers"
    out_dir.mkdir(parents=True, exist_ok=True)
    now = datetime.now().isoformat(timespec="seconds")

    hst_codex = get_entry(db_path, "HST")
    is_git, git_branch, git_remote = _git_info(base_dir)
    first_use = bool(app["first_use"])

    appdata_dir = Path(os.environ.get("APPDATA", base_dir / "data")) / "HydraOS" / "Docs"
    local_fallback_dir = Path("C:/HydraOS/Docs")
    active_docs_dir = appdata_dir if appdata_dir.parent.exists() else local_fallback_dir
    raw_locale = locale.getlocale()[0] or "pt_PT"
    culture = "pt-PT" if "portugal" in raw_locale.lower() or "pt" in raw_locale.lower() else raw_locale

    values = {
        "app_name": app["app_name"],
        "codename": app["codename"],
        "version": app["version"],
        "release_stage": app["release_stage"],
        "theme": "PURE_OBSIDIAN",
        "power_profile": "AC_PERFORMANCE",
        "effects_enabled": "true",
        "effects_enabled_json": json.dumps(True),
        "usage_mode": "personal",
        "first_use": str(first_use).lower(),
        "first_use_json": json.dumps(first_use),
        "is_git_repo": str(is_git).lower(),
        "is_git_repo_json": json.dumps(is_git),
        "git_branch": git_branch,
        "git_remote": git_remote,
        "hostname": socket.gethostname(),
        "username": getpass.getuser(),
        "os_info": f"{platform.system()} {platform.release()} ({platform.version()})",
        "architecture": platform.machine(),
        "culture": culture,
        "currency": "EUR",
        "currency_symbol": "\u20ac",
        "phone_prefix": "+351",
        "phone_format": "### ### ###",
        "encoding": "UTF-8",
        "appdata_dir": str(appdata_dir).replace("\\", "\\\\"),
        "local_fallback_dir": str(local_fallback_dir).replace("\\", "\\\\"),
        "active_docs_dir": str(active_docs_dir).replace("\\", "\\\\"),
        "templates_dir": str(tpl_dir).replace("\\", "\\\\"),
        "database": str(db_path).replace("\\", "\\\\"),
        "db_path": str(db_path),
        "storage_json": json.dumps(_storage_drives()),
        "discovered_at": now,
        "updated_at": now,
        "data_dir": str(base_dir / "data").replace("\\", "\\\\"),
        "drivers_dir": str(out_dir).replace("\\", "\\\\"),
        "scripts_dir": str(base_dir / "scripts").replace("\\", "\\\\"),
        "tools_dir": str(base_dir / "_app" / "tools").replace("\\", "\\\\"),
        "temp_dir": str(base_dir / "data" / "temp").replace("\\", "\\\\"),
        "backup_dir": str(active_docs_dir / "BKP").replace("\\", "\\\\"),

    }

    # 1. Renderizar application.json, host.json e defaults.cfg a partir de templates/application/
    for tpl_name, out_name in [
        ("application.json.tpl", "application.json"),
        ("host.json.tpl", "host.json"),
        ("defaults.cfg.tpl", "defaults.cfg"),
    ]:
        tpl_file = tpl_dir / tpl_name
        if tpl_file.exists():
            text = tpl_file.read_text(encoding="utf-8")
            for k, v in values.items():
                text = text.replace(f"{{{k}}}", str(v))
            (out_dir / out_name).write_text(text, encoding="utf-8")

    # 2. Registar tabela host na kernel.sqlite ligada ao Cartorio (codex_id)
    with sqlite3.connect(db_path) as conn:
        conn.execute("PRAGMA foreign_keys = ON;")
        conn.execute(
            """
            CREATE TABLE IF NOT EXISTS host (
                host_id       INTEGER PRIMARY KEY AUTOINCREMENT,
                codex_id      INTEGER NOT NULL,
                hostname      TEXT NOT NULL,
                username      TEXT NOT NULL,
                os_info       TEXT NOT NULL,
                architecture  TEXT NOT NULL,
                culture       TEXT NOT NULL,
                git_branch    TEXT NOT NULL,
                discovered_at TEXT NOT NULL,
                FOREIGN KEY (codex_id) REFERENCES codex(codex_id)
            )
            """
        )
        conn.execute("DELETE FROM host")
        conn.execute(
            """
            INSERT INTO host (codex_id, hostname, username, os_info, architecture, culture, git_branch, discovered_at)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?)
            """,
            (
                hst_codex["codex_id"],
                values["hostname"],
                values["username"],
                values["os_info"],
                values["architecture"],
                values["culture"],
                git_branch,
                now,
            ),
        )

    return values
