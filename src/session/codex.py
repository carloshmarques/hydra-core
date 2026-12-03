# -*- coding: utf-8 -*-
from pathlib import Path
import sqlite3

SEED_CODEX = [
    ("HYDR", "APPLICATION", "HydraOS", "HYDR-", r"^HYDR-[0-9]{3}$", "Aplicacao principal do ecossistema Hydra"),
    ("SYS",  "SYSTEM",      "System",  "SYS-",  r"^SYS-[0-9]{3}$",  "Nucleo e infraestrutura do sistema"),
    ("APP",  "CONSOLE",     "AppTag",  "APP-",  r"^APP-[0-9]{3}$",  "Prefixo de identidade da aplicacao"),
    ("DIR",  "CONSOLE",     "DirTag",  "DIR-",  r"^DIR-[0-9]{3}$",  "Prefixo de caminhos e diretorios"),
    ("HST",  "CONSOLE",     "HostTag", "HST-",  r"^HST-[0-9]{3}$",  "Prefixo de maquina hospedeira"),
    ("DB",   "CONSOLE",     "DbTag",   "DB-",   r"^DB-[0-9]{3}$",   "Prefixo de base de dados"),
    ("DRV",  "CONSOLE",     "DrvTag",  "DRV-",  r"^DRV-[0-9]{3}$",  "Prefixo de drivers e descoberta"),
    ("HLTH", "DOMAIN",      "Health",  "HLTH-", r"^HLTH-[0-9]{4}$", "Dominio de saude e bem-estar"),
    ("FIN",  "DOMAIN",      "Finance", "FIN-",  r"^FIN-[0-9]{4}$",  "Dominio financeiro e movimentos"),
    ("HOUS", "DOMAIN",      "Housing", "HOUS-", r"^HOUS-[0-9]{4}$", "Dominio de habitacao e casa"),
    ("NUTR", "DOMAIN",      "Nutri",   "NUTR-", r"^NUTR-[0-9]{4}$", "Dominio de alimentacao e despensa"),
    ("EDUC", "DOMAIN",      "Educ",    "EDUC-", r"^EDUC-[0-9]{4}$", "Dominio de educacao e estudo"),
    ("OK",   "CONSOLE",     "OkTag",   "OK-",   r"^OK-[0-9]{3}$",   "Prefixo de confirmacao de operacao"),
    ("LOG",  "CONSOLE",     "LogTag",  "LOG-",  r"^LOG-[0-9]{3}$",  "Prefixo de registo de sessao"),
    ("PROF", "SYSTEM",      "ProfileTpl", "PROF-", r"^PROF-[0-9]{3}$", "Profile templates directory"),
    ("USR",  "DOMAIN",      "UserProfile", "USR-",  r"^USR-[0-9]{3}$",  "User profile directory"),
    ("PROC", "DOMAIN",      "Process",     "PROC-", r"^PROC-[0-9]{3}$", "User process dossier directory"),
    ("TMP",  "SYSTEM",      "TempDir",     "TMP-",  r"^TMP-[0-9]{3}$",  "Temporary runtime directory"),
    ("BKP",  "DOMAIN",      "Backup",      "BKP-",  r"^BKP-[0-9]{4}$",  "User backups directory"),




]


def init_codex(db_path: Path) -> None:
    db_path.parent.mkdir(parents=True, exist_ok=True)
    with sqlite3.connect(db_path) as conn:
        conn.execute(
            """
            CREATE TABLE IF NOT EXISTS codex (
                codex_id      INTEGER PRIMARY KEY AUTOINCREMENT,
                code          TEXT NOT NULL UNIQUE,
                category      TEXT NOT NULL,
                name          TEXT NOT NULL,
                entry_prefix  TEXT NOT NULL,
                regex_pattern TEXT NOT NULL,
                description   TEXT
            )
            """
        )
        conn.executemany(
            """
            INSERT OR IGNORE INTO codex (code, category, name, entry_prefix, regex_pattern, description)
            VALUES (?, ?, ?, ?, ?, ?)
            """,
            SEED_CODEX,
        )


def get_entry(db_path: Path, code: str) -> dict:
    with sqlite3.connect(db_path) as conn:
        conn.row_factory = sqlite3.Row
        row = conn.execute("SELECT * FROM codex WHERE code = ?", (code,)).fetchone()
        if row is None:
            raise ValueError(f"Codigo '{code}' nao registado no Cartorio (codex).")
        return dict(row)
