# -*- coding: utf-8 -*-
import sqlite3
from pathlib import Path


class PathResolver:
    def __init__(self, base_dir: Path, db_path: Path):
        self.base_dir = base_dir.resolve()
        self.db_path = db_path

    def root(self) -> Path:
        return self.base_dir

    def resolve(self, code: str, relative: bool = False) -> str:
        conn = sqlite3.connect(self.db_path)
        row = conn.execute(
            "SELECT dir_path FROM [index] WHERE dir_code = ?",
            (code.upper(),),
        ).fetchone()
        conn.close()

        if not row:
            raise KeyError(f"Directory code '{code}' not found in kernel.sqlite [index].")

        resolved = Path(row[0])
        if relative:
            try:
                return str(resolved.relative_to(self.base_dir))
            except ValueError:
                return str(resolved)
        return str(resolved)
