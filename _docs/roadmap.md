# HYDRA OS 777 // ROADMAP & ARCHITECTURAL MANIFEST
> **Sovereign Local-First Desktop Shell** | `.NET Framework 4.8 (WinForms)` + `SQLite` + `Python Ecosystem`  
> **Host Profile:** `carlo@Home` (`2720 Amadora, Portugal` | `CultureInfo: pt-PT` | `Currency: EUR €` | `UTF-8`)

---

## 1. VISÃO & CONCEITOS NUCLEARES DA APLICAÇÃO
* **Identidade Visual (`HydraOS // Pure Obsidian`):**
  * Fundo abissal preto puro (`#000000`) de ponta a ponta (perspetiva zenital de poço profundo, conforto visual máximo), com divisórias ultra-finas em azul-ciano (`rgb(95, 195, 225)`) e zero caixas quadradas pesadas.
  * Suporte para temas alternativos como *user choices* (`Emerald Kernel`, `Git Bash MINGW64`, `Solar Daylight`, `Power Saver`) e *override* manual de energia/efeitos (`PowerSaver` / `Balanced` / `HighPerf` + `Effects ON/OFF`).
* **Arquitetura Local-First & Cofre Soberano (`_data/` → `data/`):**
  * Zero dependência obrigatória de cloud; primeiro arranque clona `_data/` para `data/` e inicializa `host.json` + `sistema.sqlite`.
  * Persistência dual: `RAM` durante a sessão ativa e consolidação para `ROM` (`data/logs/YYYYMMDD_session.json` + SQLite) no encerramento/consolidação.
* **Filosofia & Inteligência Empática (`Keelix` & `OsirisMoodCycler`):**
  * **`OsirisMoodCycler`:** Alterna estados de sessão (`FOCO_SERENO`, `EMPREITADA_ATIVA`, `VIGILIA_NOTURNA`, `MANHA_CLARA`), adaptando saudações, boletim meteorológico irónico (*Repórter Estrábico*) e curadoria multimédia local.
  * **`StressDetector` (Taskbar `MenuStrip`):** Se o utilizador abrir **mais de 4 tarefas/interfaces em simultâneo**, agrupa automaticamente em `⊞ GROUPED [N]` e ativa a pausa empática (*"Roma e Pavia não se fizeram num dia — o passado já foi!"*).
  * **`Keelix Live Search`:** Barra de pesquisa na taskbar inferior com busca instantânea em tempo real (`TextChanged`) no Códice, expressões filosóficas (*Heraclitus*, *D. H. Lawrence*) e registos das bases de dados.
  * **Telemetria Conky Aureola:** Monitorização ao vivo de `CPU`, `RAM (16 GB)`, `Uptime`, núcleos e armazenamento real (`C: Home`, `D: Backup`, `E: Office`, `G: Development` + drives virtuais `OneDrive`, `MEGA`, `Dropbox`, `Google Drive`).

---

## 2. O QUE JÁ ESTÁ CONCLUÍDO & COMPILADO (`v0.0.1-layout`)
- [x] **Booter (`Form1.cs`):** Ecrã de arranque minimalista em preto puro com símbolo orbital SVG, verificação de integridade (`_data` → `data`), sincronização inicial SQLite (`aplicacao` + `host`) e desafio de login.
- [x] **Shell Principal (`Desktop.cs` — `HydraOS // Pure Obsidian`):**
  - [x] `MenuStrip` superior estilo XFCE (`Hydra`, `View`, `Tools`, `Help`) + relógio `pt-PT` com `MonthCalendar` popup + botões rápidos (`—`, `🔒`, `⏻`).
  - [x] `Sidebar` esquerda com símbolo orbital vetorial (`HYDRA PROJECTS`), perfil do utilizador (`carlo // ROLE: [SU]`) e navegação dos **6 Domínios Pivot** (`SISTEMA`, `SAÚDE`, `FINANÇAS`, `HABITAÇÃO`, `ALIMENTAÇÃO`, `EDUCAÇÃO`).
  - [x] `Top Hero` com título, `Mood` ativo, boletim meteorológico local e botões de *override* (`Mode: HighPerf` e `Effects: ON`).
  - [x] `Aureola Telemetry` à direita com barras ao vivo de `CPU`, `RAM`, `Uptime` e leitura real das unidades físicas (`OPTIMAL`, `ACCEPTABLE`, `WARNING`, `CRITICAL`).
  - [x] `Terminal Dock` estilo Git Bash (`carlo@Home HYDRA64 ~/core $`) com comandos CLI funcionais (`help`, `status`, `clear`, `logout`, `reboot`, `poweroff`).
  - [x] `Taskbar MenuStrip` inferior com agrupamento inteligente (`> 4 tasks`) e `Live Search` enquanto digita (`TextChanged`).

---

## 3. ORDEM DE TRABALHOS — PRÓXIMOS PASSOS (POR FAZER)

### Fase 1: Arrumar a Casa & Ligar o Núcleo de Dados
1. **Conectar `Form1.cs` ao Novo `Desktop.cs`:** Garantir que o login no `Form1` abre o novo `Desktop` (`HydraOS // Pure Obsidian`) em vez do antigo `DesktopControl`.
2. **Driver `OsirisMoodCycler.cs` (`Hydra.Kernel`):** Extrair a lógica de ciclos de humor, citações filosóficas (*Heraclitus*, *D. H. Lawrence*) e seleção de faixas para uma classe dedicada em `Hydra.Kernel`.
3. **Caminhos Reais (`Environment.SpecialFolder`) & Cultura (`CultureInfo`):**
   * Enriquecer `host.json` e a tabela `host` em `_data/sistema.sqlite` com `MyMusic`, `MyVideos`, `MyDocuments`, `Desktop` e formatação regional `pt-PT` (`EUR €`, `+351`, `UTF-8`, IP local).
   * Atualizar o `switch / case` da narrativa de Boot no `Form1` para anunciar estas pastas e unidades montadas (`C:`, `D:`, `E:`, `G:`).
4. **Persistência de Preferências (`defaults.cfg` + `user_default.json`):** Guardar o tema escolhido e os *overrides* (`Mode` e `Effects`) no disco.

### Fase 2: Módulos Funcionais (`UserControl`s no `_pnlWorkspaceOutlet`)
5. **Logo Oficial `hydra-logo.svg`:** Renderizar o ficheiro vetorial exato `hydra-logo.svg` no canto superior ou inferior esquerdo.
6. **Mini-Reprodutor Empático & Tips (`Estado de Repouso`):** Ligar às pastas locais (`~/OneDrive/Videos` e `MyMusic`) para tocar faixas locais (*Repórter Estrábico*, *Jorge Palma*, *Vinicius & Toquinho*, sons de boot) consoante o `Mood` do `OsirisMoodCycler`.
7. **Domínios Pessoais & Templates (Inspiração Estrutural CRUD + Excel/SQLite):**
   * **`SAÚDE`:** Registo do processo de odontologia (ida ao Centro de Saúde para renovação do **Cheque-Dentista SNS**, higienização, extrações e moldes de prótese).
   * **`FINANÇAS` & `INVENTORY MANAGEMENT SYSTEM`:** Módulo CRUD limpo (`DataGridView` + `Add / Update / Remove / Clear` em `EUR €`) adaptado para inventário doméstico/mobília e faturas com IVA.
   * **`EDUCAÇÃO`:** Tracking do curso de datilografia e apontamentos estruturados (estilo árvore de capítulos).
