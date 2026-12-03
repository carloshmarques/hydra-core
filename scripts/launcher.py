import re
import subprocess
from datetime import datetime
from pathlib import Path

from rich.console import Console
from rich.panel import Panel
from rich.table import Table
from rich.text import Text
from rich.prompt import Prompt
from rich import box

console = Console()

GITHUB_ROOT = Path(r"H:\Github")
HYDRA_CORE = GITHUB_ROOT / "hydra-core"
SPECIAL_REPO = GITHUB_ROOT / "carloshmarques"
ROADMAP_MD = HYDRA_CORE / "_docs" / "roadmap.md"
HYDRA_EXE = HYDRA_CORE / "src" / "Hydra" / "bin" / "Debug" / "Hydra.exe"


def get_git_status(repo_path: Path) -> tuple[str, str]:
    if not (repo_path / ".git").exists():
        return ("N/A", "[red]Não encontrado[/red]")
    try:
        branch = subprocess.check_output(
            ["git", "-C", str(repo_path), "rev-parse", "--abbrev-ref", "HEAD"],
            text=True,
            stderr=subprocess.DEVNULL,
        ).strip()
        dirty = subprocess.check_output(
            ["git", "-C", str(repo_path), "status", "--porcelain"],
            text=True,
            stderr=subprocess.DEVNULL,
        ).strip()
        state = "[yellow]Modificado[/yellow]" if dirty else "[spring_green3]Limpo[/spring_green3]"
        return (branch, state)
    except Exception:
        return ("unknown", "[dim]Sem estado git[/dim]")


def parse_roadmap_phases(md_path: Path) -> list[tuple[str, str, int, int]]:
    """Lê secções ### do roadmap.md e conta tarefas [x] vs [ ]."""
    if not md_path.exists():
        return []

    phases = []
    current_phase = None
    done_count = 0
    total_count = 0

    for line in md_path.read_text(encoding="utf-8", errors="ignore").splitlines():
        h3 = re.match(r"^###\s+(.+)", line.strip())
        if h3:
            if current_phase is not None and total_count > 0:
                phases.append((current_phase, "hydra-core", done_count, total_count))
            current_phase = h3.group(1).replace("— [CONCLUÍDA]", "").strip()
            done_count = 0
            total_count = 0
            continue

        if current_phase is not None:
            if re.match(r"^-\s+\[x\]", line.strip(), re.IGNORECASE):
                done_count += 1
                total_count += 1
            elif re.match(r"^-\s+\[\s\]", line.strip()):
                total_count += 1

    if current_phase is not None and total_count > 0:
        phases.append((current_phase, "hydra-core", done_count, total_count))

    return phases


def render_gantt_bar(pct: int, width: int = 24, color: str = "cyan") -> str:
    filled = int(round((pct / 100.0) * width))
    empty = max(0, width - filled)
    return f"[{color}]{'█' * filled}[/{color}][grey23]{'░' * empty}[/grey23] [bold]{pct:3d}%[/bold]"


def draw_dashboard():
    console.clear()
    now_str = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

    console.print(
        Panel(
            Text.assemble(
                ("❖ HYDRA OS 777 // LAUNCHER & GANTT ORCHESTRATOR\n", "bold cyan"),
                (f"Host: carlo@Home | Root: {GITHUB_ROOT} | {now_str}", "dim white"),
            ),
            border_style="cyan",
            box=box.HEAVY,
        )
    )

    # Tabela de Repositórios
    repo_tbl = Table(box=box.SIMPLE_HEAVY, border_style="grey35", expand=True)
    repo_tbl.add_column("Repositório", style="bold white", width=22)
    repo_tbl.add_column("Branch", style="magenta", width=12)
    repo_tbl.add_column("Estado Git", width=20)
    repo_tbl.add_column("Caminho", style="dim")

    for name, path in [("hydra-core", HYDRA_CORE), ("carloshmarques", SPECIAL_REPO)]:
        br, st = get_git_status(path)
        repo_tbl.add_row(name, br, st, str(path))

    console.print(repo_tbl)

    # Tabela Gantt dinâmica lida do roadmap.md
    gantt_tbl = Table(
        title="[bold cyan]GANTT DINÂMICO (LIDO DE _docs/roadmap.md)[/bold cyan]",
        box=box.ROUNDED,
        border_style="cyan",
        expand=True,
    )
    gantt_tbl.add_column("Fase / Frente de Trabalho", style="bold white", width=40)
    gantt_tbl.add_column("Tarefas", width=10)
    gantt_tbl.add_column("Estado", width=14)
    gantt_tbl.add_column("Progresso Gantt", width=32)

    phases = parse_roadmap_phases(ROADMAP_MD)
    if not phases:
        phases = [
            ("Fase 1: Núcleo & Drivers C#", "hydra-core", 10, 10),
            ("Fase 2: Workspace & Domínios", "hydra-core", 2, 6),
        ]

    for title, _, done, total in phases:
        pct = int(round((done / total) * 100))
        if pct == 100:
            st, col = "[spring_green3]CONCLUÍDO[/spring_green3]", "spring_green3"
        elif pct > 0:
            st, col = "[cyan]EM CURSO[/cyan]", "cyan"
        else:
            st, col = "[gold1]PENDENTE[/gold1]", "gold1"
        gantt_tbl.add_row(title[:38], f"{done}/{total}", st, render_gantt_bar(pct, color=col))

    # Linha extra para o Special Repo / Site
    gantt_tbl.add_row(
        "Special Repo / Site & Posts",
        "site",
        "[magenta]EM ESPERA[/magenta]",
        render_gantt_bar(45, color="magenta"),
    )

    console.print(gantt_tbl)


def main():
    while True:
        draw_dashboard()
        console.print("\n[bold cyan]Escolha o arranque:[/bold cyan]")
        console.print("  [bold][/bold] Lançar [cyan]HYDRA OS 777[/cyan] (Hydra.exe)")
        console.print("  [bold][/bold] Abrir [cyan]hydra-core[/cyan] no VS Code")
        console.print("  [bold][/bold] Abrir [magenta]carloshmarques[/magenta] (Special Repo / Site) no VS Code")
        console.print("  [bold][/bold] Abrir [yellow]Visual Studio 2022[/yellow] (Hydra.sln)")
        console.print("  [bold][/bold] Sair\n")

        op = Prompt.ask("Opção", choices=["1", "2", "3", "4", "0"], default="1")
        if op == "1":
            if HYDRA_EXE.exists():
                subprocess.Popen([str(HYDRA_EXE)], cwd=str(HYDRA_EXE.parent))
            else:
                console.print("[yellow]Compila primeiro o Hydra.sln no Visual Studio (F6).[/yellow]")
                input("Enter para continuar...")
        elif op == "2":
            subprocess.Popen(["code", str(HYDRA_CORE)], shell=True)
        elif op == "3":
            subprocess.Popen(["code", str(SPECIAL_REPO)], shell=True)
        elif op == "4":
            sln = HYDRA_CORE / "Hydra.sln"
            if sln.exists():
                os.startfile(str(sln))
        elif op == "0":
            break


if __name__ == "__main__":
    import os
    main()
