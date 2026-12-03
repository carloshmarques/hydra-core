# HYDRA OS 777 // ROADMAP & ARCHITECTURAL MANIFEST
> **Sovereign Local-First Desktop Shell** | `.NET Framework 4.8 (WinForms)` + `SQLite` + `Python Ecosystem`  
> **Host Profile:** `carlo@Home` (`2720 Amadora, Portugal` | `CultureInfo: pt-PT` | `Currency: EUR €` | `UTF-8`)

---

## 1. VISÃO & CONCEITOS NUCLEARES DA APLICAÇÃO
* **Identidade Visual (`HydraOS // Pure Obsidian`):**
  * Fundo abissal preto puro (`#000000`) de ponta a ponta (perspetiva zenital de poço profundo, conforto visual máximo), com divisórias ultra-finas em azul-ciano (`rgb(95, 195, 225)`) e zero caixas quadradas pesadas.
  * Suporte para temas alternativos como *user choices* (`Emerald Kernel`, `Git Bash MINGW64`, `Solar Daylight`, `Power Saver`) e *override* manual de energia/efeitos (`PowerSaver` / `Balanced` / `HighPerf` + `Effects ON/OFF`).
* **Arquitetura Local-First & Cofre Soberano (`_app/_data/` → `data/`):**
  * Zero dependência obrigatória de cloud; primeiro arranque sonda o sistema e gera `application.json`, `host.json`, `defaults.cfg` e `kernel.sqlite`.
  * **Recuperação & Backups:** `data/temp` (`TMP-001`) para *HydraState Crash Recovery* (estilo AutoSave do Word) e `D:\HydraBackups` (`BKP-0001`) para *Shadow Copies* com carimbo de data/hora (`HYDRA_BKP_YYYYMMDD_HHMMSS`).
* **Filosofia & Inteligência Empática (`Keelix` & `OsirisMoodCycler`):**
  * **Voz & Narrativa Sincrónica (`typewriter.py`):** Cada linha escrita na consola/splash é pensada para ser falada em simultâneo (TTS futuro).
  * **`OsirisMoodCycler`:** Alterna estados de sessão (`FOCO_SERENO`, `EMPREITADA_ATIVA`, `VIGILIA_NOTURNA`, `MANHA_CLARA`), adaptando saudações, boletim meteorológico irónico (*Repórter Estrábico*), dicas rotativas (`Tips`) e curadoria multimédia local.
  * **`StressDetector` (Taskbar `MenuStrip`):** Se o utilizador abrir **mais de 4 tarefas/interfaces em simultâneo**, agrupa automaticamente em `⊞ GROUPED [N]` e ativa a pausa empática (*"Roma e Pavia não se fizeram num dia — o passado já foi!"*).
  * **`Keelix Live Search`:** Barra de pesquisa na taskbar inferior com busca instantânea em tempo real (`TextChanged`) no Códice, expressões filosóficas (*Heraclitus*, *D. H. Lawrence*) e registos das bases de dados.
  * **Telemetria Conky Aureola:** Monitorização ao vivo de `CPU`, `RAM`, `Uptime` e armazenamento real (`C:`, `D:`, `E:`, `G:` + drives virtuais).

---

## 2. O QUE JÁ ESTÁ CONCLUÍDO (`v0.0.1-alpha`)
- [x] **Python Kernel & Session Engine (`src/session/`):**
  - [x] **Cartório (`codex.py` + `kernel.sqlite`):** 19 códigos oficiais (`HYDR`, `SYS`, `APP`, `DIR`, `HST`, `DB`, `DRV`, `OK`, `LOG`, `WARN`, `PROF`, `USR`, `PROC`, `TMP`, `BKP`, `HLTH`, `FIN`, `HOUS`, `NUTR`, `EDUC`) + regex e `application` table.
  - [x] **System Discovery (`system_discovery.py`):** Sonda host (`pt-PT`, drives, Git) e renderiza `application.json`, `host.json` e `defaults.cfg` sem placeholders pendentes.
  - [x] **Directory Tree & PathResolver (`index_manager.py`, `path_resolver.py`):** 14 caminhos oficiais (`APP` + `USER`) verificados ao estilo Linux (`created`/`skipping`/`aborting`) e resolvidos dinamicamente (`./`).
  - [x] **Session Narrative (`typewriter.py`, `session.py`):** Logs isolados por sessão com carimbo `DD/MM/YYYY-AM/PM`.
