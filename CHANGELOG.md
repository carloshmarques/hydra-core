<!-- markdownlint-disable MD024-->
# Changelog

All notable changes to the **hydra-core** project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/) and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [Unreleased]

### Added

* **Bidirectional Medical Appointments Sync:** Link `SaudeView.cs` (`DOM_SAUDE`) directly to `saude_consultas` in `kernel.sqlite` so appointments created or updated in `UserProfileView` appear automatically in both views.
* **Dual Receipt Attachments & Storage Agnosticism:** Support two separate document attachments per ledger entry (`Comprovativo Pagamento` + `Fatura / Recibo`), agnostic Conky drive telemetry (`C:\` + 2 largest drives), interactive terminal `backup` target selection, and safe-eject warnings for external drives on `poweroff`.

---

## [0.1.0-alpha] - 2026-12-04

### Added

* **6-Tab Sovereign User Profile (`UserProfileView.cs` — `USR-001`):** Complete personal dossier persisted in `kernel.sqlite` covering Identity, Civil & Banking Data (`utilizador_dados_mecanograficos`), Special Circumstances (`utilizador_special_circumstances`), Emergency Guardians (`utilizador_contactos_emergencia`), Healthcare Specialists (`saude_medicos_especialidades`), Appointments (`saude_consultas`), and Socioeconomic / PSI Profile (`utilizador_socioeconomico`).
* **Automatic Sovereign Document Indexing (`DOC-USR` & `DOC-FIN`):** Non-intrusive file indexing preserving user-chosen paths under `USR-001`, automatic relocation lookup on load, `codex` / `office_docs` registration, and mirrored shadow backups in `BKP`.
* **4-Tab Finance & Monetary Inventory (`FinancasView.cs` — `DOM_FIN`):** SQLite-backed personal ledger (`financas_contas`, `financas_entidades`, `financas_receitas_origens`, `financas_movimentos`) supporting multiple monetary containers (*Banco CTT*, *Carteira Física*), PSI recurring income templates, invoice attachments, and full in-place row editing without deletion.
* **9-Chevron Stargate Authentication & Sidebar Avatar (`Form1.cs`, `Desktop.cs`, `CryptoVaultService.cs`):** Interactive Stargate glyph dialer, Point of Origin center trigger, AES-256 vault sync with `kernel.sqlite [utilizadores]`, and live sidebar avatar rendering.
* **Cartório (`codex.py`), Discovery & Lifecycle Engine (`session.py`, `index_manager.py`, `crash_reporter.py`):** Portable SQLite kernel, host environment discovery (`pt-PT`), dynamic path indexing, SAPI typewriter narration, System Tray minimization, and automated crash reporting.

### Changed

* **Sanitized Public Kernel Template (`_app/_data/templates/vault/kernel.sqlite`):** Updated clean template schema with all profile, health, and finance tables while stripping personal records for safe `git clone` portability.
* **Unified Desktop Shell (`Desktop.cs`, `OmeuDiaView.cs`, `IntegrityService.cs`):** Consolidated daily logs (`o_meu_dia`), calendar tickets (`agenda_tickets`), and automatic backup restoration onto `kernel.sqlite`.

### Removed

* Legacy `financas_ledger.json` flat-file persistence and early `sistema.sqlite` prototypes.

---

## - 2026-11-21

### Added

* Initial project structure from **[josee9988/project-template](https://github.com/Josee9988/project-template)**.
