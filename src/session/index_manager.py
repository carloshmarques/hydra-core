# -*- coding: utf-8 -*-
from datetime import datetime
from pathlib import Path
import re
import sqlite3
from codex import get_entry

MEMORIZED_OFFICE_DOCS = [
    ("FIN",  "FIN-0001",  "Northwind Reference",  r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\FIN\FIN-0001_NORTHWIND_REF.accdb"),
    ("FIN",  "FIN-0002",  "Personal Ledger",      r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\FIN\FIN-0002_PERSONAL_LEDGER.accdb"),
    ("FIN",  "FIN-0003",  "Time & Billing",       r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\FIN\FIN-0003_TIME_BILLING.accdb"),
    ("FIN",  "FIN-0004",  "Business Expenses",    r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\FIN\FIN-0004_BUSINESS_EXPENSES.accdb"),
    ("FIN",  "FIN-0005",  "Monthly Budget",       r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\FIN\FIN-0005_MONTHLY_BUDGET.xlsx"),
    ("USR",  "USR-001",   "Profile Dossier",      r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\USR\USR-0001_PROFILE_DOSSIER.accdb"),
    ("USR",  "USR-002",   "Appointments",         r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\USR\USR-0002_APPOINTMENTS.accdb"),
    ("USR",  "USR-003",   "Contacts",             r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\USR\USR-0003_CONTACTS.accdb"),
    ("USR",  "USR-004",   "Task Manager",         r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\USR\USR-0004_TASK_MANAGER.accdb"),
    ("USR",  "USR-005",   "KeePass Master Vault", r"C:\Users\carlo\OneDrive\Documents\DB_Vault.kdbx"),
    ("HYDR", "HYDR-001",  "System Plan",          r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\PROC\HYDR-0001_SYSTEM_PLAN.accdb"),
    ("HYDR", "HYDR-002",  "Bug Tracker",          r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\PROC\HYDR-0002_BUG_TRACKER.accdb"),
    ("HOUS", "HOUS-0001", "Home Inventory",       r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\HOUS\HOUS-0001_HOME_INVENTORY.accdb"),
    ("NUTR", "NUTR-0001", "Daily Log",            r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\NUTR\NUTR-0001_DAILY_LOG.accdb"),
    ("EDUC", "EDUC-0001", "Courses & Training",   r"C:\Users\carlo\AppData\Roaming\HydraOS\Docs\EDUC\EDUC-0001_COURSES_TRAINING.accdb"),
]


def register_entry(db_path: Path, code: str, ref_code: str, scope: str, title: str, target_path: Path) -> None:
    entry = get_entry(db_path, code)

    if not re.match(entry["regex_pattern"], ref_code):
        raise ValueError(f"'{ref_code}' invalido para {code} (esperado: {entry['regex_pattern']})")

    now = datetime.now().isoformat(timespec="seconds")
    with sqlite3.connect(db_path) as conn:
        conn.execute("PRAGMA foreign_keys = ON;")
        conn.execute(
            """
            INSERT INTO [index] (codex_id, ref_code, scope, title, target_path, created_at)
            VALUES (?, ?, ?, ?, ?, ?)
            ON CONFLICT(ref_code) DO UPDATE SET
                title = excluded.title,
                target_path = excluded.target_path
            """,
            (entry["codex_id"], ref_code, scope, title, str(target_path), now),
        )


def init_index(base_dir: Path, db_path: Path, user_docs_dir: Path) -> int:
    with sqlite3.connect(db_path) as conn:
        conn.execute("PRAGMA foreign_keys = ON;")
        conn.execute(
            """
            CREATE TABLE IF NOT EXISTS [index] (
                index_id    INTEGER PRIMARY KEY AUTOINCREMENT,
                codex_id    INTEGER NOT NULL,
                ref_code    TEXT NOT NULL UNIQUE,
                scope       TEXT NOT NULL,
                title       TEXT NOT NULL,
                target_path TEXT NOT NULL,
                created_at  TEXT NOT NULL,
                FOREIGN KEY (codex_id) REFERENCES codex(codex_id)
            )
            """
        )

    app_dirs = [
        ("DIR",  "DIR-001",  "APP", "App Templates",     base_dir / "_app" / "_data" / "templates" / "application"),
        ("PROF", "PROF-001", "APP", "Profile Templates", base_dir / "_app" / "_data" / "templates" / "user" / "profiles"),
        ("DB",   "DB-001",   "APP", "Kernel Vault",      base_dir / "_app" / "_data" / "vault"),
        ("DRV",  "DRV-001",  "APP", "System Drivers",    base_dir / "data" / "drivers"),
        ("SYS",  "SYS-001",  "APP", "Session Logs",      base_dir / "data" / "logs"),
        ("TMP",  "TMP-001",  "APP", "HydraState Crash Recovery", base_dir / "data" / "temp"),
    ]
    for code, ref, scope, title, path in app_dirs:
        register_entry(db_path, code, ref, scope, title, path)

    user_domains = [
        ("USR",  "USR-001",   "USER", "User Profile",     user_docs_dir / "USR"),
        ("PROC", "PROC-001",  "USER", "User Processes",   user_docs_dir / "PROC"),
        ("HLTH", "HLTH-0001", "USER", "Health Domain",    user_docs_dir / "HLTH"),
        ("FIN",  "FIN-0001",  "USER", "Finance Domain",   user_docs_dir / "FIN"),
        ("HOUS", "HOUS-0001", "USER", "Housing Domain",   user_docs_dir / "HOUS"),
        ("NUTR", "NUTR-0001", "USER", "Nutrition Domain", user_docs_dir / "NUTR"),
        ("EDUC", "EDUC-0001", "USER", "Education Domain", user_docs_dir / "EDUC"),
        ("BKP",  "BKP-0001",  "APP",  "HydraOS Shadow Backups", Path("D:/HydraBackups") if Path("D:/").exists() else base_dir / "backups"),
    ]
    for code, ref, scope, title, path in user_domains:
        register_entry(db_path, code, ref, scope, title, path)

    with sqlite3.connect(db_path) as conn:
        count, = conn.execute("SELECT COUNT(*) FROM [index]").fetchone()
        return count


def verify_directory_tree(db_path: Path, session) -> None:
    with sqlite3.connect(db_path) as conn:
        conn.row_factory = sqlite3.Row
        rows = conn.execute(
            "SELECT ref_code, scope, title, target_path FROM [index] ORDER BY index_id"
        ).fetchall()

    for row in rows:
        target = Path(row["target_path"])
        ref = row["ref_code"]
        scope = row["scope"]

        if not target.exists():
            target.mkdir(parents=True, exist_ok=True)
            session.report("DIR", f"[{scope}] Checking '{ref}' -> {target}...", "directory missing - created.")
        else:
            items = list(target.iterdir())
            if len(items) == 0:
                session.report("DIR", f"[{scope}] Checking '{ref}' -> {target}...", "directory exists and is empty - skipping.")
            else:
                session.report(
                    "DIR",
                    f"[{scope}] Checking '{ref}' -> {target}...",
                    f"directory not empty ({len(items)} items) - aborting init, preserving state.",
                )


def sync_office_docs(db_path: Path, session) -> int:
    now = datetime.now().isoformat(timespec="seconds")

    with sqlite3.connect(db_path) as conn:
        conn.execute("PRAGMA foreign_keys = ON;")
        conn.execute(
            """
            CREATE TABLE IF NOT EXISTS office_docs (
                doc_id         INTEGER PRIMARY KEY AUTOINCREMENT,
                codex_id       INTEGER NOT NULL,
                doc_code       TEXT NOT NULL UNIQUE,
                title          TEXT NOT NULL,
                target_path    TEXT NOT NULL,
                exists_on_disk INTEGER NOT NULL,
                updated_at     TEXT NOT NULL,
                FOREIGN KEY (codex_id) REFERENCES codex(codex_id)
            )
            """
        )

        verified = 0
        for code, doc_code, title, raw_path in MEMORIZED_OFFICE_DOCS:
            entry = get_entry(db_path, code)
            if not re.match(entry["regex_pattern"], doc_code):
                raise ValueError(f"'{doc_code}' invalido para {code} (esperado: {entry['regex_pattern']})")

            exists_flag = 1 if Path(raw_path).exists() else 0
            if exists_flag:
                verified += 1

            conn.execute(
                """
                INSERT INTO office_docs (codex_id, doc_code, title, target_path, exists_on_disk, updated_at)
                VALUES (?, ?, ?, ?, ?, ?)
                ON CONFLICT(doc_code) DO UPDATE SET
                    title = excluded.title,
                    target_path = excluded.target_path,
                    exists_on_disk = excluded.exists_on_disk,
                    updated_at = excluded.updated_at
                """,
                (entry["codex_id"], doc_code, title, raw_path, exists_flag, now),
            )

    session.report(
        "DB",
        "Registering memorized Office schemas & KeePass vault in kernel.sqlite...",
        f"{verified}/{len(MEMORIZED_OFFICE_DOCS)} sovereign paths verified on disk.",
    )
    return verified
