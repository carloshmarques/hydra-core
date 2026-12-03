# -*- coding: utf-8 -*-
from pathlib import Path
import sqlite3


class PathResolver:
    def __init__(self, base_dir: Path, db_path: Path):
        self.base_dir = base_dir.resolve()
        self.db_path = db_path.resolve()

    def root(self) -> Path:
        """Devolve a raiz oficial da aplicacao (./)."""
        return self.base_dir

    def resolve(self, ref_code: str, relative: bool = False) -> Path:
        """Resolve o caminho fisico de qualquer codigo registado no [index]."""
        with sqlite3.connect(self.db_path) as conn:
            row = conn.execute(
                "SELECT target_path FROM [index] WHERE ref_code = ?",
                (ref_code.upper(),),
            ).fetchone()

        if row is None:
            raise KeyError(f"Codigo '{ref_code}' nao encontrado no [index].")

        full_path = Path(row[0])
        if relative:
            try:
                return Path(".") / full_path.relative_to(self.base_dir)
            except ValueError:
                return full_path
        return full_path

