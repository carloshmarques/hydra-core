# -*- coding: utf-8 -*-
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path
from codex import init_codex
from crash_reporter import record_crash
from database import init_application
from system_discovery import run_discovery
from index_manager import init_index, verify_directory_tree, sync_office_docs
from path_resolver import PathResolver
from session import Session

BASE_DIR = Path(__file__).resolve().parent.parent.parent
DB_PATH = BASE_DIR / "_app" / "_data" / "vault" / "kernel.sqlite"
TEMPLATE_DB = BASE_DIR / "_app" / "_data" / "templates" / "vault" / "kernel.sqlite"




def main() -> None:
    if not DB_PATH.exists() and TEMPLATE_DB.exists():
        DB_PATH.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(TEMPLATE_DB, DB_PATH)

    init_codex(DB_PATH)
    sess = Session(BASE_DIR, DB_PATH)
    sess.start()

    try:
        is_git = (BASE_DIR / ".git").exists()
        app = init_application(DB_PATH, BASE_DIR, is_git)
        sess.report("APP", f"Loading {app['app_name']} ({app['codename']}) v{app['version']}...", "Application identity verified.")

        info = run_discovery(BASE_DIR, DB_PATH, app)
        sess.report("HST", f"Probing host '{info['hostname']}' ({info['culture']})...", "Host configuration and defaults.cfg ready.")

        user_docs = Path(info["active_docs_dir"].replace("\\\\", "\\"))
        total_idx = init_index(BASE_DIR, DB_PATH, user_docs)
        sess.report("DIR", "Indexing APP and USER directory trees...", f"{total_idx} entries registered in kernel.sqlite.")

        verify_directory_tree(DB_PATH, sess)

        resolver = PathResolver(BASE_DIR, DB_PATH)
        drv_rel = resolver.resolve("DRV-001", relative=True)
        educ_abs = resolver.resolve("EDUC-0001")
        sess.report("DIR", f"Resolving paths via PathResolver ('./' = {resolver.root().name})...", f"DRV-001 -> {drv_rel} | EDUC-0001 -> {educ_abs}")

        sync_office_docs(DB_PATH, sess, user_docs)

        hydra_exe = BASE_DIR / "src" / "Hydra" / "bin" / "Debug" / "Hydra.exe"
        if not hydra_exe.exists():
            sess.report("SYS", "Hydra.exe not found. Building Hydra.sln...", "Compiling C# shell...")
            subprocess.run(["dotnet", "build", str(BASE_DIR / "Hydra.sln"), "-c", "Debug"], cwd=BASE_DIR)

        sess.report("SYS", "Kernel ready. Moving session to System Tray & launching HydraOS Shell...", "First In complete.")
        sess.send_to_tray()

        if hydra_exe.exists():
            ui_proc = subprocess.Popen([str(hydra_exe)], cwd=hydra_exe.parent)
            ui_proc.wait()
        else:
            time.sleep(5)
    except Exception as exc:
        summary = record_crash(DB_PATH, exc, sess)
        sess.report("SYS", f"[CRASH] Unhandled kernel exception: {type(exc).__name__}", summary)

    
    finally:
        sess.end()


if __name__ == "__main__":
    main()
