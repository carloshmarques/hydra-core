import sqlite3
import subprocess
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parent
MDDB_SQLITE = REPO_ROOT / ".markdowndb" / "markdown.db"
HYDRA_EXE = REPO_ROOT / "src" / "Hydra" / "bin" / "Debug" / "Hydra.exe"

def get_next_active_task():
    if not MDDB_SQLITE.exists():
        return None
    conn = sqlite3.connect(MDDB_SQLITE)
    conn.row_factory = sqlite3.Row
    cur = conn.cursor()
    try:
        row = cur.execute(
            "SELECT url, metadata FROM files WHERE metadata LIKE '%\"active\"%' LIMIT 1;"
        ).fetchone()
        return dict(row) if row else None
    except sqlite3.OperationalError:
        return None
    finally:
        conn.close()

def boot_launcher():
    print("=== HYDRA LAUNCHER // MARKDOWN-DB ORCHESTRATOR ===")
    task = get_next_active_task()

    if task:
        print(f"[FOCO ATIVO DETETADO]: {task['url']}")
        print("1. Abrir HydraOS Shell (Hydra.exe)")
        print("2. Abrir VS Code no módulo ativo")
        print("3. Abrir Captain's Log CLI")
    else:
        print("[DEFAULT]: Nenhuma tarefa 'active' no MarkdownDB — a lançar HydraOS Shell...")
        if HYDRA_EXE.exists():
            subprocess.Popen([str(HYDRA_EXE)])

if __name__ == "__main__":
    boot_launcher()
