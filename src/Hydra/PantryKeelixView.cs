using System;
using System.Collections.Generic;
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
    public partial class PantryKeelixView : UserControl
    {
        private readonly EventHorizonService _events;
        private readonly string _storagePath;
        private readonly List<PantryItemEntry> _items = new List<PantryItemEntry>();

        private TextBox _txtArtigo;
        private ComboBox _cmbCategoria;
        private TextBox _txtQtdAtual;
        private TextBox _txtStockMin;
        private ComboBox _cmbUnidade;
        private TextBox _txtQuebraPct;
        private TextBox _txtLoja;
        private DataGridView _grid;
        private RichTextBox _rtbKeelixList;
        private Label _lblStatusSummary;
        private string _selectedId;

        public PantryKeelixView(EventHorizonService events = null)
        {
            _events = events;
            string dataDir = new HostDriverService().ActiveDataDir;
            _storagePath = Path.Combine(dataDir, "pantry_keelix.json");

            BackColor = Color.FromArgb(10, 12, 16);
            ForeColor = Color.FromArgb(220, 228, 238);
            Font = new Font("Consolas", 9.5F, FontStyle.Regular);

            BuildLayout();
            LoadItemsFromDisk();
            RefreshGridAndSummary();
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
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 66F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 34F));

            // 1. Painel Esquerdo: Formulário CRUD estilo Marco Man
            var pnlForm = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 24),
                Padding = new Padding(12),
                Margin = new Padding(0, 0, 10, 10)
            };

            var lblHeader = new Label
            {
                Text = "DOM_ALIM // DESPENSA & FICHA TÉCNICA",
                Font = new Font("Consolas", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(95, 195, 225),
                AutoSize = true,
                Location = new Point(12, 10)
            };
            pnlForm.Controls.Add(lblHeader);

            int y = 40;
            _txtArtigo = AddField(pnlForm, "Artigo / Ingrediente:", ref y);

            AddLabel(pnlForm, "Categoria:", 12, y);
            _cmbCategoria = new ComboBox
            {
                Location = new Point(12, y + 18),
                Width = 290,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _cmbCategoria.Items.AddRange(new object[] { "Mercearia", "Frescos & Legumes", "Charcutaria / Talho", "Laticínios", "Temperos & Óleos", "Bebidas / Café", "Higiene / Casa" });
            _cmbCategoria.SelectedIndex = 0;
            pnlForm.Controls.Add(_cmbCategoria);
            y += 48;

            _txtQtdAtual = AddField(pnlForm, "Quantidade Atual:", ref y);
            _txtStockMin = AddField(pnlForm, "Stock Mínimo (Alerta):", ref y);

            AddLabel(pnlForm, "Unidade:", 12, y);
            _cmbUnidade = new ComboBox
            {
                Location = new Point(12, y + 18),
                Width = 135,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _cmbUnidade.Items.AddRange(new object[] { "un", "kg", "g", "L", "ml", "cx" });
            _cmbUnidade.SelectedIndex = 0;
            pnlForm.Controls.Add(_cmbUnidade);

            AddLabel(pnlForm, "Quebra / Desp. (%):", 162, y);
            _txtQuebraPct = new TextBox
            {
                Location = new Point(162, y + 18),
                Width = 140,
                Text = "5",
                BackColor = Color.FromArgb(20, 25, 34),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            pnlForm.Controls.Add(_txtQuebraPct);
            y += 48;

            _txtLoja = AddField(pnlForm, "Loja / Rota Preferencial:", ref y);
            _txtLoja.Text = "Pingo Doce / Continente";

            var btnAdd = CreateActionBtn("ADICIONAR", Color.FromArgb(0, 150, 136), new Point(12, y + 6));
            btnAdd.Click += (s, e) => AddOrUpdateEntry(isUpdate: false);

            var btnUpd = CreateActionBtn("ATUALIZAR", Color.FromArgb(45, 115, 180), new Point(162, y + 6));
            btnUpd.Click += (s, e) => AddOrUpdateEntry(isUpdate: true);

            var btnDel = CreateActionBtn("REMOVER", Color.FromArgb(175, 55, 65), new Point(12, y + 42));
            btnDel.Click += (s, e) => DeleteSelectedEntry();

            var btnClr = CreateActionBtn("LIMPAR", Color.FromArgb(55, 65, 80), new Point(162, y + 42));
            btnClr.Click += (s, e) => ClearInputs();

            pnlForm.Controls.AddRange(new Control[] { btnAdd, btnUpd, btnDel, btnClr });
            root.Controls.Add(pnlForm, 0, 0);

            // 2. Painel Direito: DataGridView Pure Obsidian
            var pnlGrid = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 24),
                Padding = new Padding(10),
                Margin = new Padding(0, 0, 0, 10)
            };

            _lblStatusSummary = new Label
            {
                Dock = DockStyle.Top,
                Height = 26,
                Font = new Font("Consolas", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(95, 195, 225),
                Text = "INVENTÁRIO DESPENSA // A carregar..."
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
            _grid.Columns.Add("Artigo", "Artigo");
            _grid.Columns.Add("Categoria", "Categoria");
            _grid.Columns.Add("Atual", "Atual");
            _grid.Columns.Add("Minimo", "Mínimo");
            _grid.Columns.Add("Unidade", "Un.");
            _grid.Columns.Add("Quebra", "Quebra %");
            _grid.Columns.Add("Loja", "Loja");
            _grid.Columns.Add("Estado", "Estado");

            _grid.SelectionChanged += (s, e) => PopulateInputsFromSelection();

            pnlGrid.Controls.Add(_grid);
            pnlGrid.Controls.Add(_lblStatusSummary);
            root.Controls.Add(pnlGrid, 1, 0);

            // 3. Painel Inferior (Span 2 colunas): Gerador de Lista de Reposição Keelix
            var pnlBottom = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 24),
                Padding = new Padding(12)
            };

            var topBarBottom = new Panel { Dock = DockStyle.Top, Height = 32 };
            var lblKeelixTitle = new Label
            {
                Text = "KEELIX LOGISTICS // LISTA DE REPOSIÇÃO (COM MARGEM DE QUEBRA)",
                Font = new Font("Consolas", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 250, 154),
                AutoSize = true,
                Location = new Point(0, 6)
            };

            var btnGenList = new Button
            {
                Text = "GERAR LISTA DE COMPRAS",
                Width = 210,
                Height = 26,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(24, 42, 58),
                ForeColor = Color.FromArgb(95, 195, 225),
                Font = new Font("Consolas", 8.5F, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(topBarBottom.Width - 215, 2)
            };
            btnGenList.FlatAppearance.BorderSize = 1;
            btnGenList.Click += (s, e) => GenerateKeelixShoppingList(exportAndCopy: true);

            topBarBottom.Controls.Add(lblKeelixTitle);
            topBarBottom.Controls.Add(btnGenList);

            _rtbKeelixList = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(10, 12, 16),
                ForeColor = Color.FromArgb(205, 218, 232),
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                Font = new Font("Consolas", 9.5F, FontStyle.Regular)
            };
            pnlBottom.Controls.Add(_rtbKeelixList);
            pnlBottom.Controls.Add(topBarBottom);
            root.Controls.Add(pnlBottom, 0, 1);
            root.SetColumnSpan(pnlBottom, 2);
            Controls.Add(root);
        }
        private TextBox AddField(Control parent, string labelText, ref int y)
        {
            AddLabel(parent, labelText, 12, y);
            var txt = new TextBox
            {
                Location = new Point(12, y + 18),
                Width = 290,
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
                Width = 140,
                Height = 30,
                Location = loc
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }
        private void AddOrUpdateEntry(bool isUpdate)
        {
            string nome = _txtArtigo.Text.Trim();
            if (string.IsNullOrWhiteSpace(nome))
            {
                MessageBox.Show("Indica o nome do artigo.", "Hydra Pantry", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            double.TryParse(_txtQtdAtual.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double atual);
            double.TryParse(_txtStockMin.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double minimo);
            double.TryParse(_txtQuebraPct.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double quebra);
            if (isUpdate && !string.IsNullOrEmpty(_selectedId))
            {
                var existing = _items.FirstOrDefault(x => x.Id == _selectedId);
                if (existing != null)
                {
                    existing.Artigo = nome;
                    existing.Categoria = _cmbCategoria.SelectedItem?.ToString() ?? "Mercearia";
                    existing.QuantidadeAtual = atual;
                    existing.StockMinimo = minimo;
                    existing.Unidade = _cmbUnidade.SelectedItem?.ToString() ?? "un";
                    existing.MargemQuebraPct = quebra;
                    existing.LojaPreferencial = _txtLoja.Text.Trim();
                    existing.AtualizadoEm = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    _events?.Record("PANTRY_UPDATE", $"Artigo atualizado: {nome} ({atual} {existing.Unidade})");
                }
            }
            else
            {
                _items.Add(new PantryItemEntry
                {
                    Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                    Artigo = nome,
                    Categoria = _cmbCategoria.SelectedItem?.ToString() ?? "Mercearia",
                    QuantidadeAtual = atual,
                    StockMinimo = minimo,
                    Unidade = _cmbUnidade.SelectedItem?.ToString() ?? "un",
                    MargemQuebraPct = quebra,
                    LojaPreferencial = _txtLoja.Text.Trim(),
                    AtualizadoEm = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
                });
                _events?.Record("PANTRY_ADD", $"Artigo adicionado: {nome}");
            }
            SaveItemsToDisk();
            RefreshGridAndSummary();
            ClearInputs();
        }
        private void DeleteSelectedEntry()
        {
            if (string.IsNullOrEmpty(_selectedId)) return;
            var target = _items.FirstOrDefault(x => x.Id == _selectedId);
            if (target != null)
            {
                _items.Remove(target);
                _events?.Record("PANTRY_REMOVE", $"Artigo removido: {target.Artigo}");
                SaveItemsToDisk();
                RefreshGridAndSummary();
                ClearInputs();
            }
        }
        private void PopulateInputsFromSelection()
        {
            if (_grid.SelectedRows.Count == 0) return;
            string id = _grid.SelectedRows.Cast<DataGridViewRow>().First().Cells["Id"].Value?.ToString();

            var item = _items.FirstOrDefault(x => x.Id == id);
            if (item == null) return;
            _selectedId = item.Id;
            _txtArtigo.Text = item.Artigo;
            _cmbCategoria.SelectedItem = item.Categoria;
            _txtQtdAtual.Text = item.QuantidadeAtual.ToString(CultureInfo.InvariantCulture);
            _txtStockMin.Text = item.StockMinimo.ToString(CultureInfo.InvariantCulture);
            _cmbUnidade.SelectedItem = item.Unidade;
            _txtQuebraPct.Text = item.MargemQuebraPct.ToString(CultureInfo.InvariantCulture);
            _txtLoja.Text = item.LojaPreferencial;
        }
        private void ClearInputs()
        {
            _selectedId = null;
            _txtArtigo.Clear();
            _txtQtdAtual.Clear();
            _txtStockMin.Clear();
            _txtQuebraPct.Text = "5";
            _grid.ClearSelection();
        }
        private void RefreshGridAndSummary()
        {
            _grid.Rows.Clear();
            int lowCount = 0;
            foreach (var it in _items.OrderBy(i => i.Categoria).ThenBy(i => i.Artigo))
            {
                bool isLow = it.QuantidadeAtual <= it.StockMinimo;
                if (isLow) lowCount++;
                int idx = _grid.Rows.Add(
                it.Id,
                it.Artigo,
                it.Categoria,
                it.QuantidadeAtual.ToString("0.##"),
                it.StockMinimo.ToString("0.##"),
                it.Unidade,
                $"{it.MargemQuebraPct:0.#}%",
                it.LojaPreferencial,
                isLow ? "REPOR" : "OK"
                );
                if (isLow)
                {
                    _grid.Rows[idx].DefaultCellStyle.ForeColor = Color.Gold;
                }
            }
            _lblStatusSummary.Text = $"INVENTÁRIO DESPENSA // Total: {_items.Count} artigos | Em alerta de reposição: {lowCount}";
            GenerateKeelixShoppingList(exportAndCopy: false);
        }
        private void GenerateKeelixShoppingList(bool exportAndCopy = false)
        {
            var toBuy = _items.Where(i => i.QuantidadeAtual <= i.StockMinimo).ToList();
            if (toBuy.Count == 0)
            {
                _rtbKeelixList.Text = "[KEELIX OK] Todos os artigos da despensa estão acima do stock mínimo.";
                return;
            }
            var sb = new StringBuilder();
            sb.AppendLine($"# ROTA DE REPOSIÇÃO KEELIX — {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine();
            foreach (var group in toBuy.GroupBy(x => string.IsNullOrWhiteSpace(x.LojaPreferencial) ? "Geral" : x.LojaPreferencial))
            {
                sb.AppendLine($"## Loja: {group.Key}");
                foreach (var item in group)
                {
                    double deficit = Math.Max(1, (item.StockMinimo - item.QuantidadeAtual) + (item.StockMinimo * 0.25));
                    double comQuebra = deficit * (1.0 + (item.MargemQuebraPct / 100.0));
                    sb.AppendLine($"- [ ] {item.Artigo}: comprar ~{Math.Ceiling(comQuebra * 10) / 10:0.##} {item.Unidade} (Atual: {item.QuantidadeAtual} / Mín: {item.StockMinimo} | +{item.MargemQuebraPct}% quebra)");
                }
                sb.AppendLine();
            }
            string output = sb.ToString();
            _rtbKeelixList.Text = output;
            if (exportAndCopy)
            {
                try
                {
                    string mdPath = Path.Combine(Path.GetDirectoryName(_storagePath), "lista_compras_keelix.md");
                    File.WriteAllText(mdPath, output, Encoding.UTF8);
                    Clipboard.SetText(output);
                    _events?.Record("KEELIX_SHOPPING_LIST", $"Lista exportada ({toBuy.Count} itens) e copiada para Clipboard.");
                    _lblStatusSummary.Text = $"INVENTÁRIO DESPENSA // Lista copiada para Clipboard e gravada em data/lista_compras_keelix.md ({toBuy.Count} itens)";
                }
                catch { }
            }
        }
        private void LoadItemsFromDisk()
        {
            _items.Clear();
            if (File.Exists(_storagePath))
            {
                try
                {
                    var loaded = JsonConvert.DeserializeObject<PantryItemEntry[]>(File.ReadAllText(_storagePath, Encoding.UTF8));
                    if (loaded != null) _items.AddRange(loaded);
                    return;
                }
                catch { }
            }
            // Seed alinhado com a tua lista real do To Do (Shopping)
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            _items.Add(new PantryItemEntry { Id = "td01", Artigo = "Café Solúvel Intenso Delta", Categoria = "Bebidas / Café", QuantidadeAtual = 1, StockMinimo = 1, Unidade = "un", MargemQuebraPct = 2, LojaPreferencial = "Pingo Doce", AtualizadoEm = now });
            _items.Add(new PantryItemEntry { Id = "td02", Artigo = "Café Intenso Pingo Doce", Categoria = "Bebidas / Café", QuantidadeAtual = 0, StockMinimo = 1, Unidade = "un", MargemQuebraPct = 2, LojaPreferencial = "Pingo Doce", AtualizadoEm = now });
            _items.Add(new PantryItemEntry { Id = "td03", Artigo = "Azeite", Categoria = "Temperos & Óleos", QuantidadeAtual = 0.5, StockMinimo = 1, Unidade = "L", MargemQuebraPct = 5, LojaPreferencial = "Pingo Doce", AtualizadoEm = now });
            _items.Add(new PantryItemEntry { Id = "td04", Artigo = "Ovos", Categoria = "Laticínios", QuantidadeAtual = 4, StockMinimo = 6, Unidade = "un", MargemQuebraPct = 8, LojaPreferencial = "Pingo Doce", AtualizadoEm = now });
            _items.Add(new PantryItemEntry { Id = "td05", Artigo = "Iogurtes", Categoria = "Laticínios", QuantidadeAtual = 2, StockMinimo = 4, Unidade = "un", MargemQuebraPct = 5, LojaPreferencial = "Pingo Doce", AtualizadoEm = now });
            _items.Add(new PantryItemEntry { Id = "td06", Artigo = "Fiambre & Mortadela", Categoria = "Charcutaria / Talho", QuantidadeAtual = 1, StockMinimo = 2, Unidade = "un", MargemQuebraPct = 5, LojaPreferencial = "Pingo Doce", AtualizadoEm = now });
            _items.Add(new PantryItemEntry { Id = "td07", Artigo = "Cereais Vermelhos", Categoria = "Mercearia", QuantidadeAtual = 0, StockMinimo = 1, Unidade = "cx", MargemQuebraPct = 3, LojaPreferencial = "Pingo Doce", AtualizadoEm = now });
            _items.Add(new PantryItemEntry { Id = "td08", Artigo = "Grão-de-bico", Categoria = "Mercearia", QuantidadeAtual = 1, StockMinimo = 2, Unidade = "un", MargemQuebraPct = 3, LojaPreferencial = "Pingo Doce", AtualizadoEm = now });
            _items.Add(new PantryItemEntry { Id = "td09", Artigo = "Batatas, Cenouras & Feijão-verde", Categoria = "Frescos & Legumes", QuantidadeAtual = 1, StockMinimo = 2, Unidade = "kg", MargemQuebraPct = 10, LojaPreferencial = "Mercado", AtualizadoEm = now });
            _items.Add(new PantryItemEntry { Id = "td10", Artigo = "Bananas", Categoria = "Frescos & Legumes", QuantidadeAtual = 2, StockMinimo = 6, Unidade = "un", MargemQuebraPct = 10, LojaPreferencial = "Mercado", AtualizadoEm = now });
            _items.Add(new PantryItemEntry { Id = "td11", Artigo = "Tamão Lavatório", Categoria = "Higiene / Casa", QuantidadeAtual = 0, StockMinimo = 1, Unidade = "un", MargemQuebraPct = 0, LojaPreferencial = "Drogaria / Ferragens", AtualizadoEm = now });
            SaveItemsToDisk();
        }
        private void SaveItemsToDisk()
        {
            try
            {
                string dir = Path.GetDirectoryName(_storagePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(_storagePath, JsonConvert.SerializeObject(_items, Formatting.Indented), Encoding.UTF8);
            }
            catch { }
        }
    }
    public sealed class PantryItemEntry
    {
        public string Id { get; set; }
        public string Artigo { get; set; }
        public string Categoria { get; set; }
        public double QuantidadeAtual { get; set; }
        public double StockMinimo { get; set; }
        public string Unidade { get; set; }
        public double MargemQuebraPct { get; set; }
        public string LojaPreferencial { get; set; }
        public string AtualizadoEm { get; set; }
    }
}
