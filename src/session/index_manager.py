# -*- coding: utf-8 -*-
import os
import sqlite3
from datetime import datetime
from pathlib import Path


def _build_default_dir_tree(base_dir: Path, user_docs_dir: Path) -> list[tuple[str, str, str, str, str]]:
    app_data = base_dir / "_app" / "_data"
    data_dir = base_dir / "data"
    local_vault = Path(os.environ.get("LOCALAPPDATA", Path.home() / "AppData" / "Local")) / "Hydra"
    backup_dir = Path(r"D:\HydraBackups") if Path(r"D:\HydraBackups").exists() else (base_dir / "backups")

    return [
        ("DIR-001", "APP", "App Templates", str(app_data / "templates" / "application"), "Templates de configuracao da aplicacao"),
        ("PROF-001", "APP", "User Profiles", str(app_data / "templates" / "user" / "profiles"), "Perfis e preferencias base de utilizador"),
        ("DB-001", "APP", "Kernel Vault", str(app_data / "vault"), "Cofre da base de dados SQLite do kernel"),
        ("DRV-001", "APP", "Drivers Output", str(data_dir / "drivers"), "Configuracoes de drivers ativas (defaults.cfg)"),
        ("SYS-001", "APP", "Session Logs", str(data_dir / "logs"), "Registos cronologicos de sessao"),
        ("TMP-001", "APP", "Temp Scratch", str(data_dir / "temp"), "Diretorio temporario efemero"),
        ("VAULT-001", "USER", "Crypto Auth Vault", str(local_vault), "Cofre criptografico AES-256 (auth.vault)"),
        ("FIN-0001", "USER", "Financas", str(user_docs_dir / "FIN"), "Bases de dados e folhas financeiras"),
        ("HLTH-0001", "USER", "Saude", str(user_docs_dir / "HLTH"), "Registos clinicos, odontologia e consultas"),
        ("HOUS-0001", "USER", "Habitacao", str(user_docs_dir / "HOUS"), "Inventario domestico e manutencao"),
        ("NUTR-0001", "USER", "Nutricao", str(user_docs_dir / "NUTR"), "Diario alimentar, peso e despensa"),
        ("EDUC-0001", "USER", "Educacao", str(user_docs_dir / "EDUC"), "Formacao, lifecycles e datilografia"),
        ("USR-001", "USER", "User Core Docs", str(user_docs_dir / "USR"), "Perfil pessoal, contactos e agendamentos"),
        ("PROC-001", "USER", "Processos", str(user_docs_dir / "PROC"), "Processos documentais e administrativos"),
        ("BKP-0001", "USER", "Shadow Backups", str(backup_dir), "Copias de seguranca soberanas"),
    ]


def _build_memorized_office_docs(user_docs_dir: Path) -> list[tuple[str, str, str, str]]:
    local_vault = Path(os.environ.get("LOCALAPPDATA", Path.home() / "AppData" / "Local")) / "Hydra"
    return [
        ("FIN", "FIN-0001", "Northwind Reference", str(user_docs_dir / "FIN" / "FIN-0001_NORTHWIND_REF.accdb")),
        ("FIN", "FIN-0002", "Personal Ledger", str(user_docs_dir / "FIN" / "FIN-0002_PERSONAL_LEDGER.accdb")),
        ("FIN", "FIN-0003", "Time & Billing", str(user_docs_dir / "FIN" / "FIN-0003_TIME_BILLING.accdb")),
        ("FIN", "FIN-0004", "Business Expenses", str(user_docs_dir / "FIN" / "FIN-0004_BUSINESS_EXPENSES.accdb")),
        ("FIN", "FIN-0005", "Monthly Budget", str(user_docs_dir / "FIN" / "FIN-0005_MONTHLY_BUDGET.xlsx")),
        ("USR", "USR-0001", "Profile Dossier", str(user_docs_dir / "USR" / "USR-0001_PROFILE_DOSSIER.accdb")),
        ("USR", "USR-0002", "Appointments", str(user_docs_dir / "USR" / "USR-0002_APPOINTMENTS.accdb")),
        ("USR", "USR-0003", "Contacts", str(user_docs_dir / "USR" / "USR-0003_CONTACTS.accdb")),
        ("USR", "USR-0004", "Task Manager", str(user_docs_dir / "USR" / "USR-0004_TASK_MANAGER.accdb")),
        ("HYDR", "HYDR-0001", "System Plan", str(user_docs_dir / "PROC" / "HYDR-0001_SYSTEM_PLAN.accdb")),
        ("HYDR", "HYDR-0002", "Bug Tracker", str(user_docs_dir / "PROC" / "HYDR-0002_BUG_TRACKER.accdb")),
        ("HOUS", "HOUS-0001", "Home Inventory", str(user_docs_dir / "HOUS" / "HOUS-0001_HOME_INVENTORY.accdb")),
        ("NUTR", "NUTR-0001", "Daily Nutrition Log", str(user_docs_dir / "NUTR" / "NUTR-0001_DAILY_LOG.accdb")),
        ("EDUC", "EDUC-0001", "Courses & Training", str(user_docs_dir / "EDUC" / "EDUC-0001_COURSES_TRAINING.accdb")),
        ("HLTH", "HLTH-0001", "Medical Visits", str(user_docs_dir / "HLTH" / "HLTH-0001_MEDICAL_VISITS.accdb")),
        ("SEC", "VAULT-0001", "Master Auth Vault", str(local_vault / "auth.vault")),
    ]


