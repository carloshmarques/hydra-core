using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Hydra.Kernel;

namespace Hydra
{
    public partial class OmeuDiaView : UserControl
    {
        private readonly string _sqlitePath;
        private readonly HydraNotifyService _notify;
        private readonly Color _accent = Color.FromArgb(95, 195, 225);

        private ListBox _lstEntradas;
        private TextBox _txtAssunto;
        private TextBox _txtTopicos;
        private TextBox _txtFraseDia;
        private TextBox _txtProposito;
        private TextBox _txtSignificado;
        private TextBox _txtExemplo;
        private ComboBox _cmbConclusao;
        private RichTextBox _rtbSupplemental;
        private TextBox _txtNovaAdenda;
        private int _selectedEntradaId = -1;

        public OmeuDiaView(string vaultOrDataDir, HydraNotifyService notify = null)
        {
            _sqlitePath = new HostDriverService().SqlitePath;

            _notify = notify;

            this.Dock = DockStyle.Fill;
            this.BackColor = Color.Black;
            this.ForeColor = Color.FromArgb(230, 235, 240);

            BuildLayout();
            EnsureTableExists();
            LoadEntries();
        }

        private void BuildLayout()
        {
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.Black,
                Padding = new Padding(8, 6, 8, 4)
            };
            pnlHeader.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(40, _accent), 1))
                    e.Graphics.DrawLine(pen, 8, pnlHeader.Height - 1, pnlHeader.Width - 8, pnlHeader.Height - 1);
            };

            var lblTitle = new Label
            {
                Text = "CAPTAIN'S LOG // O MEU DIA (CODICE: LOG)",
                Font = new Font("Consolas", 10.5F, FontStyle.Bold),
                ForeColor = _accent,
                AutoSize = true,
                Location = new Point(8, 8)
            };

            var btnNovo = new Button
            {
                Text = "+ NOVA ENTRADA",
                Width = 135,
                Height = 24,
                Dock = DockStyle.Right,
                FlatStyle = FlatStyle.Flat,
                ForeColor = _accent,
                BackColor = Color.Black,
                Font = new Font("Consolas", 8.2F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnNovo.FlatAppearance.BorderColor = _accent;
            btnNovo.Click += (s, e) => ClearFormForNewEntry();

            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(btnNovo);

            // Coluna Esquerda: Linha Temporal de Entradas
            var pnlLeft = new Panel
            {
                Dock = DockStyle.Left,
                Width = 280,
                BackColor = Color.Black,
                Padding = new Padding(8, 10, 10, 8)
            };
            pnlLeft.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(35, _accent), 1))
                    e.Graphics.DrawLine(pen, pnlLeft.Width - 1, 8, pnlLeft.Width - 1, pnlLeft.Height - 8);
            };

            var lblListHdr = new Label
            {
                Text = "CRONOLOGIA RECENTE",
                Font = new Font("Consolas", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(130, 150, 170),
                Dock = DockStyle.Top,
                Height = 20
            };

            _lstEntradas = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Black,
                ForeColor = Color.FromArgb(225, 230, 238),
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 8.8F, FontStyle.Regular),
                ItemHeight = 22
            };
            _lstEntradas.SelectedIndexChanged += (s, e) => OnEntrySelected();

            pnlLeft.Controls.Add(_lstEntradas);
            pnlLeft.Controls.Add(lblListHdr);

            // Coluna Direita: Editor Orgânico + Adendas Supplemental
            var pnlRight = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Black,
                Padding = new Padding(14, 10, 12, 8),
                AutoScroll = true
            };

            int y = 6;
            _txtAssunto = AddLabeledInput(pnlRight, "ASSUNTO / EVENTO PRINCIPAL:", ref y, 24);
            _txtTopicos = AddLabeledInput(pnlRight, "TÓPICOS & CATEGORIAS (SEPARADOS POR |):", ref y, 24);
            _txtFraseDia = AddLabeledInput(pnlRight, "FRASE DO DIA / INSIGHT:", ref y, 24);
            _txtProposito = AddLabeledInput(pnlRight, "PROPÓSITO:", ref y, 22);
            _txtSignificado = AddLabeledInput(pnlRight, "SIGNIFICADO:", ref y, 22);
            _txtExemplo = AddLabeledInput(pnlRight, "EXEMPLO DE USO / AÇÃO:", ref y, 22);

            var lblConc = new Label
            {
                Text = "ESTADO / CONCLUSÃO:",
                Font = new Font("Consolas", 8F, FontStyle.Bold),
                ForeColor = _accent,
                Location = new Point(4, y),
                AutoSize = true
            };
            pnlRight.Controls.Add(lblConc);
            y += 18;

            _cmbConclusao = new ComboBox
            {
                Location = new Point(4, y),
                Width = 260,
                BackColor = Color.FromArgb(14, 18, 24),
                ForeColor = Color.WhiteSmoke,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Consolas", 9F, FontStyle.Regular)
            };
            _cmbConclusao.Items.AddRange(new object[] { "Em curso", "Concluído", "Pendente / Seguimento", "Noite em branco" });
            _cmbConclusao.SelectedIndex = 0;

            var btnGuardar = new Button
            {
                Text = "GRAVAR REGISTO",
                Location = new Point(280, y - 1),
                Width = 150,
                Height = 25,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Black,
                ForeColor = Color.MediumSpringGreen,
                Font = new Font("Consolas", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnGuardar.FlatAppearance.BorderColor = Color.MediumSpringGreen;
            btnGuardar.Click += (s, e) => SaveCurrentEntry();

            pnlRight.Controls.Add(_cmbConclusao);
            pnlRight.Controls.Add(btnGuardar);
            y += 34;

            // Secção Captain's Log, Supplemental
            var lblSupp = new Label
            {
                Text = "CAPTAIN'S LOG, SUPPLEMENTAL (ADENDAS CRONOLÓGICAS IMUTÁVEIS):",
                Font = new Font("Consolas", 8F, FontStyle.Bold),
                ForeColor = Color.Gold,
                Location = new Point(4, y),
                AutoSize = true
            };
            pnlRight.Controls.Add(lblSupp);
            y += 18;

            _rtbSupplemental = new RichTextBox
            {
                Location = new Point(4, y),
                Width = 560,
                Height = 68,
                BackColor = Color.FromArgb(10, 14, 20),
                ForeColor = Color.FromArgb(215, 220, 228),
                BorderStyle = BorderStyle.FixedSingle,
                ReadOnly = true,
                Font = new Font("Consolas", 8.5F, FontStyle.Regular)
            };
            pnlRight.Controls.Add(_rtbSupplemental);
            y += 74;

            _txtNovaAdenda = new TextBox
            {
                Location = new Point(4, y),
                Width = 420,
                BackColor = Color.FromArgb(14, 18, 24),
                ForeColor = Color.WhiteSmoke,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 8.8F, FontStyle.Regular)
            };

            var btnAddAdenda = new Button
            {
                Text = "+ ADENDA",
                Location = new Point(432, y - 1),
                Width = 132,
                Height = 23,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Black,
                ForeColor = Color.Gold,
                Font = new Font("Consolas", 8.2F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAddAdenda.FlatAppearance.BorderColor = Color.Gold;
            btnAddAdenda.Click += (s, e) => AppendSupplementalNote();

            pnlRight.Controls.Add(_txtNovaAdenda);
            pnlRight.Controls.Add(btnAddAdenda);

            this.Controls.Add(pnlRight);
            this.Controls.Add(pnlLeft);
            this.Controls.Add(pnlHeader);
        }

        private TextBox AddLabeledInput(Panel parent, string labelText, ref int y, int height)
        {
            var lbl = new Label
            {
                Text = labelText,
                Font = new Font("Consolas", 7.8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(140, 165, 190),
                Location = new Point(4, y),
                AutoSize = true
            };
            parent.Controls.Add(lbl);
            y += 16;

            var txt = new TextBox
            {
                Location = new Point(4, y),
                Width = 560,
                Height = height,
                BackColor = Color.FromArgb(12, 16, 22),
                ForeColor = Color.WhiteSmoke,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9F, FontStyle.Regular)
            };
            parent.Controls.Add(txt);
            y += height + 8;
            return txt;
        }

        private void EnsureTableExists()
        {
            if (!File.Exists(_sqlitePath)) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
               
string sql = @"
CREATE TABLE IF NOT EXISTS o_meu_dia (
entrada_id INTEGER PRIMARY KEY AUTOINCREMENT,
utilizador_id INTEGER NOT NULL DEFAULT 1,
codigo_codice TEXT DEFAULT 'LOG',
codigo_dossier TEXT,
data_entrada TEXT NOT NULL,
assunto TEXT NOT NULL,
topicos TEXT,
entradas_suplementares TEXT,
conclusao TEXT,
frase_do_dia TEXT,
proposito TEXT,
significado TEXT,
exemplo_de_uso TEXT
);";
                using (var cmd = new SQLiteCommand(sql, conn))
                    cmd.ExecuteNonQuery();
            }
        }
        private sealed class LogListItem
        {
            public int Id { get; set; }
            public string Display { get; set; }
            public override string ToString() => Display;
        }
        private void LoadEntries()
        {
            _lstEntradas.Items.Clear();
            if (!File.Exists(_sqlitePath)) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                string sql = "SELECT entrada_id, data_entrada, assunto FROM o_meu_dia ORDER BY data_entrada DESC, entrada_id DESC;";
                using (var cmd = new SQLiteCommand(sql, conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int id = Convert.ToInt32(r["entrada_id"]);
                        string dt = r["data_entrada"]?.ToString() ?? "";
                        string ass = r["assunto"]?.ToString() ?? "";
                        _lstEntradas.Items.Add(new LogListItem { Id = id, Display = $"[{dt}] {ass}" });
                    }
                }
            }
            if (_lstEntradas.Items.Count > 0)
                _lstEntradas.SelectedIndex = 0;
        }
        private void OnEntrySelected()
        {
            if (!(_lstEntradas.SelectedItem is LogListItem item) || !File.Exists(_sqlitePath)) return;
            _selectedEntradaId = item.Id;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                string sql = "SELECT * FROM o_meu_dia WHERE entrada_id = @id LIMIT 1;";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", _selectedEntradaId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            _txtAssunto.Text = r["assunto"]?.ToString() ?? "";
                            _txtTopicos.Text = r["topicos"]?.ToString() ?? "";
                            _txtFraseDia.Text = r["frase_do_dia"]?.ToString() ?? "";
                            _txtProposito.Text = r["proposito"]?.ToString() ?? "";
                            _txtSignificado.Text = r["significado"]?.ToString() ?? "";
                            _txtExemplo.Text = r["exemplo_de_uso"]?.ToString() ?? "";
                            _cmbConclusao.Text = r["conclusao"]?.ToString() ?? "Em curso";
                            _rtbSupplemental.Text = r["entradas_suplementares"]?.ToString() ?? "";
                        }
                    }
                }
            }
        }
        private void ClearFormForNewEntry()
        {
            _selectedEntradaId = -1;
            _lstEntradas.ClearSelected();
            _txtAssunto.Clear();
            _txtTopicos.Clear();
            _txtFraseDia.Clear();
            _txtProposito.Clear();
            _txtSignificado.Clear();
            _txtExemplo.Clear();
            _rtbSupplemental.Clear();
            _cmbConclusao.SelectedIndex = 0;
            _txtAssunto.Focus();
        }
        private void SaveCurrentEntry()
        {
            if (string.IsNullOrWhiteSpace(_txtAssunto.Text))
            {
                _notify?.Push("CAPTAIN'S LOG", "Preenche o Assunto antes de gravar.", HydraNoticeLevel.Warning);
                return;
            }
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                if (_selectedEntradaId < 0)
                {
                    string sql = @"
INSERT INTO o_meu_dia (utilizador_id, codigo_codice, data_entrada, assunto, topicos, conclusao, frase_do_dia, proposito, significado, exemplo_de_uso, entradas_suplementares)
VALUES (1, 'LOG', @dt, @ass, @top, @conc, @frase, @prop, @sig, @ex, '');";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                        cmd.Parameters.AddWithValue("@ass", _txtAssunto.Text.Trim());
                        cmd.Parameters.AddWithValue("@top", _txtTopicos.Text.Trim());
                        cmd.Parameters.AddWithValue("@conc", _cmbConclusao.Text.Trim());
                        cmd.Parameters.AddWithValue("@frase", _txtFraseDia.Text.Trim());
                        cmd.Parameters.AddWithValue("@prop", _txtProposito.Text.Trim());
                        cmd.Parameters.AddWithValue("@sig", _txtSignificado.Text.Trim());
                        cmd.Parameters.AddWithValue("@ex", _txtExemplo.Text.Trim());
                        cmd.ExecuteNonQuery();
                    }
                }
                else
                {
                    string sql = @"
UPDATE o_meu_dia
SET assunto = @ass, topicos = @top, conclusao = @conc, frase_do_dia = @frase,
proposito = @prop, significado = @sig, exemplo_de_uso = @ex
WHERE entrada_id = @id;";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ass", _txtAssunto.Text.Trim());
                        cmd.Parameters.AddWithValue("@top", _txtTopicos.Text.Trim());
                        cmd.Parameters.AddWithValue("@conc", _cmbConclusao.Text.Trim());
                        cmd.Parameters.AddWithValue("@frase", _txtFraseDia.Text.Trim());
                        cmd.Parameters.AddWithValue("@prop", _txtProposito.Text.Trim());
                        cmd.Parameters.AddWithValue("@sig", _txtSignificado.Text.Trim());
                        cmd.Parameters.AddWithValue("@ex", _txtExemplo.Text.Trim());
                        cmd.Parameters.AddWithValue("@id", _selectedEntradaId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            _notify?.Push("CAPTAIN'S LOG", "Entrada gravada em _app/_data/vault/kernel.sqlite.", HydraNoticeLevel.Success);

            LoadEntries();
        }
        private void AppendSupplementalNote()
        {
            if (_selectedEntradaId < 0 || string.IsNullOrWhiteSpace(_txtNovaAdenda.Text)) return;
            string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            string linha = $"Captain's Log, Supplemental ({stamp}): {_txtNovaAdenda.Text.Trim()}";
            string atualizado = string.IsNullOrWhiteSpace(_rtbSupplemental.Text)
            ? linha
            : _rtbSupplemental.Text.TrimEnd() + Environment.NewLine + linha;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                string sql = "UPDATE o_meu_dia SET entradas_suplementares = @supp WHERE entrada_id = @id;";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@supp", atualizado);
                    cmd.Parameters.AddWithValue("@id", _selectedEntradaId);
                    cmd.ExecuteNonQuery();
                }
            }
            _rtbSupplemental.Text = atualizado;
            _txtNovaAdenda.Clear();
            _notify?.Push("SUPPLEMENTAL LOG", "Adenda cronológica acrescentada.", HydraNoticeLevel.Info);
        }
    }
}