8. **Heraclitus Lock Screen & WebView AI Synthesis:** Ecrã de bloqueio filosófico e integração de pesquisa generativa local na *Keelix Omnibox*.

### Fase 3: Ecossistema Python (`SessionManager.py` — *Captain's Log*)
9. **Separar `HydraLauncher` vs. `SessionManager.py`:** Implementar o `SessionManager.py` como diário de bordo de repositórios e agenda diária com suporte a adendas cronológicas (**`Captain's Log, Supplemental`** — estilo comentários à margem sem alterar o registo original).


Como este chat já está comprido e pesado no teu browser, faz assim para abrires o novo chat sem perderes esta atualização:
1. Acrescenta só essas duas notas (OsirisMoodCycler.cs e KittScannerBar + Notify Services) no teu ficheiro _docs/roadmap.md aí no VS Code.
2. Abre uma nova conversa e cola o roadmap.md atualizado logo na primeira mensagem.
Cola o _docs/roadmap.md atualizado no novo chat — arrancamos imediatamente pelo Passo 1 (Form1.cs → novo Desktop.cs) e pela criação do driver OsirisMoodCycler.cs!(ultimo chat,  na ba demorada!)




Esquema Final Super Simples (KISS) das Entradas

• Cabeçalho do Dossier (Entradas):
	• EntradaID + IndexID (liga ao Índice → Códice)
	• OwnerID / EntidadeID (quem é o dono e com que entidade/loja/clínica se relaciona)
	• Data + Assunto + Descrição + Estado (Pendente, Em Curso, Concluído)
	• Qtd + ValorUnitario (€) + Total (€) + TipoMovimento (Saldo/Entrada, Despesa, Agendamento, Nota)
• Adendas Cronológicas (SupplementaryLogs):
	• Uma tabela filha mínima (LogID, EntradaID, DataHora, NotaAdenda) — funciona exatamente como os balões de comentário à margem do Word, permitindo registar atualizações, emendas ou passos seguintes ao longo do dia sem nunca apagar o registo original!


# HYDRA OS 777 // ROADMAP & ARCHITECTURAL MANIFEST
> **Sovereign Local-First Desktop Shell** | `.NET Framework 4.8 (WinForms)` + `SQLite` + `Python Ecosystem`  
> **Host Profile:** `carlo@Home` (`2720 Amadora, Portugal` | `CultureInfo: pt-PT` | `Currency: EUR €` | `UTF-8`)

---

## 1. VISÃO & CONCEITOS NUCLEARES DA APLICAÇÃO
* **Identidade Visual (`HydraOS // Pure Obsidian`):**
  * Fundo abissal preto puro (`#000000`) de ponta a ponta (perspetiva zenital de poço profundo, conforto visual máximo), com divisórias ultra-finas em azul-ciano (`rgb(95, 195, 225)`) e zero caixas quadradas pesadas.
  * Suporte para temas alternativos como *user choices* (`Emerald Kernel`, `Git Bash MINGW64`, `Solar Daylight`, `Power Saver`) e *override* manual de energia/efeitos (`PowerSaver` / `Balanced` / `HighPerf` + `Effects ON/OFF`).
* **Arquitetura Local-First & Cofre Soberano (`_data/` → `data/`):**
  * Zero dependência obrigatória de cloud; primeiro arranque clona `_data/` para `data/` e inicializa `host.json` + `sistema.sqlite`.
  * Persistência dual: `RAM` durante a sessão ativa e consolidação para `ROM` (`data/logs/YYYYMMDD_session.json` + SQLite) no encerramento/consolidação.
* **Filosofia, Voz & Linguagem (`Keelix`, `HydraVoice`, `HydraLanguage` & `OsirisMoodCycler`):**
  * **`HydraVoiceService` (Referência Jor-El / Scout Ship):** Saudação por voz na autenticação (*"User authenticated. Welcome back, Carlo."*) e alertas empáticos.
  * **`HydraLanguageService` (Visor Predator / Pictoglifos Keelix):** Escreve primeiro nos pictoglifos próprios de Hydra/Keelix e decodifica caractere a caractere para `pt-PT`.
  * **`OsirisMoodCycler`:** Alterna estados de sessão (`FOCO_SERENO`, `EMPREITADA_ATIVA`, `VIGILIA_NOTURNA`, `MANHA_CLARA`), adaptando saudações, boletim meteorológico irónico (*Repórter Estrábico*) e curadoria multimédia local.
  * **`StressDetector` (Taskbar `MenuStrip`):** Se o utilizador abrir **mais de 4 tarefas/interfaces em simultâneo**, agrupa automaticamente em `⊞ GROUPED [N]` e ativa a pausa empática (*"Roma e Pavia não se fizeram num dia — o passado já foi!"*).
  * **`Keelix Live Search`:** Barra de pesquisa na taskbar inferior com busca instantânea em tempo real (`TextChanged`) no Códice, expressões filosóficas (*Heraclitus*, *D. H. Lawrence*) e registos das bases de dados.
  * **Telemetria Conky Aureola:** Monitorização ao vivo de `CPU`, `RAM (16 GB)`, `Uptime`, núcleos e armazenamento real (`C: Home`, `D: Backup`, `E: Office`, `G: Development` + drives virtuais `OneDrive`, `MEGA`, `Dropbox`, `Google Drive`).

---

## 2. O QUE JÁ ESTÁ CONCLUÍDO & COMPILADO (`v0.0.2-shell`)
- [x] **Booter (`Form1.cs`):** Ecrã de arranque minimalista em preto puro com símbolo orbital SVG, verificação de integridade (`_data` → `data`), sincronização inicial SQLite (`aplicacao` + `host`), voz de autenticação Jor-El e transição direta para o novo `Desktop.cs`.
- [x] **Driver `OsirisMoodCycler.cs` (`Hydra.Kernel`):** Ciclos de humor, citações filosóficas (*Heraclitus*, *D. H. Lawrence*), boletim *Repórter Estrábico* e curadoria multimédia.
- [x] **Shell Principal (`Desktop.cs` — `HydraOS // Pure Obsidian`):**
  - [x] `MenuStrip` superior estilo XFCE (`Hydra`, `View`, `Tools`, `Help`) + relógio `pt-PT` com `MonthCalendar` popup + botões rápidos (`—`, `🔒`, `⏻`).
  - [x] `Sidebar` esquerda com símbolo orbital vetorial (`HYDRA PROJECTS`), perfil do utilizador (`carlo // ROLE: [SU]`) e navegação dos **6 Domínios Pivot** (`SISTEMA`, `SAÚDE`, `FINANÇAS`, `HABITAÇÃO`, `ALIMENTAÇÃO`, `EDUCAÇÃO`).
  - [x] `Top Hero` com título, `Mood` ativo, boletim meteorológico local e botões de *override* (`Mode: HighPerf` e `Effects: ON`).
  - [x] `Aureola Telemetry` à direita com barras ao vivo de `CPU`, `RAM`, `Uptime` e leitura real das unidades físicas (`OPTIMAL`, `ACCEPTABLE`, `WARNING`, `CRITICAL`).
  - [x] `Terminal Dock` estilo Git Bash (`carlo@Home HYDRA64 ~/core $`) com comandos CLI funcionais (`help`, `status`, `clear`, `logout`, `reboot`, `poweroff`).
  - [x] `Taskbar MenuStrip` inferior com agrupamento inteligente (`> 4 tasks`) e `Live Search` enquanto digita (`TextChanged`).
