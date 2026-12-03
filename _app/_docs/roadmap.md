# HYDRA OS 777 // ROADMAP & ARCHITECTURAL MANIFEST
> **Sovereign Local-First Desktop Shell** | `.NET Framework 4.8 (WinForms)` + `SQLite` + `Python Ecosystem`  
> **Host Profile:** `carlo@Home` (`2720 Amadora, Portugal` | `CultureInfo: pt-PT` | `Currency: EUR €` | `UTF-8`)

---

## 1. VISÃO & CONCEITOS NUCLEARES DA APLICAÇÃO
* **Identidade Visual (`HydraOS // Pure Obsidian`):**
  * Fundo abissal preto puro (`#000000`) de ponta a ponta (perspetiva zenital de poço profundo, conforto visual máximo), com divisórias ultra-finas em azul-ciano (`rgb(95, 195, 225)`) e zero caixas quadradas pesadas.
  * Suporte para temas alternativos como *user choices* (`Emerald Kernel`, `Git Bash MINGW64`, `Solar Daylight`, `Power Saver`) e *override* manual de energia/efeitos (`PowerSaver` / `Balanced` / `HighPerf` + `Effects ON/OFF`).
* **Arquitetura Local-First & Cofre Soberano (`_app/_data/vault/kernel.sqlite`):**
  * Zero dependência obrigatória de cloud; primeiro arranque sonda o sistema (`pt-PT`, drives, Git), cria `kernel.sqlite` do zero (100% portável para `git clone` / *forks*), atualiza `defaults.cfg` e verifica 15 diretórios + 10 esquemas Office/Vault.
  * **Recuperação & Backups:** `data/temp` (`TMP-001`) para *HydraState Crash Recovery*, `D:\HydraBackups` (`BKP-0001`) para *Shadow Copies* com auto-restauro no arranque C# (`IntegrityService.cs`), e `crash_reporter.py` com registo automático em `kernel.sqlite [crash_reports]` + abertura de *Issue* no GitHub.
* **Filosofia & Inteligência Empática (`Keelix` & `OsirisMoodCycler`):**
  * **Voz & Narrativa Sincrónica (`typewriter.py`):** Cada linha escrita na consola é narrada em tempo real via PowerShell SAPI assíncrono (`_get_voice_pipe`).
  * **`OsirisMoodCycler`:** Alterna estados de sessão (`FOCO_SERENO`, `EMPREITADA_ATIVA`, `VIGILIA_NOTURNA`, `MANHA_CLARA`), adaptando saudações, boletim meteorológico irónico (*Repórter Estrábico*) e curadoria multimédia local.
  * **`StressDetector` (Taskbar `MenuStrip`):** Se o utilizador abrir **mais de 4 tarefas/interfaces em simultâneo**, agrupa automaticamente em `⊞ GROUPED [N]` e ativa a pausa empática.
  * **`Keelix Live Search`:** Barra de pesquisa na taskbar inferior com busca instantânea em tempo real (`TextChanged`) no Códice, expressões filosóficas e registos das bases de dados.
  * **Telemetria Conky Aureola:** Monitorização ao vivo de `CPU`, `RAM`, `Uptime` e armazenamento real (`C:`, `D:`, `E:`, `G:` + drives hot-plug).

---

## 2. O QUE JÁ ESTÁ CONCLUÍDO (`v0.1.0-alpha`)
- [x] **Python Kernel & Session Engine (`src/session/`):**
  - [x] **Cartório (`codex.py` + `kernel.sqlite`):** 19 códigos oficiais (`HYDR`, `SYS`, `APP`, `DIR`, `HST`, `DB`, `DRV`, `OK`, `LOG`, `WARN`, `PROF`, `USR`, `PROC`, `TMP`, `BKP`, `HLTH`, `FIN`, `HOUS`, `NUTR`, `EDUC`) + `application` e `host` tables.
  - [x] **System Discovery (`system_discovery.py`):** Sonda host (`pt-PT`, drives, Git) e atualiza `defaults.cfg` dinamicamente.
  - [x] **Directory Tree & PathResolver (`index_manager.py`, `path_resolver.py`):** 15 caminhos oficiais (`APP` + `USER`) e 10 esquemas soberanos (`office_docs`) verificados dinamicamente via `Path.home()` / `APPDATA`.
  - [x] **Ritual *First In, Last Out* (`HydraOS.bat`, `session.py`, `main.py`, `crash_reporter.py`):** Arranque com voz e typewriter, minimização limpa para System Tray, captura automática de crashes (`crash_reports` + GitHub Issues) e encerramento limpo após `poweroff`.
