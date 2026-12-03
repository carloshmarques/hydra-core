# HYDR-001 — HydraOS Architecture & Phase Plan

**Owner:** Carlos | **Edition:** 2026 (`v0.0.1 ALPHA`) | **Pace:** Step-by-step (no rush)

## Phase 1: Core Kernel, Codex & Session Engine (Done)

| Step | Module / Topic | Focus & Architecture | Verification |
| :--- | :--- | :--- | :--- |
| **1** | **Repository & Solution** | Clean `hydra-core` tree, `Hydra.sln` & Python `session` project | Builds & runs cleanly (`Ctrl + F5`) |
| **2** | **Cartório (`codex`) & App** | `kernel.sqlite`, `codex` table (19 codes + regex) & `application` linked via `codex_id` | `HYDR` & `application` verified in SQLite |
| **3** | **System Discovery & Drivers** | Probe host (`pt-PT`, drives, Git) & render `application.json`, `host.json`, `defaults.cfg` | Zero unresolved `{placeholders}` in `data/drivers/` |
| **4** | **Directory Tree & PathResolver** | `index` table (14 paths: `APP`, `USER`, `TMP-001`, `BKP-0001` in `D:\HydraBackups`) + `./` resolver | Linux-style guard verified on all 14 paths |
| **5** | **Session Narrative & Logs** | `typewriter.py` (TTS-ready) + `session.py` (`DD/MM/YYYY-AM/PM` logs) + `CHANGELOG.md` updated | `session_logs.txt` & `CHANGELOG.md` verified |

## Phase 2: User Templates, Office Schemas & Visual Theme (In Progress)

| Step | Module / Topic | Focus & Architecture | Verification |
| :--- | :--- | :--- | :--- |
| **6** | **User Templates & Daily Diary** | `ROADMAP_PLAN.xlsx` & `ONBOARD_DIARY.xlsx` (`PLAN` vs `EVENT` + `REF_UNIQUE` sliding schedule) in `templates/user/docs/` | Both templates saved & validated |
| **7** | **Office Domain Schemas (`AppData`)** | Native Access functional bases saved in `AppData\Roaming\HydraOS\Docs\`: `PROC\HYDR-001_SYSTEM_PLAN.accdb`, `PROC\HYDR-001_BUG_TRACKER.accdb`, `NUTR\NUTR-0001_DAILY_LOG.accdb`, `FIN\FIN-0001_NORTHWIND_REF.accdb`, `USR\USR-001_PROFILE_DOSSIER.accdb` | Schemas & paths mapped for SQLite/Python bridge |
| **8** | **Project Gantt & Visual Theme** | Visual Gantt chart, task dependencies & true theme palette (`PURE_OBSIDIAN` `#000000` + cyan `rgb(95, 195, 225)` + domain colors) | Theme palette & Gantt ready |

## Phase 3: Lifecycle, Stargate & Desktop Shell (Next)

| Step | Module / Topic | Focus & Architecture | Verification |
| :--- | :--- | :--- | :--- |
| **9** | **First In, Last Out & Tray** | Minimize `session` to System Tray on boot; reopen on exit to update `CHANGELOG.md` & `git commit` | End-to-end session lifecycle tested |
| **10** | **User Profile & Stargate** | `USR-001` + `PROC-001` setup from `profile.json.tpl`, KeePass credential bridge & 8-chevron auth | User creation & Splash Screen terminal |
| **11** | **Office/SQLite Bridge & C# UI** | Point Python/SQLite resolvers to Office domain paths & connect `Form1.cs` -> `Desktop.cs` (`Pure Obsidian`) | End-to-end local-first desktop shell |