- [x] **Esquema SQLite KISS Definido (`Entradas` + `SupplementaryLogs`):** Estrutura pronta com `IndexID`, `OwnerID`, `EntidadeID`, `Total` calculado (`Qtd * ValorUnitario` em `EUR €`) e adendas cronológicas imutáveis (`SupplementaryLogs`).

---

## 3. ORDEM DE TRABALHOS — PRÓXIMOS PASSOS (POR FAZER)

### Fase 1: Identidade, Segurança & Núcleo de Dados
1. **`HydraLanguageService.cs` (`Hydra.Kernel`):** Alfabeto pictoglífico próprio de Hydra/Keelix com animação de descodificação progressiva para `pt-PT` (estilo visor *Predator*).
2. **`StargateAuthMethod` (`Hydra.Kernel/StargateAuthService.cs`):** Autenticação modular por sequência de *chevrons*/glifos com hash SHA-256 no `sistema.sqlite`, `KittScannerBar` e integração no login/`Lock Screen`.
3. **Caminhos Reais (`Environment.SpecialFolder`) & Cultura (`CultureInfo`):**
   * Enriquecer `host.json` e a tabela `host` em `_data/sistema.sqlite` com `MyMusic`, `MyVideos`, `MyDocuments`, `Desktop` e formatação regional `pt-PT` (`EUR €`, `+351`, `UTF-8`, IP local).
   * Atualizar o `switch / case` da narrativa de Boot no `Form1` para anunciar estas pastas e unidades montadas (`C:`, `D:`, `E:`, `G:`).
4. **Persistência de Preferências (`defaults.cfg` + `user_default.json`):** Guardar o tema escolhido e os *overrides* (`Mode` e `Effects`) no disco.

### Fase 2: Módulos Funcionais (`UserControl`s no `_pnlWorkspaceOutlet`)
5. **Logo Oficial `hydra-logo.svg`:** Renderizar o ficheiro vetorial exato `hydra-logo.svg` no canto superior ou inferior esquerdo.
6. **Mini-Reprodutor Empático & Tips (`Estado de Repouso`):** Ligar às pastas locais (`~/OneDrive/Videos` e `MyMusic`) para tocar faixas locais (*Repórter Estrábico*, *Jorge Palma*, *Vinicius & Toquinho*, sons de boot) consoante o `Mood` do `OsirisMoodCycler`.
7. **Domínios Pessoais & Templates (CRUD KISS `Entradas` + `SupplementaryLogs` em `EUR €`):**
   * **`SAÚDE`:** Registo do processo de odontologia (ida ao Centro de Saúde para renovação do **Cheque-Dentista SNS**, higienização, extrações e moldes de prótese).
   * **`FINANÇAS` & `INVENTORY MANAGEMENT SYSTEM`:** Módulo CRUD limpo (`DataGridView` + `Add / Update / Remove / Clear` em `EUR €`) adaptado para inventário doméstico/mobília e faturas com IVA.
   * **`EDUCAÇÃO`:** Tracking do curso de datilografia e apontamentos estruturados (estilo árvore de capítulos).
8. **Heraclitus Lock Screen & WebView AI Synthesis:** Ecrã de bloqueio filosófico (integrado com `StargateAuthMethod` e `HydraLanguageService`) e pesquisa generativa local na *Keelix Omnibox*.

### Fase 3: Ecossistema Python (`SessionManager.py` — *Captain's Log*)
9. **Separar `HydraLauncher` vs. `SessionManager.py`:** Implementar o `SessionManager.py` como diário de bordo de repositórios e agenda diária com suporte a adendas cronológicas (**`Captain's Log, Supplemental`** — ligadas à tabela `SupplementaryLogs`).


---
> **Última Atualização:** `26 de novembro de 2026` (`21:09 WET` | `2720 Amadora, Portugal`) — **Checkpoint `v0.0.2-shell` consolidado e sincronizado no Git.**


# HYDRA OS 777 // ROADMAP & ARCHITECTURAL MANIFEST
> **Sovereign Local-First Desktop Shell** | `.NET Framework 4.8 (WinForms)` + `SQLite` + `Python Ecosystem`  
> **Host Profile:** `carlo@Home` (`2720 Amadora, Portugal` | `CultureInfo: pt-PT` | `Currency: EUR €` | `UTF-8`)

---

## 1. VISÃO & CONCEITOS NUCLEARES DA APLICAÇÃO
* **Identidade Visual (`HydraOS // Pure Obsidian`):**
  * Fundo abissal preto puro (`#000000`) de ponta a ponta (perspetiva zenital de poço profundo, conforto visual máximo), com divisórias ultra-finas em azul-ciano (`rgb(95, 195, 225)`) e zero caixas quadradas pesadas.
  * Suporte para temas alternativos como *user choices* (`Emerald Kernel`, `Git Bash MINGW64`, `Solar Daylight`, `Power Saver`) e *override* manual de energia/efeitos (`PowerSaver` / `Balanced` / `HighPerf` + `Effects ON/OFF`).
* **Arquitetura Local-First & Cofre Soberano (`_data/` → `data/`):**
  * Zero dependência obrigatória de cloud; primeiro arranque clona `_data/` para `data/` e inicializa `host.json` + `sistema.sqlite`.
  * Persistência dual: `RAM` durante a sessão ativa e consolidação para `ROM` (`data/logs/YYYYMMDD_session.json` + SQLite) no encerramento/consolidação.
* **Identidade, Voz & Linguagem (`Keelix`, `HydraVoice`, `HydraLanguage` & `OsirisMoodCycler`):**
  * **`HydraVoiceService` (Referência Jor-El / Scout Ship):** Saudação por voz na autenticação (*"User authenticated. Welcome back, Carlo."*) e alertas empáticos.
  * **`HydraLanguageService` (Visor Predator / Pictoglifos Keelix):** Escreve primeiro nos pictoglifos próprios de Hydra/Keelix e decodifica caractere a caractere para `pt-PT` (na narrativa de boot e nos cabeçalhos do shell).
  * **`StargateAuthMethod`:** Autenticação modular por sequência de *chevrons*/glifos com hash SHA-256 no `sistema.sqlite` e `KittScannerBar`.
  * **`OsirisMoodCycler`:** Alterna estados de sessão (`FOCO_SERENO`, `EMPREITADA_ATIVA`, `VIGILIA_NOTURNA`, `MANHA_CLARA`), adaptando saudações, boletim meteorológico irónico (*Repórter Estrábico*) e curadoria multimédia local.
  * **`StressDetector` (Taskbar `MenuStrip`):** Se o utilizador abrir **mais de 4 tarefas/interfaces em simultâneo**, agrupa automaticamente em `⊞ GROUPED [N]` e ativa a pausa empática (*"Roma e Pavia não se fizeram num dia — o passado já foi!"*).
  * **`Keelix Live Search`:** Barra de pesquisa na taskbar inferior com busca instantânea em tempo real (`TextChanged`) no Códice, expressões filosóficas (*Heraclitus*, *D. H. Lawrence*) e registos das bases de dados.
  * **Telemetria Conky Aureola:** Monitorização ao vivo de `CPU`, `RAM (16 GB)`, `Uptime`, núcleos e armazenamento real (`C: Home`, `D: Backup`, `E: Office`, `G: Development` + drives virtuais `OneDrive`, `MEGA`, `Dropbox`, `Google Drive`).

---

