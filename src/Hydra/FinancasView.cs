using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Hydra.Kernel;
using Newtonsoft.Json;

namespace Hydra
{
    public partial class FinancasView : UserControl
    {
        private readonly EventHorizonService _events;
        private readonly string _storagePath;
        private readonly List<FinancasEntry> _entries = new List<FinancasEntry>();
        private static readonly CultureInfo PtCulture = new CultureInfo("pt-PT");

        private DateTimePicker _dtpData;
        private ComboBox _cmbTipo;
        private ComboBox _cmbCategoria;
        private TextBox _txtDescricao;
        private TextBox _txtValor;
        private TextBox _txtTalaoPath;
        private DataGridView _grid;
        private Label _lblSaldoHeader;
        private RichTextBox _rtbResumoMensal;
        private string _selectedId;

        public FinancasView(EventHorizonService events = null)
        {
            _events = events;
            string dataDir = new HostDriverService().ActiveDataDir;
            _storagePath = Path.Combine(dataDir, "financas_ledger.json");

            BackColor = Color.FromArgb(10, 12, 16);
            ForeColor = Color.FromArgb(220, 228, 238);
            Font = new Font("Consolas", 9.5F, FontStyle.Regular);

            BuildLayout();
            LoadEntriesFromDisk();
            RefreshGridAndBalances();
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
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 70F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 30F));