- [x] **Templates & Esquemas Funcionais (`_app/_data/templates/` & `AppData\Roaming\HydraOS\Docs\`):**
  - [x] Moldes técnicos (`application.json.tpl`, `host.json.tpl`, `defaults.cfg.tpl`, `profile.json.tpl`) e moldes visuais Excel (`ROADMAP_PLAN.xlsx`, `ONBOARD_DIARY.xlsx` com suporte a `PLAN` vs. `EVENT` + `REF_UNIQUE`).
  - [x] Bases funcionais nativas do Office mapeadas em `AppData\Roaming\HydraOS\Docs\`: `PROC\HYDR-001_SYSTEM_PLAN.accdb`, `PROC\HYDR-001_BUG_TRACKER.accdb`, `NUTR\NUTR-0001_DAILY_LOG.accdb`, `FIN\FIN-0001_NORTHWIND_REF.accdb`, `USR\USR-001_PROFILE_DOSSIER.accdb`.
- [x] **Shell Principal C# (`Desktop.cs` & `Form1.cs` — `HydraOS // Pure Obsidian`):**
  - [x] Booter minimalista em preto puro, `MenuStrip` XFCE, `Sidebar` dos 6 domínios, `Top Hero`, `Aureola Telemetry`, `Terminal Dock` estilo Git Bash e `Taskbar` com `Live Search` e áudio encadeado (`Form1.cs`).

---

## 3. ESQUEMA UNIVERSAL DE ENTRADAS & DIÁRIO DE BORDO (KISS)
* **Cabeçalho do Dossier (`Entradas`):** `EntradaID` + `IndexID` (liga ao `[index]` → `codex`), `OwnerID / EntidadeID`, `Data`, `Assunto`, `Descrição`, `Estado` (`Pendente`, `Em Curso`, `Concluído`), `Qtd`, `ValorUnitario (€)`, `Total (€)` e `TipoMovimento` (`Saldo/Entrada`, `Despesa`, `Agendamento`, `Nota`).
* **Adendas Cronológicas (`SupplementaryLogs` — *Captain's Log, Supplemental*):** Tabela filha (`LogID`, `EntradaID`, `DataHora`, `NotaAdenda`) para registar imprevistos, emendas ou atualizações ao longo do dia sem alterar nem apagar o registo original.

---

## 4. ORDEM DE TRABALHOS — PRÓXIMOS PASSOS

### Fase 1: Ciclo de Vida Python & Visual Theme
1. **Project Gantt & Paleta Oficial:** Fechar o molde visual de Gantt e mapear as cores oficiais de cada domínio sobre o fundo `PURE_OBSIDIAN` (`#000000`).
2. **Ciclo *First In, Last Out* + *System Tray* (`session.py`):** Minimizar para a bandeja após o arranque, manter logs ativos e reabrir no encerramento para atualizar `CHANGELOG.md` e executar `git commit`.
3. **Fluxo de Perfil (`USR-001` + `PROC-001`) & KeePass Bridge:** Criação de utilizador a partir do `profile.json.tpl` com credenciais encriptadas no KeePass.

### Fase 2: Ponte SQLite / Office & Shell C# (`Hydra.Kernel` + `Desktop.cs`)
4. **Conectar `Form1.cs` ao Novo `Desktop.cs` & `OsirisMoodCycler.cs`:** Ligar a autenticação dos 8 *chevrons* ao `Desktop` (`Pure Obsidian`) e extrair o `OsirisMoodCycler` + `KittScannerBar` + `Notify Services` para `Hydra.Kernel`.
5. **Ponte Python/SQLite para os Caminhos do Office:** Registar os caminhos das bases `.accdb` / `.xlsx` de `AppData\Roaming\HydraOS\Docs\` no `[index]` para leitura/inserção direta.
6. **Módulos Funcionais (`UserControl`s no `_pnlWorkspaceOutlet`):** `SAÚDE` (Cheque-Dentista SNS, vitais e medicação), `FINANÇAS` (inventário e faturas com IVA), `NUTRIÇÃO` (fichas técnicas, stock de despensa e 155 *Tips*), `EDUCAÇÃO` (cursos e apontamentos) e `Heraclitus Lock Screen`.