## 2. O QUE JÁ ESTÁ CONCLUÍDO & COMPILADO (`v0.0.2-shell`)
- [x] **Booter (`Form1.cs`):** Ecrã de arranque minimalista em preto puro com símbolo orbital SVG, verificação de integridade (`_data` → `data`), sincronização inicial SQLite (`aplicacao` + `host`), voz de autenticação Jor-El e transição direta para o novo `Desktop.cs`.
- [x] **Driver `OsirisMoodCycler.cs` (`Hydra.Kernel`):** Ciclos de humor, citações filosóficas (*Heraclitus*, *D. H. Lawrence*), boletim *Repórter Estrábico* e curadoria multimédia.
- [x] **Driver `HydraLanguageService.cs` (`Hydra.Kernel`):** Alfabeto pictoglífico próprio de Hydra/Keelix com animação de descodificação progressiva para `pt-PT` (estilo visor *Predator*) integrada no `TerminalControl.cs` (narrativa de boot) e no `Desktop.cs`.
- [x] **Shell Principal (`Desktop.cs` — `HydraOS // Pure Obsidian`):**
  - [x] `MenuStrip` superior estilo XFCE (`Hydra`, `View`, `Tools`, `Help`) + relógio `pt-PT` com `MonthCalendar` popup + botões rápidos (`—`, `🔒`, `⏻`).
  - [x] `Sidebar` esquerda com símbolo orbital vetorial (`HYDRA PROJECTS`), perfil do utilizador (`carlo // ROLE: [SU]`) e navegação dos **6 Domínios Pivot** (`SISTEMA`, `SAÚDE`, `FINANÇAS`, `HABITAÇÃO`, `ALIMENTAÇÃO`, `EDUCAÇÃO`).
  - [x] `Top Hero` com título, `Mood` ativo, boletim meteorológico local e botões de *override* (`Mode: HighPerf` e `Effects: ON`).
  - [x] `Aureola Telemetry` à direita com barras ao vivo de `CPU`, `RAM`, `Uptime` e leitura real das unidades físicas (`OPTIMAL`, `ACCEPTABLE`, `WARNING`, `CRITICAL`).
  - [x] `Terminal Dock` estilo Git Bash (`carlo@Home HYDRA64 ~/core $`) com comandos CLI funcionais (`help`, `status`, `clear`, `logout`, `reboot`, `poweroff`).
  - [x] `Taskbar MenuStrip` inferior com agrupamento inteligente (`> 4 tasks`) e `Live Search` enquanto digita (`TextChanged`).
- [x] **Esquema SQLite KISS Definido (`Entradas` + `SupplementaryLogs`):** Estrutura pronta com `IndexID`, `OwnerID`, `EntidadeID`, `Total` calculado (`Qtd * ValorUnitario` em `EUR €`) e adendas cronológicas imutáveis (`SupplementaryLogs`).

---

## 3. ORDEM DE TRABALHOS — PRÓXIMOS PASSOS (POR FAZER)

### Fase 1: Segurança, Caminhos & Núcleo de Dados
1. **`StargateAuthMethod` (`Hydra.Kernel/StargateAuthService.cs`):** Autenticação modular por sequência de *chevrons*/glifos (partilhados com `HydraLanguageService.StargateChevrons`) com hash SHA-256 no `sistema.sqlite`, `KittScannerBar` e integração no login/`Lock Screen`.
2. **Caminhos Reais (`Environment.SpecialFolder`) & Cultura (`CultureInfo`):**
   * Enriquecer `host.json` e a tabela `host` em `_data/sistema.sqlite` com `MyMusic`, `MyVideos`, `MyDocuments`, `Desktop` e formatação regional `pt-PT` (`EUR €`, `+351`, `UTF-8`, IP local).
   * Atualizar o `switch / case` da narrativa de Boot no `Form1` para anunciar estas pastas e unidades montadas (`C:`, `D:`, `E:`, `G:`).
3. **Persistência de Preferências (`defaults.cfg` + `user_default.json`):** Guardar o tema escolhido e os *overrides* (`Mode` e `Effects`) no disco.

### Fase 2: Módulos Funcionais (`UserControl`s no `_pnlWorkspaceOutlet`)
4. **Logo Oficial `hydra-logo.svg`:** Renderizar o ficheiro vetorial exato `hydra-logo.svg` no canto superior ou inferior esquerdo.
5. **Mini-Reprodutor Empático & Tips (`Estado de Repouso`):** Ligar às pastas locais (`~/OneDrive/Videos` e `MyMusic`) para tocar faixas locais (*Repórter Estrábico*, *Jorge Palma*, *Vinicius & Toquinho*, sons de boot) consoante o `Mood` do `OsirisMoodCycler`.
6. **Domínios Pessoais & Templates (CRUD KISS `Entradas` + `SupplementaryLogs` em `EUR €`):**
   * **`SAÚDE`:** Registo do processo de odontologia (ida ao Centro de Saúde para renovação do **Cheque-Dentista SNS**, higienização, extrações e moldes de prótese).
   * **`FINANÇAS` & `INVENTORY MANAGEMENT SYSTEM`:** Módulo CRUD limpo (`DataGridView` + `Add / Update / Remove / Clear` em `EUR €`) adaptado para inventário doméstico/mobília e faturas com IVA.
   * **`EDUCAÇÃO`:** Tracking do curso de datilografia e apontamentos estruturados (estilo árvore de capítulos).
7. **Heraclitus Lock Screen & WebView AI Synthesis:** Ecrã de bloqueio filosófico (integrado com `StargateAuthMethod` e `HydraLanguageService`) e pesquisa generativa local na *Keelix Omnibox*.

### Fase 3: Ecossistema Python (`SessionManager.py` — *Captain's Log*)
8. **Separar `HydraLauncher` vs. `SessionManager.py`:** Implementar o `SessionManager.py` como diário de bordo de repositórios e agenda diária com suporte a adendas cronológicas (**`Captain's Log, Supplemental`** — ligadas à tabela `SupplementaryLogs`).

---
> **Última Atualização:** `26 de novembro de 2026` (`21:09 WET` | `2720 Amadora, Portugal`) — **Checkpoint `v0.0.2-shell` consolidado e sincronizado no Git.**


# HYDRA OS 777 // ROADMAP & ARCHITECTURAL MANIFEST
> **Sovereign Local-First Desktop Shell** | `.NET Framework 4.8 (WinForms)` + `SQLite` + `Python Ecosystem`  
> **Host Profile:** `carlo@Home` (`2720 Amadora, Portugal` | `CultureInfo: pt-PT` | `Currency: EUR €` | `UTF-8`)

---

