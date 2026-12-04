<!-- markdownlint-disable MD032 MD033-->
# 🔥 **hydra-core**

<div align="center">
    <a href="https://github.com">
    <img width="100%" src="assets/img/svg/hydra-logo.svg" alt="hydra-core logo">
  </a>

  <br><br>
  <a href="https://github.com/carloshmarques/hydra-core/issues">
    <img src="https://img.shields.io/github/issues/carloshmarques/hydra-core?color=0088ff&style=for-the-badge&logo=github" alt="hydra-core issues"/>
  </a>
  <a href="https://github.com/carloshmarques/hydra-core/pulls">
    <img src="https://img.shields.io/github/issues-pr/carloshmarques/hydra-core?color=0088ff&style=for-the-badge&logo=github" alt="hydra-core pull requests"/>
  </a>
  
</div>

---

## 🤔 **About the project**

**Hydra Core** is the central foundation of the Hydra architecture, built in C# (.NET). It provides a modular, decoupled core library alongside Console and Windows Forms interfaces, designed to manage environment drivers, configurations, and system workflows cleanly.

* **Core Engine (`Hydra.Core`):** Encapsulates business logic, data models, and environment drivers independently from the UI.
* **CLI Interface (`Hydra.Console`):** Lightweight command-line runner for automation, scripting, and headless execution.
* **Desktop Interface (`Hydra.WinForms`):** Windows Forms client for visual interaction and local management.

---

## ⚡ **Installation**

1. **Prerequisites:**
   * [.NET SDK](https://microsoft.com) (8.0 or newer recommended)
   * Git

2. **Clone the repository:**
   ```bash
   git clone https://github.com
   cd hydra-core
   ```

3. **Restore dependencies and build the solution:**
   ```bash
   dotnet restore src/Hydra.sln
   dotnet build src/Hydra.sln --configuration Release
   ```

---

## 🚀 **Usage**

* **Run the Console application:**
  ```bash
  dotnet run --project src/Hydra.Console
  ```

* **Run the Windows Forms application:**
  ```bash
  dotnet run --project src/Hydra.WinForms
  ```

---


## Arquitetura & Interface (`Pure Obsidian`)

![Estrutura de Documentação & Logs](_docs/diagram.svg)

### Layout Conceitual & Evolução

| Mockup Estrutural | Capturas de Ecrã (`_docs/screenshots/`) |
| :---: | :---: |
| ![Side Layout Mockup](_docs/screenshots/side-layout-mockup.svg) | *(Adiciona aqui os teus prints de `_docs/screenshots/`)* |


---
## ⚠️ **Project tree**

```text
hydra-core/
├── _data/                          # Moldes limpos (clonados para data/ no primeiro arranque)
│   ├── defaults.cfg
│   ├── host.json
│   ├── moods.json
│   ├── sistema.sqlite
│   └── sources.json
├── _docs/                          # Documentação arquitetural, mockups e evolução
│   ├── captain's-log/              # Registos JSON cronológicos das sessões
│   ├── screenshots/                # Capturas de ecrã da evolução da UI
│   ├── card-template.svg
│   ├── diagram.svg
│   ├── doc-body-example.svg
│   ├── header-example.svg
│   ├── roadmap.md
│   ├── side-layout-mockup.svg
│   └── tree.svg
├── _posts/                         # Entradas técnicas e diários em Markdown
├── assets/                         # Recursos multimédia e gráficos ativos
│   ├── img/                        # Ícones, logos SVG/PNG e animações sci-fi
│   └── moods/                      # Efeitos sonoros de arranque (we_are_connected.mp3, cylon_command.mp3)
├── scripts/                        # Utilitários Python de conversão Captain's Log
│   ├── json_to_md.py
│   └── md_to_json.py
├── src/                            # Código-fonte .NET Framework 4.8
│   ├── Hydra/                      # Shell Desktop WinForms (Pure Obsidian)
│   └── Hydra.Kernel/               # Drivers puros, telemetria, SQLite e serviços
├── .gitattributes
├── .gitignore
├── CHANGELOG.md
├── Hydra.sln
├── LICENSE
└── README.md
```

---

## 📝 **Additional notes**

* This repository is currently in early active development (`0.x.y`). Public APIs and internal structures may evolve rapidly before `1.0.0`.
* L"Local workspace folders (data/, _drafts/) are intentionally excluded from version control via `.gitignore`.

---

## ⚖️📝 **License and Changelog**

* Distributed under the **MIT License**. See **[LICENSE](LICENSE)** for more information.
* Track all notable changes in **[CHANGELOG.md](CHANGELOG.md)**.

---

<div align="center">
  Made with ❤️ by <a href="https://github.com/carloshmarques">@carloshmarques</a>
</div>
