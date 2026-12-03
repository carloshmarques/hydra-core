from datetime import datetime
from pathlib import Path
import sqlite3
from codex import get_entry


def init_application(db_path: Path, base_dir: Path, is_git_repo: bool) -> dict:
    db_path.parent.mkdir(parents=True, exist_ok=True)
    now = datetime.now().isoformat(timespec="seconds")

    hydr = get_entry(db_path, "HYDR")

    with sqlite3.connect(db_path) as conn:
        conn.execute("PRAGMA foreign_keys = ON;")
        conn.row_factory = sqlite3.Row

        conn.execute(
            """
            CREATE TABLE IF NOT EXISTS application (
                application_id INTEGER PRIMARY KEY AUTOINCREMENT,
                codex_id       INTEGER NOT NULL UNIQUE,
                app_name       TEXT NOT NULL,
                codename       TEXT NOT NULL,
                version        TEXT NOT NULL,
                release_stage  TEXT NOT NULL,
                first_use      INTEGER NOT NULL DEFAULT 1,
                is_git_repo    INTEGER NOT NULL DEFAULT 0,
                base_dir       TEXT NOT NULL,
                updated_at     TEXT NOT NULL,
                FOREIGN KEY (codex_id) REFERENCES codex(codex_id)
            )
            """
        )

        row = conn.execute("SELECT * FROM application WHERE codex_id = ?", (hydr["codex_id"],)).fetchone()
        if row is None:
            conn.execute(
                """
                INSERT INTO application (
                    codex_id, app_name, codename, version, release_stage,
                    first_use, is_git_repo, base_dir, updated_at
                )
                VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)
                """,
                (
                    hydr["codex_id"],
                    hydr["name"],      
                    hydr["code"],      
                    "0.0.1",
                    "ALPHA",
                    1,
                    int(is_git_repo),
                    str(base_dir),
                    now,
                ),
            )
        else:
            conn.execute(
                """
                UPDATE application
                SET first_use = 0, is_git_repo = ?, base_dir = ?, updated_at = ?
                WHERE codex_id = ?
                """,
                (int(is_git_repo), str(base_dir), now, hydr["codex_id"]),
            )

        row = conn.execute("SELECT * FROM application WHERE codex_id = ?", (hydr["codex_id"],)).fetchone()
        return dict(row)
