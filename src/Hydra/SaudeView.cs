using Hydra;
using Hydra.Kernel;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;


namespace Hydra
{
    public partial class SaudeView : UserControl
    {
        private readonly EventHorizonService _events;
        private readonly string _storagePath;
        private readonly List<SaudeEntry> _entries = new List<SaudeEntry>();

        private DateTimePicker _dtpData;
        private ComboBox _cmbTipo;
        private TextBox _txtEspecialidade;
        private TextBox _txtLocal;
        private ComboBox _cmbEstado;
        private TextBox _txtNotas;
        private DataGridView _grid;
        private Label _lblHeaderStatus;
        private string _selectedId;

        public SaudeView(EventHorizonService events = null)
        {
            _events = events;
            _storagePath = Path.Combine(new HostDriverService().ActiveDataDir, "saude_sns.json");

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
                RowCount = 1,
                Padding = new Padding(16),
                BackColor = Color.FromArgb(10, 12, 16)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            var pnlForm = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 24),
                Padding = new Padding(12),
                Margin = new Padding(0, 0, 10, 0)
            };

            pnlForm.Controls.Add(new Label
            {
                Text = "DOM_SAUDE // PROCESSO CLÍNICO & SNS",
                Font = new Font("Consolas", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(95, 195, 225),
                AutoSize = true,
                Location = new Point(12, 10)
            });

            int y = 40;
            AddLabel(pnlForm, "Data / Previsão:", 12, y);
            _dtpData = new DateTimePicker { Location = new Point(12, y + 18), Width = 145, Format = DateTimePickerFormat.Short };
            pnlForm.Controls.Add(_dtpData);

            AddLabel(pnlForm, "Tipo Registo:", 168, y);
            _cmbTipo = new ComboBox
            {
                Location = new Point(168, y + 18),
                Width = 144,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _cmbTipo.Items.AddRange(new object[] { "Consulta SNS", "Cheque-Dentista", "Fisioterapia / Reab.", "Exame / Análises", "Medicação" });
            _cmbTipo.SelectedIndex = 0;
            pnlForm.Controls.Add(_cmbTipo);
            y += 48;

            _txtEspecialidade = AddField(pnlForm, "Especialidade / Ato Clínico:", ref y, 300);
            _txtLocal = AddField(pnlForm, "Unidade / Hospital (ex: HFF):", ref y, 300);

            AddLabel(pnlForm, "Estado:", 12, y);
            _cmbEstado = new ComboBox
            {
                Location = new Point(12, y + 18),
                Width = 300,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _cmbEstado.Items.AddRange(new object[] { "A Agendar", "Agendado", "Em Tratamento", "Concluído" });
            _cmbEstado.SelectedIndex = 0;
            pnlForm.Controls.Add(_cmbEstado);
            y += 48;

            _txtNotas = AddField(pnlForm, "Observações / Prescrição:", ref y, 300);

            var btnAdd = CreateBtn("REGISTAR", Color.FromArgb(0, 150, 136), new Point(12, y + 8));
            btnAdd.Click += (s, e) => SaveEntry(false);

            var btnUpd = CreateBtn("ATUALIZAR", Color.FromArgb(45, 115, 180), new Point(168, y + 8));
            btnUpd.Click += (s, e) => SaveEntry(true);

            var btnDel = CreateBtn("REMOVER", Color.FromArgb(175, 55, 65), new Point(12, y + 44));
            btnDel.Click += (s, e) => DeleteEntry();

            var btnClr = CreateBtn("LIMPAR", Color.FromArgb(55, 65, 80), new Point(168, y + 44));
            btnClr.Click += (s, e) => ClearInputs();

            pnlForm.Controls.AddRange(new Control[] { btnAdd, btnUpd, btnDel, btnClr });
            root.Controls.Add(pnlForm, 0, 0);

            var pnlGrid = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(14, 18, 24), Padding = new Padding(10) };

            _lblHeaderStatus = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Consolas", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 250, 154),
                Text = "AGENDA CLÍNICA & REABILITAÇÃO"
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
            _grid.Columns.Add("Data", "Data");
            _grid.Columns.Add("Tipo", "Tipo");
            _grid.Columns.Add("Especialidade", "Especialidade");
            _grid.Columns.Add("Local", "Unidade");
            _grid.Columns.Add("Estado", "Estado");
            _grid.Columns.Add("Notas", "Observações");

            _grid.SelectionChanged += (s, e) => PopulateFromSelection();

            pnlGrid.Controls.Add(_grid);
            pnlGrid.Controls.Add(_lblHeaderStatus);
            root.Controls.Add(pnlGrid, 1, 0);

            Controls.Add(root);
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
            if (string.IsNullOrWhiteSpace(_txtEspecialidade.Text)) return;

            if (isUpdate && !string.IsNullOrEmpty(_selectedId))
            {
                var ex = _entries.FirstOrDefault(x => x.Id == _selectedId);
                if (ex != null)
                {
                    ex.DataIso = _dtpData.Value.ToString("yyyy-MM-dd");
                    ex.Tipo = _cmbTipo.Text;
                    ex.Especialidade = _txtEspecialidade.Text.Trim();
                    ex.Local = _txtLocal.Text.Trim();
                    ex.Estado = _cmbEstado.Text;
                    ex.Notas = _txtNotas.Text.Trim();
                }
            }
            else
            {
                _entries.Add(new SaudeEntry
                {
                    Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                    DataIso = _dtpData.Value.ToString("yyyy-MM-dd"),
                    Tipo = _cmbTipo.Text,
                    Especialidade = _txtEspecialidade.Text.Trim(),
                    Local = _txtLocal.Text.Trim(),
                    Estado = _cmbEstado.Text,
                    Notas = _txtNotas.Text.Trim()
                });
            }

            _events?.Record("SAUDE_SAVE", $"Registo clínico guardado: {_txtEspecialidade.Text.Trim()}");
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
            if (DateTime.TryParse(it.DataIso, out DateTime dt)) _dtpData.Value = dt;
            _cmbTipo.SelectedItem = it.Tipo;
            _txtEspecialidade.Text = it.Especialidade;
            _txtLocal.Text = it.Local;
            _cmbEstado.SelectedItem = it.Estado;
            _txtNotas.Text = it.Notas;
        }
        private void ClearInputs()
        {
            _selectedId = null;
            _txtEspecialidade.Clear();
            _txtLocal.Clear();
            _txtNotas.Clear();
            _grid.ClearSelection();
        }
        private void RefreshGrid()
        {
            _grid.Rows.Clear();
            int pendentes = 0;
            foreach (var it in _entries.OrderBy(e => e.DataIso))
            {
                if (it.Estado == "A Agendar" || it.Estado == "Agendado") pendentes++;
                int idx = _grid.Rows.Add(it.Id, it.DataIso, it.Tipo, it.Especialidade, it.Local, it.Estado, it.Notas);
                if (it.Estado == "A Agendar") _grid.Rows[idx].Cells["Estado"].Style.ForeColor = Color.Gold;
                else if (it.Estado == "Concluído") _grid.Rows[idx].Cells["Estado"].Style.ForeColor = Color.FromArgb(0, 250, 154);
            }
            _lblHeaderStatus.Text = $"AGENDA CLÍNICA & SNS // Total: {_entries.Count} registos | Pendentes / Agendados: {pendentes}";
        }
        private void LoadFromDisk()
        {
            _entries.Clear();
            if (File.Exists(_storagePath))
            {
                try
                {
                    var loaded = JsonConvert.DeserializeObject<SaudeEntry[]>(File.ReadAllText(_storagePath, Encoding.UTF8));
                    if (loaded != null) { _entries.AddRange(loaded); return; }
                }
                catch { }
            }
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            _entries.Add(new SaudeEntry { Id = "sau01", DataIso = today, Tipo = "Fisioterapia / Reab.", Especialidade = "Medicina Física e Reabilitação", Local = "Hospital Prof. Doutor Fernando Fonseca (HFF)", Estado = "A Agendar", Notas = "Agendar consulta de acompanhamento" });
            _entries.Add(new SaudeEntry { Id = "sau02", DataIso = today, Tipo = "Cheque-Dentista", Especialidade = "Consulta Odontologia SNS", Local = "Clínica Aderente SNS (Amadora)", Estado = "A Agendar", Notas = "Usar Cheque-Dentista emitido" });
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
    public sealed class SaudeEntry
    {
        public string Id { get; set; }
        public string DataIso { get; set; }
        public string Tipo { get; set; }
        public string Especialidade { get; set; }
        public string Local { get; set; }
        public string Estado { get; set; }
        public string Notas { get; set; }
    }
}

