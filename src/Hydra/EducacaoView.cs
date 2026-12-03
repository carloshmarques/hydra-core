using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Hydra.Kernel;
using Newtonsoft.Json;

namespace Hydra
{
    public partial class EducacaoView : UserControl
    {
        private readonly EventHorizonService _events;
        private readonly string _storagePath;
        private readonly List<EducacaoEntry> _entries = new List<EducacaoEntry>();

        private ComboBox _cmbModulo;
        private TextBox _txtCapitulo;
        private ComboBox _cmbProgresso;
        private TextBox _txtNotas;
        private DataGridView _grid;
        private TextBox _txtTypingTarget;
        private TextBox _txtTypingInput;
        private Label _lblTypingStats;
        private DateTime _typingStartTime;
        private string _selectedId;

        public EducacaoView(EventHorizonService events = null)
        {
            _events = events;
            _storagePath = Path.Combine(new HostDriverService().ActiveDataDir, "educacao_estudo.json");

            BackColor = Color.FromArgb(10, 12, 16);
            ForeColor = Color.FromArgb(220, 228, 238);
            Font = new Font("Consolas", 9.5F, FontStyle.Regular);

            BuildLayout();
            LoadFromDisk();
            RefreshGrid();
        }

        private void BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(16),
                BackColor = Color.FromArgb(10, 12, 16)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 65F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 35F));

            var pnlForm = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 24),
                Padding = new Padding(12),
                Margin = new Padding(0, 0, 10, 10)
            };

            pnlForm.Controls.Add(new Label
            {
                Text = "DOM_EDUC // ESTUDO & PROJETOS",
                Font = new Font("Consolas", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(95, 195, 225),
                AutoSize = true,
                Location = new Point(12, 10)
            });

            int y = 40;
            AddLabel(pnlForm, "Trilha / Disciplina:", 12, y);
            _cmbModulo = new ComboBox
            {
                Location = new Point(12, y + 18),
                Width = 300,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _cmbModulo.Items.AddRange(new object[] { "C# & .NET Framework", "Python & Automação", "Web / HTML / SVG", "Datilografia & Ergonomia", "Filosofia / Leitura" });
            _cmbModulo.SelectedIndex = 0;
            pnlForm.Controls.Add(_cmbModulo);
            y += 48;

            _txtCapitulo = AddField(pnlForm, "Capítulo / Tópico:", ref y, 300);

            AddLabel(pnlForm, "Estado:", 12, y);
            _cmbProgresso = new ComboBox
            {
                Location = new Point(12, y + 18),
                Width = 300,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _cmbProgresso.Items.AddRange(new object[] { "A Estudar", "Em Prática", "Dominado" });
            _cmbProgresso.SelectedIndex = 0;
            pnlForm.Controls.Add(_cmbProgresso);
            y += 48;

            _txtNotas = AddField(pnlForm, "Resumo / Ponto-Chave:", ref y, 300);

            var btnAdd = CreateBtn("ADICIONAR", Color.FromArgb(0, 150, 136), new Point(12, y + 8));
            btnAdd.Click += (s, e) => SaveEntry(false);

            var btnUpd = CreateBtn("ATUALIZAR", Color.FromArgb(45, 115, 180), new Point(168, y + 8));
            btnUpd.Click += (s, e) => SaveEntry(true);

            var btnDel = CreateBtn("REMOVER", Color.FromArgb(175, 55, 65), new Point(12, y + 44));
            btnDel.Click += (s, e) => DeleteEntry();

            var btnClr = CreateBtn("LIMPAR", Color.FromArgb(55, 65, 80), new Point(168, y + 44));
            btnClr.Click += (s, e) => ClearInputs();

            pnlForm.Controls.AddRange(new Control[] { btnAdd, btnUpd, btnDel, btnClr });
            root.Controls.Add(pnlForm, 0, 0);

            var pnlGrid = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 24),
                Padding = new Padding(10),
                Margin = new Padding(0, 0, 0, 10)
            };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.FromArgb(10, 12, 16),
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(28, 34, 44)
            };
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(20, 26, 36);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(95, 195, 225);
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Consolas", 9F, FontStyle.Bold);
            _grid.DefaultCellStyle.BackColor = Color.FromArgb(12, 15, 20);
            _grid.DefaultCellStyle.ForeColor = Color.FromArgb(220, 228, 238);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 52, 74);

            _grid.Columns.Add("Id", "ID");
            _grid.Columns["Id"].Visible = false;
            _grid.Columns.Add("Modulo", "Trilha");
            _grid.Columns.Add("Capitulo", "Capítulo / Tópico");
            _grid.Columns.Add("Estado", "Estado");
            _grid.Columns.Add("Notas", "Resumo");

            _grid.SelectionChanged += (s, e) => PopulateFromSelection();

            pnlGrid.Controls.Add(_grid);
            root.Controls.Add(pnlGrid, 1, 0);

            var pnlTyping = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 24),
                Padding = new Padding(12)
            };

            _lblTypingStats = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Consolas", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 250, 154),
                Text = "TREINO DE DATILOGRAFIA // Escreve a frase abaixo ao teu ritmo (sem pressa)"
            };

            _txtTypingTarget = new TextBox
            {
                Dock = DockStyle.Top,
                ReadOnly = true,
                BackColor = Color.FromArgb(16, 20, 28),
                ForeColor = Color.FromArgb(95, 195, 225),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 10.5F, FontStyle.Bold),
                Text = "Tudo flui e nada permanece; a constancia supera a pressa."
            };

            _txtTypingInput = new TextBox
            {
                Dock = DockStyle.Top,
                BackColor = Color.FromArgb(10, 12, 16),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 10.5F, FontStyle.Regular)
            };
            _txtTypingInput.TextChanged += OnTypingChanged;

            pnlTyping.Controls.Add(_txtTypingInput);
            pnlTyping.Controls.Add(_txtTypingTarget);
            pnlTyping.Controls.Add(_lblTypingStats);

            root.Controls.Add(pnlTyping, 0, 1);
            root.SetColumnSpan(pnlTyping, 2);

            Controls.Add(root);
        }

        private void OnTypingChanged(object sender, EventArgs e)
        {
            string typed = _txtTypingInput.Text;
            string target = _txtTypingTarget.Text;

            if (typed.Length == 1) _typingStartTime = DateTime.Now;
            if (typed.Length == 0)
            {
                _lblTypingStats.Text = "TREINO DE DATILOGRAFIA // Escreve a frase abaixo ao teu ritmo";
                return;
            }

            int correct = 0;
            int minLen = Math.Min(typed.Length, target.Length);
            for (int i = 0; i < minLen; i++)
            {
                if (typed[i] == target[i]) correct++;
            }

            double accuracy = (correct * 100.0) / typed.Length;
            double minutes = Math.Max(0.05, (DateTime.Now - _typingStartTime).TotalMinutes);
            int wpm = (int)Math.Round((typed.Length / 5.0) / minutes);

            _lblTypingStats.Text = $"PRECISÃO: {accuracy:0}%  |  RITMO: {wpm} PPM  |  Caracteres: {typed.Length}/{target.Length}";

            if (typed == target)
            {
                _lblTypingStats.Text = $"[CONCLUÍDO] Precisão: {accuracy:0}% | Ritmo: {wpm} PPM — Excelente!";
                _events?.Record("TYPING_DRILL", $"Treino concluído ({accuracy:0}% precisão, {wpm} PPM)");
            }
        }

        private TextBox AddField(Control p, string lbl, ref int y, int w)
        {
            AddLabel(p, lbl, 12, y);
            var t = new TextBox { Location = new Point(12, y + 18), Width = w, BackColor = Color.FromArgb(20, 25, 34), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            p.Controls.Add(t);
            y += 46;
            return t;
        }
        private static void AddLabel(Control p, string text, int x, int y)
        {
            p.Controls.Add(new Label { Text = text, ForeColor = Color.FromArgb(155, 168, 186), Font = new Font("Consolas", 8.5F), AutoSize = true, Location = new Point(x, y) });
        }
        private static Button CreateBtn(string text, Color bg, Point loc)
        {
            var b = new Button { Text = text, BackColor = bg, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Consolas", 8.5F, FontStyle.Bold), Width = 144, Height = 30, Location = loc };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
        private void SaveEntry(bool isUpdate)
        {
            if (string.IsNullOrWhiteSpace(_txtCapitulo.Text)) return;
            if (isUpdate && !string.IsNullOrEmpty(_selectedId))
            {
                var ex = _entries.FirstOrDefault(x => x.Id == _selectedId);
                if (ex != null)
                {
                    ex.Modulo = _cmbModulo.Text;
                    ex.Capitulo = _txtCapitulo.Text.Trim();
                    ex.Estado = _cmbProgresso.Text;
                    ex.Notas = _txtNotas.Text.Trim();
                }
            }
            else
            {
                _entries.Add(new EducacaoEntry
                {
                    Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                    Modulo = _cmbModulo.Text,
                    Capitulo = _txtCapitulo.Text.Trim(),
                    Estado = _cmbProgresso.Text,
                    Notas = _txtNotas.Text.Trim()
                });
            }
            _events?.Record("EDUC_SAVE", $"Capítulo registado: {_txtCapitulo.Text.Trim()}");
            SaveToDisk();
            RefreshGrid();
            ClearInputs();
        }
        private void DeleteEntry()
        {
            if (string.IsNullOrEmpty(_selectedId)) return;
            var t = _entries.FirstOrDefault(x => x.Id == _selectedId);
            if (t != null) { _entries.Remove(t); SaveToDisk(); RefreshGrid(); ClearInputs(); }
        }
        private void PopulateFromSelection()
        {
            if (_grid.SelectedRows.Count == 0) return;
            string id = null;
            foreach (DataGridViewRow r in _grid.SelectedRows) { id = r.Cells["Id"].Value?.ToString(); break; }
            var it = _entries.FirstOrDefault(x => x.Id == id);
            if (it == null) return;
            _selectedId = it.Id;
            _cmbModulo.SelectedItem = it.Modulo;
            _txtCapitulo.Text = it.Capitulo;
            _cmbProgresso.SelectedItem = it.Estado;
            _txtNotas.Text = it.Notas;
        }
        private void ClearInputs()
        {
            _selectedId = null;
            _txtCapitulo.Clear();
            _txtNotas.Clear();
            _grid.ClearSelection();
        }
        private void RefreshGrid()
        {
            _grid.Rows.Clear();
            foreach (var it in _entries)
            {
                int idx = _grid.Rows.Add(it.Id, it.Modulo, it.Capitulo, it.Estado, it.Notas);
                if (it.Estado == "Dominado") _grid.Rows[idx].Cells["Estado"].Style.ForeColor = Color.FromArgb(0, 250, 154);
            }
        }
        private void LoadFromDisk()
        {
            _entries.Clear();
            if (File.Exists(_storagePath))
            {
                try
                {
                    var loaded = JsonConvert.DeserializeObject<EducacaoEntry[]>(File.ReadAllText(_storagePath, Encoding.UTF8));
                    if (loaded != null) { _entries.AddRange(loaded); return; }
                }
                catch { }
            }
            _entries.Add(new EducacaoEntry { Id = "edu01", Modulo = "C# & .NET Framework", Capitulo = "Arquitetura WinForms & Drivers Puros", Estado = "Em Prática", Notas = "Separação Hydra.Kernel vs Hydra UI" });
            _entries.Add(new EducacaoEntry { Id = "edu02", Modulo = "Datilografia & Ergonomia", Capitulo = "Precisão e Ritmo Constante (Ciclo Osiris)", Estado = "Em Prática", Notas = "Pausas regulares e postura relaxada" });
            SaveToDisk();
        }
        private void SaveToDisk()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_storagePath));
                File.WriteAllText(_storagePath, JsonConvert.SerializeObject(_entries, Formatting.Indented), Encoding.UTF8);
            }
            catch { }
        }
    }
    public sealed class EducacaoEntry
    {
        public string Id { get; set; }
        public string Modulo { get; set; }
        public string Capitulo { get; set; }
        public string Estado { get; set; }
        public string Notas { get; set; }
    }
}