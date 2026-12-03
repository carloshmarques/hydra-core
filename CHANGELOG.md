<!-- markdownlint-disable MD024-->
# Changelog

All notable changes to the **hydra-core** project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/) and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [Unreleased]

### Added

* **Cartório (`codex.py`) & Kernel Database (`kernel.sqlite`):** Registry table `codex` with 19 official system/domain codes, entry prefixes, and regex validation patterns linked via foreign key to the `application` table (`HYDR`).
* **System Discovery Engine (`system_discovery.py`):** Automated host environment probing (`pt-PT`, storage drives, Git branch/remote) rendering clean `application.json`, `host.json`, and `defaults.cfg` drivers from `_app/_data/templates/application/`.
* **Directory Tree & PathResolver (`index_manager.py`, `path_resolver.py`):** Master `[index]` catalog mapping 14 `APP` and `USER` paths (including `TMP-001` for *HydraState Crash Recovery* and `BKP-0001` for shadow backups in `D:\HydraBackups`) with Linux-style directory verification and dynamic `./` path resolution.
* **Session Narrative & Logging (`typewriter.py`, `session.py`):** Character-by-character console narration (TTS-ready) with `DD/MM/YYYY-AM/PM` headers and isolated per-session log folders (`data/logs/YYYYMMDD_HHMMSS/session_logs.txt`).
* **Organized Template & Docs Tree:** Separated `_app/_data/templates/application/`, `_app/_data/templates/user/profiles/` (`profile.json.tpl`), `_app/_data/templates/user/docs/` (`ROADMAP_PLAN.xlsx`), and `_app/_docs/planning.md`.
* **Chained Authentication Audio & Mood Curation (`Form1.cs`, `OsirisMoodCycler.cs`, `IntegrityService.cs`):** Sequential WPF `MediaPlayer` playback, self-healing audio assets, and dynamic mood media curation.

### Changed

* **Standardized English Codebase & `.gitignore`:** Enforced 100% English technical schemas and identifiers across Python modules, templates, and `.gitignore` (ignoring local `_data/`, `_docs/`, `data/`, and `.sqlite` runtime files).
* **Repository Root & Terminal Dock (`HostDriverService.cs`, `Desktop.cs`):** Exposed `RepoRoot` property and simplified the Git Bash welcome prompt.

### Removed

* Legacy mixed-language driver JSONs, early SQLite prototypes, and obsolete Jekyll/launcher scripts from `data/drivers/` and `scripts/`.

---

## - 2026-11-21

### Added

* Initial project structure from **[josee9988/project-template](https://github.com/Josee9988/project-template)**.