            // 1. Painel Esquerdo: Lançamento de Movimentos & Talões
            var pnlForm = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 24),
                Padding = new Padding(12),
                Margin = new Padding(0, 0, 10, 10)
            };

            var lblHeader = new Label
            {
                Text = "DOM_FIN // CONTA CORRENTE (EUR €)",
                Font = new Font("Consolas", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(95, 195, 225),
                AutoSize = true,
                Location = new Point(12, 10)
            };
            pnlForm.Controls.Add(lblHeader);

            int y = 40;
            AddLabel(pnlForm, "Data do Movimento:", 12, y);
            _dtpData = new DateTimePicker
            {
                Location = new Point(12, y + 18),
                Width = 145,
                Format = DateTimePickerFormat.Short
            };
            pnlForm.Controls.Add(_dtpData);

            AddLabel(pnlForm, "Tipo:", 168, y);
            _cmbTipo = new ComboBox
            {
                Location = new Point(168, y + 18),
                Width = 144,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _cmbTipo.Items.AddRange(new object[] { "Despesa (-)", "Receita (+)" });
            _cmbTipo.SelectedIndex = 0;
            pnlForm.Controls.Add(_cmbTipo);
            y += 48;

            AddLabel(pnlForm, "Categoria:", 12, y);
            _cmbCategoria = new ComboBox
            {
                Location = new Point(12, y + 18),
                Width = 300,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _cmbCategoria.Items.AddRange(new object[] { "Supermercado / Alimentação", "Habitação / Contas", "Saúde / Farmácia", "Transportes", "Tecnologia / Projetos", "Pensão / Rendimento", "Outros" });
            _cmbCategoria.SelectedIndex = 0;
            pnlForm.Controls.Add(_cmbCategoria);
            y += 48;

            _txtDescricao = AddField(pnlForm, "Descrição / Entidade:", ref y, 300);
            _txtValor = AddField(pnlForm, "Valor (EUR €):", ref y, 300);

            AddLabel(pnlForm, "Talão / Fatura (opcional):", 12, y);
            _txtTalaoPath = new TextBox
            {
                Location = new Point(12, y + 18),
                Width = 225,
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.FromArgb(180, 195, 210),
                BorderStyle = BorderStyle.FixedSingle
            };
            var btnBrowse = new Button
            {
                Text = "...",
                Location = new Point(242, y + 17),
                Width = 32,
                Height = 22,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 40, 54),
                ForeColor = Color.White
            };
            btnBrowse.Click += (s, e) => BrowseReceiptFile();

            var btnOpenDoc = new Button
            {
                Text = "VER",
                Location = new Point(277, y + 17),
                Width = 35,
                Height = 22,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(24, 65, 85),
                ForeColor = Color.FromArgb(95, 195, 225),
                Font = new Font("Consolas", 7.5F, FontStyle.Bold)
            };
            btnOpenDoc.Click += (s, e) => OpenAttachedReceipt();

            pnlForm.Controls.Add(_txtTalaoPath);
            pnlForm.Controls.Add(btnBrowse);
            pnlForm.Controls.Add(btnOpenDoc);
            y += 50;

            var btnAdd = CreateActionBtn("REGISTAR", Color.FromArgb(0, 150, 136), new Point(12, y));
            btnAdd.Click += (s, e) => AddOrUpdateEntry(isUpdate: false);

            var btnUpd = CreateActionBtn("ATUALIZAR", Color.FromArgb(45, 115, 180), new Point(168, y));
            btnUpd.Click += (s, e) => AddOrUpdateEntry(isUpdate: true);

            var btnDel = CreateActionBtn("REMOVER", Color.FromArgb(175, 55, 65), new Point(12, y + 36));
            btnDel.Click += (s, e) => DeleteSelectedEntry();

            var btnClr = CreateActionBtn("LIMPAR", Color.FromArgb(55, 65, 80), new Point(168, y + 36));
            btnClr.Click += (s, e) => ClearInputs();

            pnlForm.Controls.AddRange(new Control[] { btnAdd, btnUpd, btnDel, btnClr });
            root.Controls.Add(pnlForm, 0, 0);

            // 2. Painel Direito: Extrato com Saldo Transitado
            var pnlGrid = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 24),
                Padding = new Padding(10),
                Margin = new Padding(0, 0, 0, 10)
            };

            _lblSaldoHeader = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Consolas", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 250, 154),
                Text = "SALDO ATUAL: 0,00 €"
            };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.FromArgb(10, 12, 16),
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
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
            _grid.DefaultCellStyle.SelectionForeColor = Color.White;

            _grid.Columns.Add("Id", "ID");
            _grid.Columns["Id"].Visible = false;
            _grid.Columns.Add("Data", "Data");
            _grid.Columns.Add("Categoria", "Categoria");
            _grid.Columns.Add("Descricao", "Descrição");
            _grid.Columns.Add("Movimento", "Movimento (€)");
            _grid.Columns.Add("Saldo", "Saldo Transitado (€)");
            _grid.Columns.Add("Talao", "Talão");

            _grid.SelectionChanged += (s, e) => PopulateInputsFromSelection();

            pnlGrid.Controls.Add(_grid);
            pnlGrid.Controls.Add(_lblSaldoHeader);
            root.Controls.Add(pnlGrid, 1, 0);

            // 3. Painel Inferior: Resumo por Categoria & Exportação
            var pnlBottom = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 24),
                Padding = new Padding(12)
            };

            var lblBotTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 22,
                Text = "BALANÇO ANALÍTICO POR CATEGORIA // CONSOLIDAÇÃO EUR (€)",
                Font = new Font("Consolas", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(95, 195, 225)
            };

            _rtbResumoMensal = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(10, 12, 16),
                ForeColor = Color.FromArgb(205, 218, 232),
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                Font = new Font("Consolas", 9.5F, FontStyle.Regular)
            };

            pnlBottom.Controls.Add(_rtbResumoMensal);
            pnlBottom.Controls.Add(lblBotTitle);

            root.Controls.Add(pnlBottom, 0, 1);
            root.SetColumnSpan(pnlBottom, 2);

            Controls.Add(root);
        }

        private TextBox AddField(Control parent, string labelText, ref int y, int width)
        {
            AddLabel(parent, labelText, 12, y);
            var txt = new TextBox
            {
                Location = new Point(12, y + 18),
                Width = width,
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            parent.Controls.Add(txt);
            y += 46;
            return txt;
        }

        private static void AddLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                ForeColor = Color.FromArgb(155, 168, 186),
                Font = new Font("Consolas", 8.5F, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(x, y)
            });
        }

        private static Button CreateActionBtn(string text, Color bg, Point loc)
        {
            var btn = new Button
            {
                Text = text,
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Consolas", 8.5F, FontStyle.Bold),
                Width = 144,
                Height = 30,
                Location = loc
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void BrowseReceiptFile()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Selecionar Talão ou Fatura (PDF / Imagem)";
                ofd.Filter = "Documentos e Imagens|*.pdf;*.jpg;*.jpeg;*.png;*.webp|Todos os ficheiros|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    _txtTalaoPath.Text = ofd.FileName;
                }
            }
        }

        private void OpenAttachedReceipt()
        {
            string path = _txtTalaoPath.Text.Trim();
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
        }

        private void AddOrUpdateEntry(bool isUpdate)
        {
            string desc = _txtDescricao.Text.Trim();
            if (string.IsNullOrWhiteSpace(desc))
            {
                MessageBox.Show("Indica a descrição ou entidade do movimento.", "Hydra Finanças", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!decimal.TryParse(_txtValor.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal valorRaw) || valorRaw == 0)
            {
                MessageBox.Show("Indica um valor numérico válido em EUR (€).", "Hydra Finanças", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool isReceita = _cmbTipo.SelectedIndex == 1;
            decimal valorAssinado = isReceita ? Math.Abs(valorRaw) : -Math.Abs(valorRaw);

            if (isUpdate && !string.IsNullOrEmpty(_selectedId))
            {
                var existing = _entries.FirstOrDefault(x => x.Id == _selectedId);
                if (existing != null)
                {
                    existing.DataIso = _dtpData.Value.ToString("yyyy-MM-dd");
                    existing.Categoria = _cmbCategoria.SelectedItem?.ToString() ?? "Outros";
                    existing.Descricao = desc;
                    existing.ValorEur = valorAssinado;
                    existing.TalaoPath = _txtTalaoPath.Text.Trim();
                    _events?.Record("FIN_UPDATE", $"Movimento atualizado: {desc} ({valorAssinado:0.00} €)");
                }
            }
            else
            {
                _entries.Add(new FinancasEntry
                {
                    Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                    DataIso = _dtpData.Value.ToString("yyyy-MM-dd"),
                    Categoria = _cmbCategoria.SelectedItem?.ToString() ?? "Outros",
                    Descricao = desc,
                    ValorEur = valorAssinado,
                    TalaoPath = _txtTalaoPath.Text.Trim()
                });
                _events?.Record("FIN_ADD", $"Movimento registado: {desc} ({valorAssinado:0.00} €)");
            }

            SaveEntriesToDisk();
            RefreshGridAndBalances();
            ClearInputs();
        }

        private void DeleteSelectedEntry()
        {
            if (string.IsNullOrEmpty(_selectedId)) return;
            var target = _entries.FirstOrDefault(x => x.Id == _selectedId);
            if (target != null)
            {
                _entries.Remove(target);
                _events?.Record("FIN_REMOVE", $"Movimento removido: {target.Descricao}");
                SaveEntriesToDisk();
                RefreshGridAndBalances();
                ClearInputs();
            }
        }

        private void PopulateInputsFromSelection()
        {
            if (_grid.SelectedRows.Count == 0) return;
            string id = null;
            foreach (DataGridViewRow row in _grid.SelectedRows)
            {
                id = row.Cells["Id"].Value?.ToString();
                break;
            }
            var item = _entries.FirstOrDefault(x => x.Id == id);
            if (item == null) return;

            _selectedId = item.Id;
            if (DateTime.TryParse(item.DataIso, out DateTime dt)) _dtpData.Value = dt;
            _cmbTipo.SelectedIndex = item.ValorEur >= 0 ? 1 : 0;
            _cmbCategoria.SelectedItem = item.Categoria;
            _txtDescricao.Text = item.Descricao;
            _txtValor.Text = Math.Abs(item.ValorEur).ToString("0.00", CultureInfo.InvariantCulture);
            _txtTalaoPath.Text = item.TalaoPath;
        }

        private void ClearInputs()
        {
            _selectedId = null;
            _txtDescricao.Clear();
            _txtValor.Clear();
            _txtTalaoPath.Clear();
            _grid.ClearSelection();
        }

        private void RefreshGridAndBalances()
        {
            _grid.Rows.Clear();
            decimal saldoAcumulado = 0m;
            decimal totalEntradas = 0m;
            decimal totalSaidas = 0m;

            var ordered = _entries.OrderBy(e => e.DataIso).ThenBy(e => e.Id).ToList();
            foreach (var it in ordered)
            {
                saldoAcumulado += it.ValorEur;
                if (it.ValorEur >= 0) totalEntradas += it.ValorEur;
                else totalSaidas += Math.Abs(it.ValorEur);

                string movStr = it.ValorEur >= 0
                    ? $"+{it.ValorEur.ToString("N2", PtCulture)} €"
                    : $"{it.ValorEur.ToString("N2", PtCulture)} €";

                string saldoStr = $"{saldoAcumulado.ToString("N2", PtCulture)} €";
                string talaoStatus = !string.IsNullOrWhiteSpace(it.TalaoPath) ? Path.GetFileName(it.TalaoPath) : "-";

                int idx = _grid.Rows.Add(it.Id, it.DataIso, it.Categoria, it.Descricao, movStr, saldoStr, talaoStatus);
                _grid.Rows[idx].Cells["Movimento"].Style.ForeColor = it.ValorEur >= 0
                    ? Color.FromArgb(0, 250, 154)
                    : Color.FromArgb(240, 110, 110);
            }
            _lblSaldoHeader.Text = $"SALDO ATUAL: {saldoAcumulado.ToString("N2", PtCulture)} €   |   Entradas: +{totalEntradas.ToString("N2", PtCulture)} €   |   Saídas: -{totalSaidas.ToString("N2", PtCulture)} €";
            _lblSaldoHeader.ForeColor = saldoAcumulado >= 0 ? Color.FromArgb(0, 250, 154) : Color.IndianRed;
            var sb = new StringBuilder();
            foreach (var grp in ordered.GroupBy(x => x.Categoria))
            {
                decimal somaCat = grp.Sum(x => x.ValorEur);
                sb.AppendLine($" • {grp.Key,-28} : {somaCat.ToString("N2", PtCulture),10} €  ({grp.Count()} mov.)");
            }
            _rtbResumoMensal.Text = sb.Length > 0 ? sb.ToString() : "[SEM MOVIMENTOS] Regista o primeiro lançamento à esquerda.";
        }
        private void LoadEntriesFromDisk()
        {
            _entries.Clear();
            if (File.Exists(_storagePath))
            {
                try
                {
                    var loaded = JsonConvert.DeserializeObject<FinancasEntry[]>(File.ReadAllText(_storagePath, Encoding.UTF8));
                    if (loaded != null) _entries.AddRange(loaded);
                    return;
                }
                catch { }
            }
            _entries.Add(new FinancasEntry { Id = "fin01", DataIso = DateTime.Now.ToString("yyyy-MM-01"), Categoria = "Pensão / Rendimento", Descricao = "Saldo Inicial / Dotação Mensal", ValorEur = 850.00m, TalaoPath = "" });
            _entries.Add(new FinancasEntry { Id = "fin02", DataIso = DateTime.Now.ToString("yyyy-MM-dd"), Categoria = "Supermercado / Alimentação", Descricao = "Compras Pingo Doce (Amadora)", ValorEur = -22.45m, TalaoPath = "" });
            SaveEntriesToDisk();
        }
        private void SaveEntriesToDisk()
        {
            try
            {
                string dir = Path.GetDirectoryName(_storagePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(_storagePath, JsonConvert.SerializeObject(_entries, Formatting.Indented), Encoding.UTF8);
            }
            catch { }
        }
    }
    public sealed class FinancasEntry
    {
        public string Id { get; set; }
        public string DataIso { get; set; }
        public string Categoria { get; set; }
        public string Descricao { get; set; }
        public decimal ValorEur { get; set; }
        public string TalaoPath { get; set; }
    }
}


