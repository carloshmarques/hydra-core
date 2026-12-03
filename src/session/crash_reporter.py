# -*- coding: utf-8 -*-
import shutil
import sqlite3
import subprocess
import traceback
from datetime import datetime
from pathlib import Path


def record_crash(db_path: Path, exc: BaseException, session=None) -> str:
    now_str = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    exc_type = type(exc).__name__
    exc_msg = str(exc)
    tb_text = "".join(traceback.format_exception(type(exc), exc, exc.__traceback__))

    conn = sqlite3.connect(db_path)
    cur = conn.cursor()
    cur.execute(
        """
        CREATE TABLE IF NOT EXISTS crash_reports (
            crash_id    INTEGER PRIMARY KEY AUTOINCREMENT,
            session_id  TEXT,
            exc_type    TEXT NOT NULL,
            exc_message TEXT NOT NULL,
            stack_trace TEXT NOT NULL,
            gh_issue    TEXT,
            created_at  TEXT NOT NULL
        );
        """
    )
    sess_id = session.session_id if session else "UNBOUND"
    cur.execute(
        """
        INSERT INTO crash_reports (session_id, exc_type, exc_message, stack_trace, gh_issue, created_at)
        VALUES (?, ?, ?, ?, ?, ?);
        """,
        (sess_id, exc_type, exc_msg, tb_text, "PENDING", now_str),
    )
    crash_id = cur.lastrowid
    conn.commit()

    gh_status = "offline/gh-missing"
    if shutil.which("gh"):
        repo_dir = session.base_dir if session else db_path.parent.parent.parent
        issue_title = f"[AUTO-CRASH #{crash_id}] {exc_type}: {exc_msg}"[:180]
        issue_body = (
            f"### HydraOS Kernel Crash Report #{crash_id}\n"
            f"- **Session ID:** `{sess_id}`\n"
            f"- **Timestamp:** `{now_str}`\n"
            f"- **Exception:** `{exc_type}`\n\n"
            f"#### Traceback\n```python\n{tb_text[:3000]}\n```"
        )
        res = subprocess.run(
            ["gh", "issue", "create", "--title", issue_title, "--body", issue_body, "--label", "bug"],
            cwd=repo_dir,
            capture_output=True,
            text=True,
        )
        if res.returncode == 0 and res.stdout.strip():
            gh_status = res.stdout.strip()
        else:
            gh_status = "gh-skipped"

    cur.execute("UPDATE crash_reports SET gh_issue = ? WHERE crash_id = ?;", (gh_status, crash_id))
    conn.commit()
    conn.close()

    return f"Crash #{crash_id} ({exc_type}) logged in kernel.sqlite | GitHub Issue: {gh_status}"
