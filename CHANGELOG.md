<!-- markdownlint-disable MD024-->
# **Change Log** 📜📝

All notable changes to the "**hydra-core**" project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/) and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [**Unreleased**]

### Added

* Flat root directory structure (`data/`, `src/`, `templates/`, `assets/`) and private workspace folders (`_data/`, `_docs/`, `_drafts/`).
* Standard `.gitattributes` file for cross-platform line-ending normalization.

### Changed

* Rewritten `.gitignore` entirely in English and configured it to ignore local workspace folders (`_data/`, `_docs/`, `_drafts/`) and `.sqlite` databases.
* Standardized `assets/img/` SVG filenames to English (`kebab-case`).

### Removed

* Deep nested `system/data/` directory structure and early SQLite database prototypes from version control.

---

## [**0.0.1**] - 2026-11-21

### Added

* The basic project structure from **[josee9988/project-template](https://github.com/Josee9988/project-template)**.


## - 2026-11-29
### Added
- **Áudio Encadeado de Autenticação (`Form1.cs`):** Reprodução sequencial nativa via WPF `MediaPlayer` (thread STA) tocando `we_are_connected.mp3` (Voivod, 8s) seguido de `cylon_command.mp3` (*"By your command"*, 3s) após validação dos 9 Chevrons.
- **Auto-reparação de Recursos Sonoros (`IntegrityService.cs`):** Verificação e sincronização automática dos ficheiros MP3 essenciais entre `assets/moods/` e `OneDrive\Videos\Moods\`.
- **Curadoria Dinâmica de Humores (`OsirisMoodCycler.cs` & `MediaCuratorDriver.cs`):** Leitura direta de `data/moods.json` com suporte a pastas visuais, GIFs de destaque e faixas sugeridas por ciclo.
- **Galeria & Mockups (`_docs/`):** Pasta `_docs/screenshots/` criada e diagramas vetoriais (`side-layout-mockup.svg`, `diagram.svg`) organizados e referenciados no `README.md`.

### Changed
- **Exposição de Raiz do Repositório (`HostDriverService.cs`):** Propriedade `RepoRoot` disponibilizada para acesso direto aos diretórios `_data/`, `data/` e `assets/`.
- **Terminal Dock (`Desktop.cs`):** Simplificação do banner de boas-vindas (`WriteGitBashWelcome`) eliminando o prompt duplicado.

### Removed
- **Higiene do Repositório:** Remoção de ficheiros legados de Jekyll da pasta `scripts/` (`atualizar_dashboard.*`, `dashboard.*`, `new`, `newpost`, `serve*`, `update_chart.js*`), temporários `.sqbpro` e exclusão da pasta privada `data/` do rastreamento Git.
