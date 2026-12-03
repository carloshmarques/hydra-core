# HYDR-001 — HydraOS Architecture & Phase Plan

**Owner:** Carlos | **Edition:** 2026 (`v0.1.0 ALPHA`) | **Pace:** Step-by-step (no rush)

## Phase 1: Core Kernel, Codex & Session Engine (Done)

| Step | Module / Topic | Focus & Architecture | Verification |
| :--- | :--- | :--- | :--- |
| **1** | **Repository & Solution** | Clean `hydra-core` tree, `Hydra.sln`, `.gitignore` sovereign isolation & Python `session` project | Builds & runs cleanly (`HydraOS.bat` / `launcher.py`) |
| **2** | **Cartório (`codex`) & App** | `kernel.sqlite`, `codex` table (19 codes + regex), `application` & `host` linked dynamically | `HYDR` & `application` verified in `kernel.sqlite` |
| **3** | **System Discovery & Drivers** | Probe host (`pt-PT`, drives, Git) & render `data/drivers/defaults.cfg` dynamically | Zero unresolved `{placeholders}` in `data/drivers/` |
| **4** | **Directory Tree & PathResolver** | `index` table (15 portable paths: `APP`, `USER`, `TMP-001`, `BKP-0001` in `D:\HydraBackups`) + `./` resolver | Linux-style guard verified on all 15 paths |
| **5** | **Session Narrative & Crash Reporter** | `typewriter.py` (async SAPI voice) + `session.py` (`DD/MM/YYYY-AM/PM` logs) + `crash_reporter.py` (`kernel.sqlite` & GitHub Issues) | `session_logs.txt` & `crash_reports` verified |

## Phase 2: User Templates, Office Schemas & Visual Theme (Done)

| Step | Module / Topic | Focus & Architecture | Verification |
| :--- | :--- | :--- | :--- |
| **6** | **User Templates & Daily Diary** | `ROADMAP_PLAN.xlsx` & `ONBOARD_DIARY.xlsx` (`PLAN` vs `EVENT` + `REF_UNIQUE` sliding schedule) in `_app/_data/templates/` | Both templates saved & validated |
| **7** | **Office Domain Schemas (`AppData`)** | 17 sovereign paths mapped dynamically in `office_docs`: `FIN-0001`..`0005`, `USR-0001`..`0005`, `HYDR-0001_SYSTEM_PLAN.accdb`, `HYDR-0002_BUG_TRACKER.accdb`, `HOUS-0001`, `NUTR-0001`, `EDUC-0001`, `HLTH-0001` & `auth.vault` | `17/17 sovereign paths verified on disk` |
| **8** | **Project Gantt & Visual Theme** | Dynamic CLI Gantt (`scripts/launcher.py`) & true theme palette (`PURE_OBSIDIAN` `#000000` + cyan `rgb(95, 195, 225)` + domain colors) | Theme palette & Gantt live |

## Phase 3: Lifecycle, Stargate & Desktop Shell (In Progress)

| Step | Module / Topic | Focus & Architecture | Verification |
| :--- | :--- | :--- | :--- |
| **9** | **First In, Last Out & Tray** | Minimize `session` to System Tray on boot via `HydraOS.bat`; reopen cleanly on `poweroff` without polluting Git history | End-to-end session lifecycle tested (*Flawless*) |
| **10** | **User Profile & Stargate Auth** | AES-256 `auth.vault` + `kernel.sqlite [utilizadores]`, pre-login commands (`-h`, `help`, `poweroff`, `restart`) & synced audio (`cylon_command` -> `we_are_connected`) | Splash `tty1` login & audio chain verified |
| **11** | **Unified SQLite & Domain Views** | `HostDriverService`, `IntegrityService` (auto-backup restore), `OmeuDiaView` & `DayTicketHelper` unified on `kernel.sqlite`; audit 5 domain `UserControl`s (`Saude`, `Financas`, `Habitacao`, `Alimentacao`, `Educacao`) | `o_meu_dia` & `agenda_tickets` live; domain views audit next |