def init_index(base_dir: Path, db_path: Path, user_docs_dir: Path) -> int:
    conn = sqlite3.connect(db_path)
    cur = conn.cursor()

    cur.execute("PRAGMA table_info([index]);")
    cols = [row[1] for row in cur.fetchall()]
    if cols and "dir_code" not in cols:
        cur.execute("DROP TABLE [index];")

    cur.execute(
        """
        CREATE TABLE IF NOT EXISTS [index] (
            index_id   INTEGER PRIMARY KEY AUTOINCREMENT,
            dir_code   TEXT NOT NULL UNIQUE,
            scope      TEXT NOT NULL,
            domain     TEXT NOT NULL,
            dir_path   TEXT NOT NULL,
            purpose    TEXT NOT NULL,
            created_at TEXT NOT NULL
        );
        """
    )

    now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    tree = _build_default_dir_tree(base_dir, user_docs_dir)

    for dir_code, scope, domain, dir_path, purpose in tree:
        cur.execute(
            """
            INSERT INTO [index] (dir_code, scope, domain, dir_path, purpose, created_at)
            VALUES (?, ?, ?, ?, ?, ?)
            ON CONFLICT(dir_code) DO UPDATE SET
                scope    = excluded.scope,
                domain   = excluded.domain,
                dir_path = excluded.dir_path,
                purpose  = excluded.purpose;
            """,
            (dir_code, scope, domain, dir_path, purpose, now),
        )

    conn.commit()
    conn.close()
    return len(tree)




def verify_directory_tree(db_path: Path, session) -> None:
    conn = sqlite3.connect(db_path)
    cur = conn.cursor()
    cur.execute("SELECT dir_code, scope, dir_path FROM [index] ORDER BY index_id;")
    rows = cur.fetchall()
    conn.close()

    for dir_code, scope, dir_path_str in rows:
        p = Path(dir_path_str)
        if not p.exists():
            p.mkdir(parents=True, exist_ok=True)
            session.report("DIR", f"[{scope}] Checking '{dir_code}' -> {p}...", "directory missing - created.")
        else:
            items = list(p.iterdir())
            if len(items) > 0:
                session.report(
                    "DIR",
                    f"[{scope}] Checking '{dir_code}' -> {p}...",
                    f"directory not empty ({len(items)} items) - aborting init, preserving state.",
                )
            else:
                session.report(
                    "DIR",
                    f"[{scope}] Checking '{dir_code}' -> {p}...",
                    "directory exists and is empty - skipping.",
                )

def sync_office_docs(db_path: Path, session, user_docs_dir=None) -> int:
    if user_docs_dir is None:
        roaming = Path(os.environ.get("APPDATA", Path.home() / "AppData" / "Roaming"))
        user_docs_dir = roaming / "HydraOS" / "Docs"

    conn = sqlite3.connect(db_path)
    cur = conn.cursor()

    cur.execute("PRAGMA table_info(office_docs);")
    cols = [row[1] for row in cur.fetchall()]
    if cols and "domain_code" not in cols:
        cur.execute("DROP TABLE office_docs;")

    cur.execute(
        """
        CREATE TABLE IF NOT EXISTS office_docs (
            doc_id         INTEGER PRIMARY KEY AUTOINCREMENT,
            domain_code    TEXT NOT NULL,
            doc_code       TEXT NOT NULL UNIQUE,
            title          TEXT NOT NULL,
            target_path    TEXT NOT NULL,
            exists_on_disk INTEGER NOT NULL,
            verified_at    TEXT NOT NULL
        );
        """
    )

    now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    memorized = _build_memorized_office_docs(user_docs_dir)
    found_count = 0

    for domain_code, doc_code, title, target_path in memorized:
        exists = 1 if Path(target_path).exists() else 0
        if exists:
            found_count += 1

        cur.execute(
            """
            INSERT INTO office_docs (domain_code, doc_code, title, target_path, exists_on_disk, verified_at)
            VALUES (?, ?, ?, ?, ?, ?)
            ON CONFLICT(doc_code) DO UPDATE SET
                domain_code    = excluded.domain_code,
                title          = excluded.title,
                target_path    = excluded.target_path,
                exists_on_disk = excluded.exists_on_disk,
                verified_at    = excluded.verified_at;
            """,
            (domain_code, doc_code, title, target_path, exists, now),
        )
    valid_codes = [item[1] for item in memorized]
    placeholders = ",".join("?" for _ in valid_codes)
    cur.execute(f"DELETE FROM office_docs WHERE doc_code NOT IN ({placeholders});", valid_codes)


    conn.commit()
    conn.close()

    session.report(
        "DB",
        "Registering memorized Office schemas & KeePass vault in kernel.sqlite...",
        f"{found_count}/{len(memorized)} sovereign paths verified on disk.",
    )
    return found_count