## 1. VISÃO & CONCEITOS NUCLEARES DA APLICAÇÃO
* **Essência Orgânica & Cinematográfica (*Captain's Log*):**
  * Não é um ERP empresarial frio; é uma **agenda orgânica e diário cinematográfico** (*Captain's Log*, humor estilo *Courage, o Cão Covarde*) desenhado para ligar eventos aparentemente desconexos da vida real (saúde, finanças, rotinas, ocorrências e evolução pessoal) através do **`codice`** e do **`indice`**.
* **Identidade Visual (`HydraOS // Pure Obsidian`):**
  * Fundo abissal preto puro (`#000000`) de ponta a ponta (perspetiva zenital de poço profundo, conforto visual máximo), com divisórias ultra-finas em azul-ciano (`rgb(95, 195, 225)`) e zero caixas quadradas pesadas.
  * Suporte para temas alternativos como *user choices* (`Emerald Kernel`, `Git Bash MINGW64`, `Solar Daylight`, `Power Saver`) e *override* manual de energia/efeitos (`PowerSaver` / `Balanced` / `HighPerf` + `Effects ON/OFF`).
  * **Feedback Visual (`KittScannerBar` & `Notify Services`):** Barra de varrimento cinemática estilo K.I.T.T. e notificações empáticas não intrusivas.
* **Arquitetura Local-First & Cofre Soberano (`_data/` → `data/`):**
  * Zero dependência obrigatória de cloud; primeiro arranque clona `_data/` para `data/` e inicializa `host.json` + `sistema.sqlite`.
  * Persistência dual: `RAM` durante a sessão ativa e consolidação para `ROM` (`data/logs/YYYYMMDD_session.json` + SQLite) no encerramento/consolidação.
* **Filosofia & Inteligência Empática (`Keelix` & `OsirisMoodCycler`):**
  * **`OsirisMoodCycler.cs` (`Hydra.Kernel`):** Alterna estados de sessão (`FOCO_SERENO`, `EMPREITADA_ATIVA`, `VIGILIA_NOTURNA`, `MANHA_CLARA`), adaptando saudações, boletim meteorológico irónico (*Repórter Estrábico*), citações filosóficas (*Heraclitus*, *D. H. Lawrence*) e curadoria multimédia local.
  * **`StressDetector` (Taskbar `MenuStrip`):** Se o utilizador abrir **mais de 4 tarefas/interfaces em simultâneo**, agrupa automaticamente em `⊞ GROUPED [N]` e ativa a pausa empática (*"Roma e Pavia não se fizeram num dia — o passado já foi!"*).
  * **`Keelix Live Search`:** Barra de pesquisa na taskbar inferior com busca instantânea em tempo real (`TextChanged`) no Códice, expressões filosóficas e registos das bases de dados.
  * **Telemetria Conky Aureola:** Monitorização ao vivo de `CPU`, `RAM (16 GB)`, `Uptime`, núcleos e armazenamento real (`C: Home`, `D: Backup`, `E: Office`, `G: Development` + drives virtuais `OneDrive`, `MEGA`, `Dropbox`, `Google Drive`).

---

## 2. O QUE JÁ ESTÁ CONCLUÍDO & VALIDADO (`v0.0.2-core-data`)
- [x] **Booter (`Form1.cs`):** Ecrã de arranque minimalista em preto puro com símbolo orbital SVG, verificação de integridade (`_data` → `data`), sincronização inicial SQLite (`aplicacao` + `host`) e desafio de login.
- [x] **Shell Principal (`Desktop.cs` — `HydraOS // Pure Obsidian`):**
  - [x] `MenuStrip` superior estilo XFCE (`Hydra`, `View`, `Tools`, `Help`) + relógio `pt-PT` com `MonthCalendar` popup + botões rápidos (`—`, `🔒`, `⏻`).
  - [x] `Sidebar` esquerda com símbolo orbital vetorial (`HYDRA PROJECTS`), perfil do utilizador (`carlo // ROLE: [SU]`) e navegação dos **6 Domínios Pivot** (`SISTEMA`, `SAÚDE`, `FINANÇAS`, `HABITAÇÃO`, `ALIMENTAÇÃO`, `EDUCAÇÃO`).
  - [x] `Top Hero` com título, `Mood` ativo, boletim meteorológico local e botões de *override* (`Mode: HighPerf` e `Effects: ON`).
  - [x] `Aureola Telemetry` à direita com barras ao vivo de `CPU`, `RAM`, `Uptime` e leitura real das unidades físicas (`OPTIMAL`, `ACCEPTABLE`, `WARNING`, `CRITICAL`).
  - [x] `Terminal Dock` estilo Git Bash (`carlo@Home HYDRA64 ~/core $`) com comandos CLI funcionais (`help`, `status`, `clear`, `logout`, `reboot`, `poweroff`).
  - [x] `Taskbar MenuStrip` inferior com agrupamento inteligente (`> 4 tasks`) e `Live Search` enquanto digita (`TextChanged`).
- [x] **Base de Dados Soberana (`_data/sistema.sqlite`) & Dossiês Reais:**
  - [x] **Motor `codice` & `indice`:** Siglas e caminhos reais mapeados (`PROC -> Sistema`, `USR -> Sistema\Utilizadores`, `ENT -> Sistema\Entidades`, `FAT -> Sistema\Utilizadores\USR-001\Faturas`, `LOG -> Sistema\Utilizadores\USR-001\Diario`).
  - [x] **Perfil do Utilizador (`USR-001`):** Registo em `utilizadores`, fotografia `portador_avatar.jpg`, dossiê `Sistema\Utilizadores\USR-001\Perfil` e molde visual `USR-001.xlsx` / `USR-001.pdf` validados.
  - [x] **Captain's Log (`o_meu_dia`):** Tabela criada no SQLite e populada com a primeira entrada orgânica (`2026-11-28`), pronta para adendas cronológicas (`Supplemental`).
  - [x] **Arquivo Digital de Faturas:** Lotes digitalizados em `Sistema\Utilizadores\USR-001\Faturas` e estrutura de **Conta Corrente (`Saldo Transitado`)** definida sem burocracia corporativa.

---

## 3. ORDEM DE TRABALHOS — PRÓXIMOS PASSOS (POR FAZER)

### Fase 1: Arrumar a Casa & Ligar o Núcleo C# (`Hydra.Kernel` + UI)
1. **Conectar `Form1.cs` ao Novo `Desktop.cs`:** Garantir que o login no `Form1` abre o novo `Desktop` (`HydraOS // Pure Obsidian`) em vez do antigo `DesktopControl`, abrindo o formulário de preenchimento/edição de perfil (`USR-001`) sempre que faltarem dados do utilizador e gerando a ficha Excel/PDF automaticamente.
2. **Driver `OsirisMoodCycler.cs` & `KittScannerBar` (`Hydra.Kernel`):** Extrair a lógica de ciclos de humor, citações filosóficas (*Heraclitus*, *D. H. Lawrence*), seleção de faixas, `KittScannerBar` e `Notify Services` para classes dedicadas em `Hydra.Kernel`.
3. **Caminhos Reais (`Environment.SpecialFolder`) & Cultura (`CultureInfo`):**
   * Enriquecer `host.json` e a tabela `host` em `_data/sistema.sqlite` com `MyMusic`, `MyVideos`, `MyDocuments`, `Desktop` e formatação regional `pt-PT` (`EUR €`, `+351`, `UTF-8`, IP local).
   * Atualizar o `switch / case` da narrativa de Boot no `Form1` para anunciar estas pastas e unidades montadas (`C:`, `D:`, `E:`, `G:`).
4. **Persistência de Preferências (`defaults.cfg` + `user_default.json`):** Guardar o tema escolhido e os *overrides* (`Mode` e `Effects`) no disco.

### Fase 2: Módulos Funcionais (`UserControl`s no `_pnlWorkspaceOutlet`)
5. **Módulo `Captain's Log` (`OmeuDiaView.cs`) & `SupplementaryLogs`:**
   * Interface orgânica ligada à tabela `o_meu_dia` para lançar entradas diárias e acrescentar adendas cronológicas (**`Captain's Log, Supplemental`** — estilo comentários à margem sem alterar o registo original), ligadas ao `codice` e `indice`.
6. **Logo Oficial `hydra-logo.svg`:** Renderizar o ficheiro vetorial exato `hydra-logo.svg` no canto superior ou inferior esquerdo.
7. **Mini-Reprodutor Empático & Tips (`Estado de Repouso`):** Ligar às pastas locais (`~/OneDrive/Videos` e `MyMusic`) para tocar faixas locais (*Repórter Estrábico*, *Jorge Palma*, *Vinicius & Toquinho*, sons de boot) consoante o `Mood` do `OsirisMoodCycler`.
8. **Domínios Pessoais (KISS — Sem Burocracia):**
   * **`FINANÇAS` (Conta Corrente & Saldo Transitado):** Módulo CRUD limpo (`DataGridView` em `EUR €`) com cálculo automático de **Saldo Transitado** (receitas, despesas e lista de compras pendentes) ligado aos PDFs digitalizados em `Faturas`.
   * **`SAÚDE`:** Registo clínico (`USR-001`) e processo de odontologia (renovação do **Cheque-Dentista SNS**, higienização, extrações e moldes de prótese).
   * **`EDUCAÇÃO`:** Tracking do curso de datilografia e apontamentos estruturados (estilo árvore de capítulos).
9. **Heraclitus Lock Screen & WebView AI Synthesis:** Ecrã de bloqueio filosófico e integração de pesquisa generativa local na *Keelix Omnibox*.

### Fase 3: Ecossistema Python (`SessionManager.py` — *Captain's Log CLI*)
10. **Separar `HydraLauncher` vs. `SessionManager.py`:** Implementar o `SessionManager.py` como diário de bordo de repositórios e agenda diária com suporte a adendas cronológicas (`Captain's Log, Supplemental`) sincronizadas com a tabela `o_meu_dia` no `sistema.sqlite`.
### Fase 1: Arrumar a Casa & Ligar o Núcleo C# (`Hydra.Kernel` + UI) — [CONCLUÍDA]
- [x] **1. Conectar `Form1.cs` ao Novo `Desktop.cs`:** Transição pós-login (`MountDesktopView`) ligada diretamente ao novo `Desktop` (`HydraOS // Pure Obsidian`) com preservação do `_authenticatedUser` e limpeza de referências antigas (`DesktopControl`).
- [x] **2. Drivers `OsirisMoodCycler.cs`, `HydraNotifyService.cs` & `KittScannerBar.cs`:** Classes de ciclos de humor (`MANHA_CLARA`, `FOCO_SERENO`, `EMPREITADA_ATIVA`, `VIGILIA_NOTURNA`), notificações empáticas não intrusivas e barra de varrimento cinemática criadas e compiladas.
- [x] **3. Caminhos Reais (`Environment.SpecialFolder`), Cultura (`pt-PT`) & Proteção de Dados:**
  - [x] `HostDriverService.cs` atualizado com montagem automática de `MyDocuments`, `MyMusic`, `MyVideos` e `Desktop`, deteção de IP local, unidades montadas (`C:`, `D:`, `G:`, `H:`), cultura `pt-PT` (`EUR (€)`, `+351`, `UTF-8`) e proteção absoluta para nunca sobrescrever `data/sistema.sqlite` vivo.
  - [x] `IntegrityService.cs` blindado para validar `_data` vs. `data` sem falsos alarmes (`Integrity OK: 3 core files verified`).
- [x] **4. Configuração Base (`defaults.cfg` & `host.json`):** Estrutura regional `pt-PT` e preferências padrão (`Pure Obsidian`, `HighPerf`, `Effects ON`) definidas em `_data/defaults.cfg` e sincronizadas com `data/sistema.sqlite` (`aplicacao` + `host`).

# HYDRA OS 777 // ROADMAP & ARCHITECTURAL MANIFEST
> **Sovereign Local-First Desktop Shell** | `.NET Framework 4.8 (WinForms)` + `SQLite` + `Python Ecosystem`  
> **Host Profile:** `carlo@Home` (`2720 Amadora, Portugal` | `CultureInfo: pt-PT` | `Currency: EUR €` | `UTF-8`)

---

## 1. VISÃO & CONCEITOS NUCLEARES DA APLICAÇÃO
* **Essência Orgânica & Cinematográfica (*Captain's Log*):**
  * Não é um ERP empresarial frio; é uma **agenda orgânica e diário cinematográfico** (*Captain's Log*, humor estilo *Courage, o Cão Covarde* e *Restaurante "O Beiças"*) desenhado para ligar eventos aparentemente desconexos da vida real (saúde, finanças, despensa, rotinas e ocorrências) através do **`codice`** e do **`indice`**.
* **Identidade Visual (`HydraOS // Pure Obsidian`):**
  * Fundo abissal preto puro (`#000000`) de ponta a ponta (perspetiva zenital de poço profundo, conforto visual máximo), com divisórias ultra-finas em azul-ciano (`rgb(95, 195, 225)`), barra de varrimento **`KittScannerBar`** e zero caixas quadradas pesadas.
  * Suporte para temas alternativos como *user choices* (`Emerald Kernel`, `Git Bash MINGW64`, `Solar Daylight`, `Power Saver`) e *override* manual de energia/efeitos (`PowerSaver` / `Balanced` / `HighPerf` + `Effects ON/OFF`) persistidos em `data/defaults.cfg`.
* **Arquitetura Local-First & Cofre Soberano (`_data/` → `data/`):**
  * Zero dependência obrigatória de cloud; `_data/` guarda os moldes limpos e `data/` guarda os dados vivos e `logs/` (ignorados no `.gitignore`).
  * **Backup Atómico Soberano (`HydraStorageAndBackupDriver`):** Cópia a quente do SQLite (`BackupDatabase`), configurações e logs para `D:\HydraBackups\`, além de inspeção de drives (`[MASTER]`, `[CORE]`, `[EXT]`) e consulta de *Volume Shadow Copies (VSS)*.
* **Enigma Estelar (`StargateChevronAuth`):**
  * Autenticação inspirada no Stargate com **9 Chevrons** (passphrase de 9 caracteres estilo *Norton Random Password Generator*) + **Ponto de Origem (10.º símbolo)** triangulando velocidade da luz (`c`), estrelas âncora, IP local, Hostname e hash SHA-256.
* **Filosofia & Inteligência Empática (`Keelix`, `OsirisMoodCycler` & `HydraNotifyService`):**
  * **`OsirisMoodCycler`:** Alterna estados de sessão (`FOCO_SERENO`, `EMPREITADA_ATIVA`, `VIGILIA_NOTURNA`, `MANHA_CLARA`), adaptando saudações, boletim meteorológico irónico (*Repórter Estrábico*), citações filosóficas (*Heraclitus*, *D. H. Lawrence*) e curadoria multimédia local (`MediaCuratorDriver`).
  * **`PantryKeelixDriver` (Despensa & Lista de Reposição):** Escolhe receitas do livro culinário, cruza ingredientes + fator de desperdício/quebra com o stock da despensa e gera a **Lista de Compras** e rota sugerida.
  * **`StressDetector` & `HydraNotifyService`:** Agrupa tarefas quando há > 4 interfaces abertas (`⊞ GROUPED [N]`) e exibe *toasts* empáticos não intrusivos sem bloquear o fluxo.

---

## 2. O QUE JÁ ESTÁ CONCLUÍDO & COMPILADO (`v0.0.3-drivers-and-captains-log`)
- [x] **Booter & Enigma Estelar (`Form1.cs` + `StargateChevronAuth.cs`):**
  - [x] Arranque 100% verde (`[OK] Integrity OK: 3 core files verified`), montagem de `SpecialFolders` (`Documents`, `Music`, `Videos`, `Desktop`), cultura `pt-PT` (`EUR €`, `+351`, `UTF-8`, IP local) e proteção contra sobrescrita de `data/sistema.sqlite`.
  - [x] Sequência Stargate de 9 Chevrons + Ponto de Origem no login e transição instantânea para o `Desktop` sem piscar o fundo.
- [x] **Núcleo de Drivers (`Hydra.Kernel`):**
  - [x] `HostDriverService.cs` & `IntegrityService.cs`
  - [x] `OsirisMoodCycler.cs` & `HydraNotifyService.cs`
  - [x] `PreferenceDriverService.cs` (gravação/leitura persistente em `data/defaults.cfg`)
  - [x] `MediaCuratorDriver.cs` (leitura de `MyMusic`, `MyVideos` e `OneDrive\Videos` por humor)
  - [x] `PantryKeelixDriver.cs` (receitas, fator de desperdício/quebra, stock vs. lista de reposição)
  - [x] `HydraStorageAndBackupDriver.cs` (deteção `C: [MASTER]`, `[CORE]`, `[EXT]` hot-plug, consulta `VSS` e backup atómico SQLite para `D:\HydraBackups`)
- [x] **Shell Principal (`Desktop.cs` — `HydraOS // Pure Obsidian`):**
  - [x] `MenuStrip` superior XFCE + `KittScannerBar` animado + `OsirisMoodCycler` clicável + `ShowEmpathyToast`.
  - [x] `Aureola Telemetry` com leitura ao vivo de `CPU`, `RAM`, `Uptime` e drives hierarquizadas (`[MASTER]`, `[CORE]`, `[EXT]`).
  - [x] `Terminal Dock` com comandos CLI ativos: `help`, `status`, `drives`, `vss`, `backup`, `log`, `clear`, `logout`, `reboot`, `poweroff`.
- [x] **Primeiro Módulo Funcional (`OmeuDiaView.cs` — *Captain's Log*):**
  - [x] Interface *Pure Obsidian* montada no `_pnlWorkspaceOutlet` ligada à tabela `o_meu_dia` (`CODICE: LOG`), com suporte a adendas cronológicas imutáveis (**`Captain's Log, Supplemental`**).
- [x] **Higiene do Repositório (`.gitignore`):**
  - [x] `_data/` e `_docs/` versionados como moldes limpos; `data/` vivo e temporários `.sqbpro` / `-journal` ignorados.

---

## 3. ORDEM DE TRABALHOS — PRÓXIMOS PASSOS (FASE 2 & 3)

### Fase 2: Módulos Funcionais & Tweaks de Polimento (`_pnlWorkspaceOutlet`)
1. **Tweaks Rápidos de UI & Segurança:**
   * Ajustar margem vertical do `ShowEmpathyToast` para nunca sobrepor a mensagem de boas-vindas no arranque.
   * Aplicar validação de **9 caracteres (9 Chevrons)** na passphrase do login (estilo *Norton Random Password Generator*) e abrir o formulário de preenchimento de perfil `USR-001` no primeiro acesso quando faltarem dados.
   * Ligar os 6 botões da Sidebar (`SISTEMA`, `SAÚDE`, `FINANÇAS`, `HABITAÇÃO`, `ALIMENTAÇÃO`, `EDUCAÇÃO`) para montarem diretamente as respetivas views no `_pnlWorkspaceOutlet`.
2. **Logo Oficial `hydra-logo.svg` & Mini-Reprodutor Empático:**
   * Renderizar o vetor exato `hydra-logo.svg` e ligar o `MediaCuratorDriver` para tocar faixas locais (*Repórter Estrábico*, *Jorge Palma*, *Vinicius & Toquinho*) conforme o `Mood`.
3. **Domínios Pessoais (KISS & Orgânicos):**
   * **`ALIMENTAÇÃO` (`PantryKeelixView.cs`):** Ligar o `PantryKeelixDriver` à tabela `despensa_stock` e às fichas técnicas (custo por dose + desperdício/quebra) para gerar listas de reposição e rotas.
   * **`FINANÇAS` (Conta Corrente & Saldo Transitado):** Módulo CRUD em `EUR €` com cálculo automático de **Saldo Transitado** e ligação aos PDFs digitalizados em `Faturas`.
   * **`SAÚDE`:** Registo clínico (`USR-001`) e processo de odontologia (**Cheque-Dentista SNS**, higienização, extrações e moldes).
   * **`EDUCAÇÃO`:** Árvore de capítulos estruturada (inspirada no dossiê *Restaurante "O Beiças"*) + tracking de datilografia.
4. **Heraclitus Lock Screen & WebView AI Synthesis (`Frontend/`):**
   * Ecrã de bloqueio filosófico e integração do portal web *Pure Obsidian* (`index.html` + `scss` + `terminal.js`).

### Fase 3: Ecossistema Python (`SessionManager.py` — *Captain's Log CLI*)
5. **Exportador & Diário CLI (`captains_log_to_md.py` / `SessionManager.py`):**
   * Sincronizar logs JSON de sessão e a tabela `o_meu_dia` do `data/sistema.sqlite` para ficheiros Markdown em `_docs/captains_log/` sem precisar de abrir a app C#.
### Fase 1: Núcleo, Áudio & Higiene — [CONCLUÍDA]
- [x] Booter (`Form1.cs`) + Enigma Estelar (`StargateChevronAuth` 9 Chevrons) + Áudio encadeado (`we_are_connected.mp3` + `cylon_command.mp3`)
- [x] Drivers puros em `Hydra.Kernel` (`HostDriver`, `Integrity`, `OsirisMoodCycler`, `MediaCurator`, `PreferenceDriver`, `PantryKeelix`, `HydraStorageAndBackup`, `HydraNotify`)
- [x] Shell `Pure Obsidian` (`Desktop.cs`), `KittScannerBar`, telemetria de drives `[MASTER] / [CORE] / [EXT]` e comandos CLI (`drives`, `vss`, `backup`, `log`)
- [x] Módulo `OmeuDiaView.cs` (*Captain's Log* + adendas cronológicas `Supplemental`)

### Fase 2: Workspace, Domínios & Limpeza
- [x] Limpeza do repositório (`.gitignore`, remoção de `.sqbpro` e ficheiros órfãos do `.csproj`)
- [ ] Ligar os 6 botões da Sidebar (`SISTEMA`, `SAÚDE`, `FINANÇAS`, `HABITAÇÃO`, `ALIMENTAÇÃO`, `EDUCAÇÃO`) no `Desktop.cs`
- [ ] **`ALIMENTAÇÃO` (`PantryKeelixView.cs`):** CRUD limpo inspirado no tutorial *Marco Man* (`DataGridView` + Adicionar/Atualizar/Remover/Limpar) adaptado a Despensa, Fichas Técnicas (*O Beiças*), margem de desperdício/quebra e Lista de Reposição Keelix
- [ ] **`FINANÇAS`:** Conta corrente em `EUR €` com cálculo automático de Saldo Transitado e anexo de faturas
- [ ] **`SAÚDE` & `EDUCAÇÃO`:** Processo Odontologia SNS (`Cheque-Dentista`) + Árvore de capítulos e datilografia
- [ ] **Heraclitus LockScreen & WebView Portal:** Ecrã de bloqueio filosófico e integração do frontend web


# HYDRA OS 777 // ROADMAP & ARCHITECTURAL MANIFEST
> **Sovereign Local-First Desktop Shell** | `.NET Framework 4.8 (WinForms)` + `SQLite` + `Python Ecosystem`  
> **Host Profile:** `carlo@Home` (`2720 Amadora, Portugal` | `CultureInfo: pt-PT` | `Currency: EUR €` | `UTF-8`)

---

## 1. VISÃO & CONCEITOS NUCLEARES DA APLICAÇÃO
* **Identidade Visual (`HydraOS // Pure Obsidian`):**
  * Fundo abissal preto puro (`#000000` / `rgb(10, 12, 16)`) de ponta a ponta (perspetiva zenital de poço profundo, conforto visual máximo), com divisórias ultra-finas em azul-ciano (`rgb(95, 195, 225)`) e zero caixas quadradas pesadas.
  * Suporte para temas alternativos como *user choices* (`Emerald Kernel`, `Git Bash MINGW64`, `Solar Daylight`, `Power Saver`) e *override* manual de energia/efeitos (`PowerSaver` / `Balanced` / `HighPerf` + `Effects ON/OFF`).
* **Arquitetura Local-First & Cofre Soberano (`_data/` → `data/`):**
  * Zero dependência obrigatória de cloud; primeiro arranque clona `_data/` para `data/` e inicializa `host.json` + `sistema.sqlite`.
  * Persistência dual: `RAM` durante a sessão ativa e consolidação para `ROM` (`data/logs/YYYYMMDD_session.json`, JSONs por domínio e SQLite).
* **Filosofia & Inteligência Empática (`Keelix` & `OsirisMoodCycler`):**
  * **`OsirisMoodCycler`:** Alterna estados de sessão (`FOCO_SERENO`, `EMPREITADA_ATIVA`, `VIGILIA_NOTURNA`, `MANHA_CLARA`), adaptando saudações, boletim meteorológico irónico (*Repórter Estrábico*) e curadoria multimédia local (`data/moods.json`).
  * **`KittScannerBar` & `HydraNotifyService`:** Barra de escuta/atividade KITT e notificações toast não intrusivas com pausa empática (*"Roma e Pavia não se fizeram num dia — o passado já foi!"*).
  * **`StressDetector` (Taskbar `MenuStrip`):** Se abrir **mais de 4 tarefas/interfaces em simultâneo**, agrupa automaticamente em `⊞ GROUPED [N]` e ativa a pausa empática.
  * **`Keelix Live Search`:** Barra de pesquisa na taskbar inferior com busca instantânea em tempo real (`TextChanged`) no Códice, expressões filosóficas (*Heraclitus*, *D. H. Lawrence*) e registos.
  * **Telemetria Conky Aureola:** Monitorização ao vivo de `CPU`, `RAM (16 GB)`, `Uptime`, núcleos e armazenamento real (`C: [MASTER]`, `D: [CORE]`, `H: [CORE]`, `G: [EXT]`).

---

## 2. O QUE JÁ ESTÁ CONCLUÍDO & COMPILADO (`v0.1.0-domains`)
- [x] **Booter (`Form1.cs`):**
  - [x] Ecrã de arranque Stargate (9 Chevrons) em preto puro, verificação de integridade (`_data/` → `data/` + auto-reparação de `assets/moods/`), sincronização SQLite (`aplicacao` + `host`), áudio encadeado (`we_are_connected.mp3` + `cylon_command.mp3`) e transição direta para `Desktop.cs`.
- [x] **Núcleo (`Hydra.Kernel`):**
  - [x] `OsirisMoodCycler.cs`, `MediaCuratorDriver.cs`, `HostDriverService.cs` (com `RepoRoot` + `CultureInfo pt-PT`), `PreferenceDriverService.cs`, `HydraStorageAndBackupDriver.cs`, `IntegrityService.cs` e `EventHorizonService.cs`.
- [x] **Shell Principal (`Desktop.cs` — `HydraOS // Pure Obsidian`):**
  - [x] `MenuStrip` superior estilo XFCE (`Hydra`, `View`, `Tools`, `Help`) + relógio `pt-PT` com `MonthCalendar` popup e **Tickets Agendados (`DayTicketHelper.cs`)** com destaque automático a **negrito (`BoldedDates`)** em datas futuras.
  - [x] `Sidebar` esquerda com símbolo orbital (`HYDRA PROJECTS`), perfil (`carlo // ROLE: [SU]`) e navegação completa dos **6 Domínios Pivot**:
    1. **`SISTEMA` (`OmeuDiaView.cs`):** Captain's Log / O Meu Dia.
    2. **`SAÚDE` (`SaudeView.cs`):** Processo clínico SNS, consultas HFF e Cheque-Dentista (`data/saude_sns.json`).
    3. **`FINANÇAS` (`FinancasView.cs`):** Conta corrente em `EUR €`, saldo transitado, balanço por categoria e anexo de talões/faturas (`data/financas_ledger.json`).
    4. **`HABITAÇÃO` (`HabitacaoView.cs`):** Inventário doméstico, utilidades e manutenção (`data/habitacao_casa.json`).
    5. **`ALIMENTAÇÃO` (`PantryKeelixView.cs`):** CRUD da despensa + cálculo de quebra/desperdício + gerador de **Lista de Compras Keelix** (`data/lista_compras_keelix.md` + cópia automática para `Clipboard`).
    6. **`EDUCAÇÃO` (`EducacaoView.cs`):** Trilhas de estudo + **Ginásio de Datilografia** ao vivo com precisão e PPM (`data/educacao_estudo.json`).
  - [x] `Aureola Telemetry`, `Terminal Dock` estilo Git Bash (prompt único) e `Taskbar MenuStrip` inferior.
- [x] **Higiene do Repositório & Documentação:**
  - [x] Limpeza de scripts legados, organização de `_docs/` + `_docs/screenshots/`, atualização da `Project tree` no `README.md` e `CHANGELOG.md`.

---

## 3. ORDEM DE TRABALHOS — PRÓXIMOS PASSOS (POR FAZER)

### Fase 3: Personalização Visual, Múltiplos Tickets & Consolidação SQLite
1. **Avatar de Perfil (`_picUser` na Sidebar):** Carregar e renderizar foto/avatar circular personalizada do utilizador (`carlo`) com fallback vetorial limpo.
2. **Tweaks & Refinamentos de UI/UX:**
   - Suporte para **múltiplos tickets no mesmo dia** dentro do modal `DayTicketHelper.cs` (lista de tarefas do dia + adição/conclusão individual).
   - Evitar separador `[CAPTAIN-LOG]` duplicado na taskbar inferior ao alternar de volta para `SISTEMA`.
   - Atalho rápido de busca na `Keelix Live Search` pesquisando também nos JSONs dos 6 domínios e nos tickets.
3. **Sincronização & Esquema Unificado SQLite (`sistema.sqlite`):**
   - Consolidar os registos dos JSONs (`pantry_keelix`, `financas_ledger`, `saude_sns`, `habitacao_casa`, `educacao_estudo`, `tickets_agenda`) para o modelo relacional KISS em `data/sistema.sqlite`:
     - **Cabeçalho do Dossier (`Entradas`):** `EntradaID`, `IndexID`, `OwnerID / EntidadeID`, `Data`, `Assunto`, `Descrição`, `Estado`, `Qtd`, `ValorUnitario (€)`, `Total (€)`, `TipoMovimento`.
     - **Adendas Cronológicas (`SupplementaryLogs`):** `LogID`, `EntradaID`, `DataHora`, `NotaAdenda` (*Captain's Log, Supplemental* — comentários cronológicos à margem sem apagar o registo original).
4. **Mini-Reprodutor Empático & Heraclitus Lock Screen:**
   - Reprodução de faixas locais (`assets/moods/` e `~/OneDrive/Videos/Moods`) e ecrã de bloqueio filosófico (`🔒`).