- [x] **Templates & Esquemas Funcionais (`_app/_data/templates/` & `AppData\Roaming\HydraOS\Docs\`):**
  - [x] Moldes técnicos (`application.json.tpl`, `host.json.tpl`, `defaults.cfg.tpl`, `profile.json.tpl`) e 10 bases/cofres nativos verificados (`FIN-0001`, `FIN-0002`, `USR-0002`, `USR-0003`, `HYDR-0001_SYSTEM_PLAN.accdb`, `HYDR-0002_BUG_TRACKER.accdb`, `HOUS-0001`, `NUTR-0001`, `HLTH-0001`, `VAULT-0001`).
- [x] **Shell Principal C# (`Form1.cs`, `TerminalControl.cs`, `Desktop.cs`):**
  - [x] Booter minimalista em preto puro (`tty1`) com comandos pré-login (`-h`, `help`, `poweroff`, `restart`), cofre AES-256 ligado ao `kernel.sqlite [utilizadores]` e transição sonora sincronizada (`cylon_command` -> `we_are_connected` -> Desktop).
  - [x] `Desktop.cs` (`Pure Obsidian`) com `MenuStrip` XFCE, Calendário ligado ao `kernel.sqlite [agenda_tickets]`, `Captain's Log` (`OmeuDiaView` -> `kernel.sqlite [o_meu_dia]`), `Aureola Telemetry`, `Terminal Dock` e 6 Views de domínios.

---

## 3. ESQUEMA UNIVERSAL DE ENTRADAS & DIÁRIO DE BORDO (KISS)
* **Cabeçalho do Dossier (`Entradas` / `o_meu_dia`):** `EntradaID` + `IndexID` (liga ao `[index]` → `codex`), `DataHora`, `Assunto`, `Topicos`, `FraseDia`, `Proposito`, `Significado`, `Exemplo`, `Conclusao` (`Em curso`, `Concluído`, `Pendente / Seguimento`).
* **Adendas Cronológicas (*Captain's Log, Supplemental*):** Registo cronológico imutável no mesmo dossiê para anotar imprevistos, pausas ou ajustes reais ao longo do dia sem apagar o registo original.

---

## 4. ORDEM DE TRABALHOS — PRÓXIMOS PASSOS (GANTT)

### Fase 1: Ciclo de Vida Python & Visual Theme — [CONCLUÍDA]
- [x] **Orquestrador & Gantt Dinâmico (`scripts/launcher.py`):** Dashboard CLI com leitura de estado Git e progresso real do `roadmap.md`.
- [x] **Ciclo *First In, Last Out* + *System Tray* (`session.py` + `HydraOS.bat`):** Minimização para a bandeja após o arranque, logs isolados e fecho limpo no `poweroff` sem commits automáticos indesejados.
- [x] **Resolução Dinâmica de Caminhos & Bug Reporter (`index_manager.py` + `crash_reporter.py`):** 100% portável para `git clone` / *forks*, com registo automático de falhas no `kernel.sqlite` e GitHub Issues.

### Fase 2: Ponte SQLite / Office & Shell C# (`Hydra.Kernel` + `Desktop.cs`)
- [x] **Autenticação AES-256 & Boot Sincronizado (`Form1.cs` + `TerminalControl.cs` + `CryptoVaultService.cs`):** Login ligado ao `kernel.sqlite`, comandos pré-login e sequência sonora sincronizada.
- [x] **Unificação SQLite do Desktop (`HostDriverService`, `IntegrityService`, `OmeuDiaView`, `DayTicketHelper`):** Remoção do `sistema.sqlite` legado; diário de bordo, tickets do calendário e auto-restauro de backups ligados ao `kernel.sqlite`.
- [ ] **Auditoria de Paths nas 5 Views de Domínio:** Validar se `SaudeView.cs`, `FinancasView.cs`, `HabitacaoView.cs`, `PantryKeelixView.cs` e `EducacaoView.cs` abrem todos os `.accdb` de `AppData\Roaming\HydraOS\Docs\` sem referências antigas.
- [ ] **KeePass Bridge & Perfil `USR-0001`:** Integração de credenciais e leitura de metadados do perfil pessoal.
- [ ] **Heraclitus Lock Screen & Atalhos Globais:** Implementar o ecrã de bloqueio filosófico no `MenuStrip` XFCE.
