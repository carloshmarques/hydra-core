using System;
using System.Data;
using System.Data.SQLite;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Hydra.Kernel;

namespace Hydra
{
    public partial class FinancasView : UserControl
    {
        private readonly EventHorizonService _events;
        private readonly string _sqlitePath;
        private long _userId = 1;
        private static readonly CultureInfo PtCulture = new CultureInfo("pt-PT");

        private Label _lblSaldoHeader;
        private Label _lblStatus;
        private TabControl _tabs;

        // IDs selecionados para edição in-place (sem apagar)
        private long? _selectedMovId = null;
        private long? _selectedRecId = null;
        private long? _selectedContaId = null;
        private long? _selectedEntId = null;

        // Tab 1: Ledger & Movimentos
        private DateTimePicker _dtpMovData;
        private ComboBox _cmbMovTipo, _cmbMovConta, _cmbMovEntidade, _cmbMovCategoria, _cmbMovMetodo;
        private TextBox _txtMovDocRef, _txtMovDescricao, _txtMovValor, _txtMovTalao;
        private DataGridView _gridMovimentos;

        // Tab 2: Receitas & Atividades (PSI / Rendimentos)
        private TextBox _txtRecTitulo, _txtRecValorPrev, _txtRecDiaPrev, _txtRecNotas;
        private ComboBox _cmbRecEntidade, _cmbRecContaDestino, _cmbRecCategoria, _cmbRecPeriodicidade, _cmbRecEstado;
        private DataGridView _gridReceitas;

        // Tab 3: Contas & Mercadorias Monetárias
        private TextBox _txtContaNome, _txtContaBanco, _txtContaIban, _txtContaSaldoInicial, _txtContaReservaMin, _txtContaNotas;
        private ComboBox _cmbContaTipo, _cmbContaEstado;
        private DataGridView _gridContas;

        // Tab 4: Entidades & Contactos
        private TextBox _txtEntNome, _txtEntNif, _txtEntTelefone, _txtEntEmail, _txtEntMorada, _txtEntContacto, _txtEntIban, _txtEntNotas;
        private ComboBox _cmbEntTipo;
        private DataGridView _gridEntidades;

        public FinancasView(EventHorizonService events = null)
        {
            _events = events;
            _sqlitePath = new HostDriverService().SqlitePath;

            this.Dock = DockStyle.Fill;
            this.BackColor = Color.FromArgb(10, 12, 16);
            this.ForeColor = Color.FromArgb(220, 228, 238);
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            EnsureFinanceTablesAndSeed();
            BuildLayout();
            LoadAllFinanceData();
        }

        private void EnsureFinanceTablesAndSeed()
        {
            if (!File.Exists(_sqlitePath)) return;

            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();

                using (var uCmd = new SQLiteCommand("SELECT utilizador_id FROM utilizadores ORDER BY utilizador_id ASC LIMIT 1;", conn))
                {
                    object val = uCmd.ExecuteScalar();
                    if (val != null && val != DBNull.Value)
                        _userId = Convert.ToInt64(val);
                }

                string sqlContas = @"
                    CREATE TABLE IF NOT EXISTS financas_contas (
                        conta_id          INTEGER PRIMARY KEY AUTOINCREMENT,
                        utilizador_id     INTEGER NOT NULL,
                        nome_conta        TEXT NOT NULL,
                        tipo_conta        TEXT NOT NULL,
                        entidade_bancaria TEXT,
                        iban_ou_ref       TEXT,
                        saldo_inicial     REAL DEFAULT 0,
                        reserva_minima    REAL DEFAULT 0,
                        ativo             INTEGER DEFAULT 1,
                        notas             TEXT,
                        created_at        TEXT,
                        FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id)
                    );";

                string sqlEntidades = @"
                    CREATE TABLE IF NOT EXISTS financas_entidades (
                        entidade_id     INTEGER PRIMARY KEY AUTOINCREMENT,
                        utilizador_id   INTEGER NOT NULL,
                        nome_entidade   TEXT NOT NULL,
                        tipo_entidade   TEXT NOT NULL,
                        nif_entidade    TEXT,
                        telefone        TEXT,
                        email           TEXT,
                        morada          TEXT,
                        contacto_pessoa TEXT,
                        iban_entidade   TEXT,
                        notas           TEXT,
                        created_at      TEXT,
                        FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id)
                    );";

                string sqlReceitas = @"
                    CREATE TABLE IF NOT EXISTS financas_receitas_origens (
                        origem_id           INTEGER PRIMARY KEY AUTOINCREMENT,
                        utilizador_id       INTEGER NOT NULL,
                        entidade_id         INTEGER,
                        conta_destino_id    INTEGER,
                        titulo_receita      TEXT NOT NULL,
                        categoria_atividade TEXT,
                        valor_previsto      REAL DEFAULT 0,
                        periodicidade       TEXT,
                        dia_previsto        INTEGER DEFAULT 8,
                        ativo               INTEGER DEFAULT 1,
                        notas               TEXT,
                        created_at          TEXT,
                        FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id)
                    );";

                string sqlMovs = @"
                    CREATE TABLE IF NOT EXISTS financas_movimentos (
                        movimento_id   INTEGER PRIMARY KEY AUTOINCREMENT,
                        utilizador_id  INTEGER NOT NULL,
                        conta_id       INTEGER,
                        entidade_id    INTEGER,
                        data_movimento TEXT NOT NULL,
                        tipo           TEXT NOT NULL,
                        categoria      TEXT,
                        metodo_pagamento TEXT,
                        doc_ref        TEXT,
                        descricao      TEXT,
                        valor          REAL NOT NULL,
                        anexo_path     TEXT,
                        created_at     TEXT,
                        FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id)
                    );";

                using (var c1 = new SQLiteCommand(sqlContas, conn)) c1.ExecuteNonQuery();
                using (var c2 = new SQLiteCommand(sqlEntidades, conn)) c2.ExecuteNonQuery();
                using (var c3 = new SQLiteCommand(sqlReceitas, conn)) c3.ExecuteNonQuery();
                using (var c4 = new SQLiteCommand(sqlMovs, conn)) c4.ExecuteNonQuery();

                TryAddColumn(conn, "financas_contas", "reserva_minima", "REAL DEFAULT 0");
                TryAddColumn(conn, "financas_entidades", "morada", "TEXT");
                TryAddColumn(conn, "financas_entidades", "iban_entidade", "TEXT");
                TryAddColumn(conn, "financas_movimentos", "metodo_pagamento", "TEXT");
                TryAddColumn(conn, "financas_movimentos", "doc_ref", "TEXT");

                long countContas = Convert.ToInt64(new SQLiteCommand($"SELECT COUNT(*) FROM financas_contas WHERE utilizador_id={_userId};", conn).ExecuteScalar());
                if (countContas == 0)
                {
                    string ibanPerfil = "";
                    string bancoPerfil = "Banco CTT";
                    try
                    {
                        using (var mCmd = new SQLiteCommand($"SELECT iban_principal, entidade_bancaria FROM utilizador_dados_mecanograficos WHERE utilizador_id={_userId} LIMIT 1;", conn))
                        using (var mr = mCmd.ExecuteReader())
                        {
                            if (mr.Read())
                            {
                                ibanPerfil = mr["iban_principal"]?.ToString() ?? "";
                                if (!string.IsNullOrWhiteSpace(mr["entidade_bancaria"]?.ToString()))
                                    bancoPerfil = mr["entidade_bancaria"].ToString();
                            }
                        }
                    }
                    catch { }

                    string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    using (var insC1 = new SQLiteCommand("INSERT INTO financas_contas (utilizador_id, nome_conta, tipo_conta, entidade_bancaria, iban_ou_ref, saldo_inicial, reserva_minima, ativo, notas, created_at) VALUES (@u, @n, 'Conta à Ordem', @b, @iban, 0, 0, 1, 'Conta bancária principal sincronizada com o Perfil', @dt);", conn))
                    {
                        insC1.Parameters.AddWithValue("@u", _userId);
                        insC1.Parameters.AddWithValue("@n", bancoPerfil);
                        insC1.Parameters.AddWithValue("@b", bancoPerfil);
                        insC1.Parameters.AddWithValue("@iban", ibanPerfil);
                        insC1.Parameters.AddWithValue("@dt", now);
                        insC1.ExecuteNonQuery();
                    }

                    using (var insC2 = new SQLiteCommand("INSERT INTO financas_contas (utilizador_id, nome_conta, tipo_conta, entidade_bancaria, iban_ou_ref, saldo_inicial, reserva_minima, ativo, notas, created_at) VALUES (@u, 'Carteira Física (Numerário)', 'Numerário / Cash', 'Próprio', 'CASH-01', 0, 0, 1, 'Dinheiro físico em carteira / reserva doméstica', @dt);", conn))
                    {
                        insC2.Parameters.AddWithValue("@u", _userId);
                        insC2.Parameters.AddWithValue("@dt", now);
                        insC2.ExecuteNonQuery();
                    }
                }
            }
        }
        private static void TryAddColumn(SQLiteConnection conn, string table, string col, string def)
        {
            try
            {
                using (var cmd = new SQLiteCommand($"ALTER TABLE [{table}] ADD COLUMN [{col}] {def};", conn))
                    cmd.ExecuteNonQuery();
            }
            catch { }
        }
        private void BuildLayout()
        {
            var pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.FromArgb(12, 16, 22),
                Padding = new Padding(16, 10, 16, 10)
            };
            var lblTitle = new Label
            {
                Text = "DOM_FIN // INVENTÁRIO MONETÁRIO, RECEITAS (PSI) & ENTIDADES",
                Font = new Font("Consolas", 11.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(95, 195, 225),
                Location = new Point(16, 16),
                AutoSize = true
            };
            _lblSaldoHeader = new Label
            {
                Font = new Font("Consolas", 11F, FontStyle.Bold),
                ForeColor = Color.MediumSpringGreen,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AutoSize = true,
                Location = new Point(pnlTop.Width - 380, 16),
                Text = "SALDO GLOBAL: 0,00 €"
            };
            pnlTop.Controls.AddRange(new Control[] { lblTitle, _lblSaldoHeader });
            _lblStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                BackColor = Color.FromArgb(10, 14, 18),
                ForeColor = Color.Gold,
                Font = new Font("Consolas", 9F, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                Text = "Clique numa linha de qualquer grelha para carregar os dados acima e editar sem apagar."
            };
            _tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            var tab1 = new TabPage("1. Ledger & Movimentos") { BackColor = Color.FromArgb(10, 13, 18), ForeColor = Color.WhiteSmoke };
            var tab2 = new TabPage("2. Receitas & Atividades (PSI)") { BackColor = Color.FromArgb(10, 13, 18), ForeColor = Color.WhiteSmoke };
            var tab3 = new TabPage("3. Contas & Mercadorias") { BackColor = Color.FromArgb(10, 13, 18), ForeColor = Color.WhiteSmoke };
            var tab4 = new TabPage("4. Entidades & Contactos") { BackColor = Color.FromArgb(10, 13, 18), ForeColor = Color.WhiteSmoke };
            BuildTabLedger(tab1);
            BuildTabReceitas(tab2);
            BuildTabContas(tab3);
            BuildTabEntidades(tab4);
            _tabs.TabPages.AddRange(new[] { tab1, tab2, tab3, tab4 });
            this.Controls.Add(_tabs);
            this.Controls.Add(pnlTop);
            this.Controls.Add(_lblStatus);
        }
        private void BuildTabLedger(TabPage tab)
        {
            var pnlForm = new Panel { Dock = DockStyle.Top, Height = 162, BackColor = Color.FromArgb(14, 18, 25), Padding = new Padding(12, 8, 12, 8) };
            AddMiniLabel(pnlForm, "Data:", 12, 8);
            _dtpMovData = new DateTimePicker { Location = new Point(12, 24), Width = 112, Format = DateTimePickerFormat.Short };
            pnlForm.Controls.Add(_dtpMovData);
            _cmbMovTipo = MakeLabeledCombo(pnlForm, "Tipo:", 132, 8, 118, new[] { "Receita (+)", "Despesa (-)" }, isDropDownList: true);
            _cmbMovConta = MakeLabeledCombo(pnlForm, "Conta / Mercadoria:", 258, 8, 185, null, isDropDownList: true);
            _cmbMovEntidade = MakeLabeledCombo(pnlForm, "Entidade / Origem:", 451, 8, 205, null, isDropDownList: false);
            _cmbMovCategoria = MakeLabeledCombo(pnlForm, "Categoria / Atividade:", 664, 8, 190, new[]
            {
"Prestação Social (PSI)",
"Supermercado / Alimentação",
"Habitação / Energia / Água",
"Saúde / Farmácia",
"Transportes / Deslocações",
"Comunicações / Software",
"Atividade / Projeto",
"Outros"
}, isDropDownList: false);
            _cmbMovMetodo = MakeLabeledCombo(pnlForm, "Meio Pagamento:", 862, 8, 150, new[]
            {
"Cartão Multibanco",
"Transferência / IBAN",
"Numerário / Cash",
"Débito Direto",
"MB Way",
"Outro"
}, isDropDownList: false);
            _txtMovDescricao = MakeLabeledTextBox(pnlForm, "Descrição / Memorando:", 12, 54, 310);
            _txtMovDocRef = MakeLabeledTextBox(pnlForm, "N.º Fatura / Talão / Ref.:", 330, 54, 155);
            _txtMovValor = MakeLabeledTextBox(pnlForm, "Valor (€):", 493, 54, 105);
            _txtMovTalao = MakeLabeledTextBox(pnlForm, "Comprovativo Anexo (PDF/IMG):", 606, 54, 325);
            var btnBrowse = CreateActionBtn("...", Color.FromArgb(95, 195, 225), 34);
            btnBrowse.Location = new Point(935, 69);
            btnBrowse.Height = 24;
            btnBrowse.Click += (s, e) =>
            {
                string faturasDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "OneDrive", "Documents", "Sistema", "Utilizadores", "USR-001", "Faturas");
                if (!Directory.Exists(faturasDir))
                    faturasDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

                using (var ofd = new OpenFileDialog
                {
                    Title = "Selecionar Fatura / Comprovativo (Indexa localização + BKP)",
                    InitialDirectory = faturasDir,
                    Filter = "Todos os Ficheiros|*.*|PDF e Imagens|*.pdf;*.png;*.jpg;*.jpeg"
                })
                {
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                    {
                        _txtMovTalao.Text = ofd.FileName;
                        try
                        {
                            string bkpFaturas = Directory.Exists(@"D:\")
                                ? @"D:\HydraBackups\USR-001\Faturas"
                                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HydraOS", "Docs", "BKP", "USR-001", "Faturas");
                            Directory.CreateDirectory(bkpFaturas);
                            File.Copy(ofd.FileName, Path.Combine(bkpFaturas, Path.GetFileName(ofd.FileName)), true);

                            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
                            {
                                conn.Open();
                                using (var cx = new SQLiteCommand("INSERT OR IGNORE INTO codex (code, category, name, entry_prefix, regex_pattern, description) VALUES ('DOC-FIN', 'DOCUMENT', 'Fatura ou Comprovativo Financeiro', 'DOC-FIN-', '^DOC-FIN-[0-9]{4}$', 'Comprovativos e faturas do domínio Finanças');", conn))
                                    cx.ExecuteNonQuery();

                                int nextNum = Convert.ToInt32(new SQLiteCommand("SELECT COUNT(*) + 1 FROM office_docs WHERE domain_code='DOC-FIN';", conn).ExecuteScalar());
                                string docCode = $"DOC-FIN-{nextNum:D4}";
                                using (var ins = new SQLiteCommand("INSERT OR IGNORE INTO office_docs (domain_code, doc_code, title, target_path, exists_on_disk, verified_at) VALUES ('DOC-FIN', @c, @t, @p, 1, @dt);", conn))
                                {
                                    ins.Parameters.AddWithValue("@c", docCode);
                                    ins.Parameters.AddWithValue("@t", Path.GetFileNameWithoutExtension(ofd.FileName));
                                    ins.Parameters.AddWithValue("@p", ofd.FileName);
                                    ins.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                                    ins.ExecuteNonQuery();
                                }
                            }
                            _lblStatus.Text = "[OK] Fatura anexada, indexada em office_docs (DOC-FIN) e copiada para BKP.";
                            _lblStatus.ForeColor = Color.MediumSpringGreen;
                        }
                        catch { }
                    }
                }
            };

            var btnOpenAnexo = CreateActionBtn("Ver", Color.Gold, 42);
            btnOpenAnexo.Location = new Point(972, 69);
            btnOpenAnexo.Height = 24;
            btnOpenAnexo.Click += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(_txtMovTalao.Text) && File.Exists(_txtMovTalao.Text))
                    Process.Start(new ProcessStartInfo(_txtMovTalao.Text) { UseShellExecute = true });
            };
            var btnAddMov = CreateActionBtn("+ Novo Movimento", Color.MediumSpringGreen, 155);
            btnAddMov.Location = new Point(12, 114);
            btnAddMov.Height = 28;
            btnAddMov.Click += (s, e) => SaveMovimento(isUpdate: false);
            var btnUpdMov = CreateActionBtn("Atualizar Selecionado", Color.FromArgb(95, 195, 225), 175);
            btnUpdMov.Location = new Point(175, 114);
            btnUpdMov.Height = 28;
            btnUpdMov.Click += (s, e) => SaveMovimento(isUpdate: true);
            var btnClearMov = CreateActionBtn("Limpar Campos", Color.Silver, 130);
            btnClearMov.Location = new Point(358, 114);
            btnClearMov.Height = 28;
            btnClearMov.Click += (s, e) => ClearMovInputs();
            var btnDelMov = CreateActionBtn("Remover Selecionado", Color.IndianRed, 160);
            btnDelMov.Location = new Point(496, 114);
            btnDelMov.Height = 28;
            btnDelMov.Click += (s, e) =>
            {
                DeleteRow(_gridMovimentos, "financas_movimentos", "movimento_id");
                ClearMovInputs();
            };
            pnlForm.Controls.AddRange(new Control[] { btnBrowse, btnOpenAnexo, btnAddMov, btnUpdMov, btnClearMov, btnDelMov });
            _gridMovimentos = CreateStyledGrid();
            _gridMovimentos.CellClick += GridMovimentos_CellClick;
            tab.Controls.Add(_gridMovimentos);
            tab.Controls.Add(pnlForm);
        }
        private void BuildTabReceitas(TabPage tab)
        {
            var pnlForm = new Panel { Dock = DockStyle.Top, Height = 162, BackColor = Color.FromArgb(14, 18, 25), Padding = new Padding(12, 8, 12, 8) };
            _txtRecTitulo = MakeLabeledTextBox(pnlForm, "Título da Receita / Atividade:", 12, 8, 240);
            _cmbRecEntidade = MakeLabeledCombo(pnlForm, "Entidade Pagadora:", 260, 8, 215, null, isDropDownList: false);
            _cmbRecContaDestino = MakeLabeledCombo(pnlForm, "Conta Destino (IBAN/Cash):", 483, 8, 200, null, isDropDownList: true);
            _cmbRecCategoria = MakeLabeledCombo(pnlForm, "Categoria / Atividade:", 691, 8, 180, new[] { "Prestações Sociais", "Pensão", "Atividade Técnica", "Reembolso", "Outro" }, isDropDownList: false);
            _cmbRecEstado = MakeLabeledCombo(pnlForm, "Estado:", 879, 8, 120, new[] { "Ativa", "Suspensa", "Concluída" }, isDropDownList: true);
            _txtRecValorPrev = MakeLabeledTextBox(pnlForm, "Valor Previsto (€):", 12, 54, 130);
            _cmbRecPeriodicidade = MakeLabeledCombo(pnlForm, "Periodicidade:", 150, 54, 135, new[] { "Mensal", "Pontual", "Trimestral", "Anual" }, isDropDownList: true);
            _txtRecDiaPrev = MakeLabeledTextBox(pnlForm, "Dia Mês:", 293, 54, 70);
            _txtRecDiaPrev.Text = "8";
            _txtRecNotas = MakeLabeledTextBox(pnlForm, "Notas / Enquadramento Legal:", 371, 54, 628);
            var btnAddRec = CreateActionBtn("+ Nova Origem", Color.MediumSpringGreen, 140);
            btnAddRec.Location = new Point(12, 114);
            btnAddRec.Height = 28;
            btnAddRec.Click += (s, e) => SaveReceitaOrigem(isUpdate: false);
            var btnUpdRec = CreateActionBtn("Atualizar Selecionada", Color.FromArgb(95, 195, 225), 170);
            btnUpdRec.Location = new Point(160, 114);
            btnUpdRec.Height = 28;
            btnUpdRec.Click += (s, e) => SaveReceitaOrigem(isUpdate: true);
            var btnLancarHoje = CreateActionBtn("Lançar Receita Hoje -> Ledger", Color.Gold, 205);
            btnLancarHoje.Location = new Point(338, 114);
            btnLancarHoje.Height = 28;
            btnLancarHoje.Click += BtnLancarReceitaSelecionada_Click;
            var btnClearRec = CreateActionBtn("Limpar", Color.Silver, 95);
            btnClearRec.Location = new Point(551, 114);
            btnClearRec.Height = 28;
            btnClearRec.Click += (s, e) => ClearRecInputs();
            var btnDelRec = CreateActionBtn("Remover", Color.IndianRed, 100);
            btnDelRec.Location = new Point(654, 114);
            btnDelRec.Height = 28;
            btnDelRec.Click += (s, e) =>
            {
                DeleteRow(_gridReceitas, "financas_receitas_origens", "origem_id");
                ClearRecInputs();
            };
            pnlForm.Controls.AddRange(new Control[] { btnAddRec, btnUpdRec, btnLancarHoje, btnClearRec, btnDelRec });
            _gridReceitas = CreateStyledGrid();
            _gridReceitas.CellClick += GridReceitas_CellClick;
            tab.Controls.Add(_gridReceitas);
            tab.Controls.Add(pnlForm);
        }
        private void BuildTabContas(TabPage tab)
        {
            var pnlForm = new Panel { Dock = DockStyle.Top, Height = 162, BackColor = Color.FromArgb(14, 18, 25), Padding = new Padding(12, 8, 12, 8) };
            _txtContaNome = MakeLabeledTextBox(pnlForm, "Nome da Conta / Carteira:", 12, 8, 210);
            _cmbContaTipo = MakeLabeledCombo(pnlForm, "Tipo:", 230, 8, 155, new[] { "Conta à Ordem", "Numerário / Cash", "Poupança", "Cartão Pré-Pago", "Outro" }, isDropDownList: true);
            _txtContaBanco = MakeLabeledTextBox(pnlForm, "Entidade Bancária:", 393, 8, 175);
            _txtContaIban = MakeLabeledTextBox(pnlForm, "IBAN / Referência:", 576, 8, 260);
            _cmbContaEstado = MakeLabeledCombo(pnlForm, "Estado:", 844, 8, 130, new[] { "Ativa", "Inativa" }, isDropDownList: true);
            _txtContaSaldoInicial = MakeLabeledTextBox(pnlForm, "Saldo Inicial (€):", 12, 54, 135);
            _txtContaReservaMin = MakeLabeledTextBox(pnlForm, "Reserva Mínima (€):", 155, 54, 135);
            _txtContaNotas = MakeLabeledTextBox(pnlForm, "Notas da Conta / Mercadoria:", 298, 54, 676);
            var btnAddConta = CreateActionBtn("+ Nova Conta", Color.MediumSpringGreen, 140);
            btnAddConta.Location = new Point(12, 114);
            btnAddConta.Height = 28;
            btnAddConta.Click += (s, e) => SaveConta(isUpdate: false);
            var btnUpdConta = CreateActionBtn("Atualizar Conta Selecionada", Color.FromArgb(95, 195, 225), 195);
            btnUpdConta.Location = new Point(160, 114);
            btnUpdConta.Height = 28;
            btnUpdConta.Click += (s, e) => SaveConta(isUpdate: true);
            var btnClearConta = CreateActionBtn("Limpar", Color.Silver, 95);
            btnClearConta.Location = new Point(363, 114);
            btnClearConta.Height = 28;
            btnClearConta.Click += (s, e) => ClearContaInputs();
            var btnDelConta = CreateActionBtn("Remover", Color.IndianRed, 100);
            btnDelConta.Location = new Point(466, 114);
            btnDelConta.Height = 28;
            btnDelConta.Click += (s, e) =>
            {
                DeleteRow(_gridContas, "financas_contas", "conta_id");
                ClearContaInputs();
            };
            pnlForm.Controls.AddRange(new Control[] { btnAddConta, btnUpdConta, btnClearConta, btnDelConta });
            _gridContas = CreateStyledGrid();
            _gridContas.CellClick += GridContas_CellClick;
            tab.Controls.Add(_gridContas);
            tab.Controls.Add(pnlForm);
        }
        private void BuildTabEntidades(TabPage tab)
        {
            var pnlForm = new Panel { Dock = DockStyle.Top, Height = 162, BackColor = Color.FromArgb(14, 18, 25), Padding = new Padding(12, 8, 12, 8) };
            _txtEntNome = MakeLabeledTextBox(pnlForm, "Nome da Entidade:", 12, 8, 230);
            _cmbEntTipo = MakeLabeledCombo(pnlForm, "Tipo de Entidade:", 250, 8, 165, new[] { "Pagador / Estado", "Banco", "Fornecedor / Comércio", "Serviço / Saúde", "Contacto / Pessoa", "Outro" }, isDropDownList: false);
            _txtEntNif = MakeLabeledTextBox(pnlForm, "NIF:", 423, 8, 115);
            _txtEntTelefone = MakeLabeledTextBox(pnlForm, "Telefone:", 546, 8, 125);
            _txtEntEmail = MakeLabeledTextBox(pnlForm, "E-mail:", 679, 8, 295);
            _txtEntContacto = MakeLabeledTextBox(pnlForm, "Pessoa / Balcão Contacto:", 12, 54, 210);
            _txtEntIban = MakeLabeledTextBox(pnlForm, "IBAN da Entidade (opcional):", 230, 54, 230);
            _txtEntMorada = MakeLabeledTextBox(pnlForm, "Morada / Localidade:", 468, 54, 240);
            _txtEntNotas = MakeLabeledTextBox(pnlForm, "Notas / Atividade:", 716, 54, 258);
            var btnAddEnt = CreateActionBtn("+ Nova Entidade", Color.MediumSpringGreen, 145);
            btnAddEnt.Location = new Point(12, 114);
            btnAddEnt.Height = 28;
            btnAddEnt.Click += (s, e) => SaveEntidade(isUpdate: false);
            var btnUpdEnt = CreateActionBtn("Atualizar Entidade Selecionada", Color.FromArgb(95, 195, 225), 210);
            btnUpdEnt.Location = new Point(165, 114);
            btnUpdEnt.Height = 28;
            btnUpdEnt.Click += (s, e) => SaveEntidade(isUpdate: true);
            var btnClearEnt = CreateActionBtn("Limpar", Color.Silver, 95);
            btnClearEnt.Location = new Point(383, 114);
            btnClearEnt.Height = 28;
            btnClearEnt.Click += (s, e) => ClearEntInputs();
            var btnDelEnt = CreateActionBtn("Remover", Color.IndianRed, 100);
            btnDelEnt.Location = new Point(486, 114);
            btnDelEnt.Height = 28;
            btnDelEnt.Click += (s, e) =>
            {
                DeleteRow(_gridEntidades, "financas_entidades", "entidade_id");
                ClearEntInputs();
            };
            pnlForm.Controls.AddRange(new Control[] { btnAddEnt, btnUpdEnt, btnClearEnt, btnDelEnt });
            _gridEntidades = CreateStyledGrid();
            _gridEntidades.CellClick += GridEntidades_CellClick;
            tab.Controls.Add(_gridEntidades);
            tab.Controls.Add(pnlForm);
        }
        private void LoadAllFinanceData()
        {
            if (!File.Exists(_sqlitePath)) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                _cmbMovConta.Items.Clear();
                _cmbRecContaDestino.Items.Clear();
                using (var cCmd = new SQLiteCommand($"SELECT conta_id, nome_conta FROM financas_contas WHERE utilizador_id={_userId} ORDER BY conta_id ASC;", conn))
                using (var cr = cCmd.ExecuteReader())
                {
                    while (cr.Read())
                    {
                        var item = new ComboItem(Convert.ToInt64(cr["conta_id"]), cr["nome_conta"].ToString());
                        _cmbMovConta.Items.Add(item);
                        _cmbRecContaDestino.Items.Add(item);
                    }
                }
                if (_cmbMovConta.Items.Count > 0 && _cmbMovConta.SelectedIndex < 0) _cmbMovConta.SelectedIndex = 0;
                if (_cmbRecContaDestino.Items.Count > 0 && _cmbRecContaDestino.SelectedIndex < 0) _cmbRecContaDestino.SelectedIndex = 0;
                _cmbMovEntidade.Items.Clear();
                _cmbRecEntidade.Items.Clear();
                using (var eCmd = new SQLiteCommand($"SELECT entidade_id, nome_entidade FROM financas_entidades WHERE utilizador_id={_userId} ORDER BY nome_entidade ASC;", conn))
                using (var er = eCmd.ExecuteReader())
                {
                    while (er.Read())
                    {
                        var item = new ComboItem(Convert.ToInt64(er["entidade_id"]), er["nome_entidade"].ToString());
                        _cmbMovEntidade.Items.Add(item);
                        _cmbRecEntidade.Items.Add(item);
                    }
                }
                if (_cmbMovEntidade.Items.Count > 0 && _cmbMovEntidade.SelectedIndex < 0) _cmbMovEntidade.SelectedIndex = 0;
                if (_cmbRecEntidade.Items.Count > 0 && _cmbRecEntidade.SelectedIndex < 0) _cmbRecEntidade.SelectedIndex = 0;
                BindGrid(conn, _gridMovimentos, @"
SELECT m.movimento_id AS ID, m.data_movimento AS Data, m.tipo AS Tipo,
IFNULL(c.nome_conta, '-') AS Conta, IFNULL(e.nome_entidade, '-') AS Entidade,
m.categoria AS Categoria, IFNULL(m.metodo_pagamento, '-') AS Meio,
IFNULL(m.doc_ref, '') AS DocRef, m.descricao AS Descrição,
PRINTF('%.2f €', m.valor) AS Valor, IFNULL(m.anexo_path, '') AS Anexo
FROM financas_movimentos m
LEFT JOIN financas_contas c ON m.conta_id = c.conta_id
LEFT JOIN financas_entidades e ON m.entidade_id = e.entidade_id
WHERE m.utilizador_id = @uid
ORDER BY m.data_movimento DESC, m.movimento_id DESC;");
                BindGrid(conn, _gridReceitas, @"
SELECT r.origem_id AS ID, r.titulo_receita AS Receita_Atividade,
IFNULL(e.nome_entidade, '-') AS Entidade_Pagadora,
IFNULL(c.nome_conta, '-') AS Conta_Destino,
r.categoria_atividade AS Categoria,
PRINTF('%.2f €', r.valor_previsto) AS Valor_Previsto,
r.periodicidade AS Periodicidade, r.dia_previsto AS Dia,
CASE WHEN IFNULL(r.ativo,1)=1 THEN 'Ativa' ELSE 'Suspensa' END AS Estado,
r.notas AS Notas
FROM financas_receitas_origens r
LEFT JOIN financas_entidades e ON r.entidade_id = e.entidade_id
LEFT JOIN financas_contas c ON r.conta_destino_id = c.conta_id
WHERE r.utilizador_id = @uid
ORDER BY r.origem_id ASC;");
                BindGrid(conn, _gridContas, @"
SELECT c.conta_id AS ID, c.nome_conta AS Conta, c.tipo_conta AS Tipo,
c.entidade_bancaria AS Banco, c.iban_ou_ref AS IBAN_Ref,
PRINTF('%.2f €', c.saldo_inicial) AS Saldo_Inicial,
PRINTF('%.2f €', IFNULL(c.reserva_minima,0)) AS Reserva_Min,
PRINTF('%.2f €', c.saldo_inicial + IFNULL((SELECT SUM(m.valor) FROM financas_movimentos m WHERE m.conta_id = c.conta_id), 0)) AS Saldo_Atual,
CASE WHEN IFNULL(c.ativo,1)=1 THEN 'Ativa' ELSE 'Inativa' END AS Estado,
c.notas AS Notas
FROM financas_contas c
WHERE c.utilizador_id = @uid
ORDER BY c.conta_id ASC;");
                BindGrid(conn, _gridEntidades, @"
SELECT entidade_id AS ID, nome_entidade AS Entidade, tipo_entidade AS Tipo,
nif_entidade AS NIF, telefone AS Telefone, email AS Email,
contacto_pessoa AS Contacto, IFNULL(iban_entidade,'') AS IBAN,
IFNULL(morada,'') AS Morada, notas AS Notas
FROM financas_entidades
WHERE utilizador_id = @uid
ORDER BY nome_entidade ASC;");
                double saldoInicialTotal = Convert.ToDouble(new SQLiteCommand($"SELECT IFNULL(SUM(saldo_inicial), 0) FROM financas_contas WHERE utilizador_id={_userId} AND ativo=1;", conn).ExecuteScalar());
                double movsTotal = Convert.ToDouble(new SQLiteCommand($"SELECT IFNULL(SUM(valor), 0) FROM financas_movimentos WHERE utilizador_id={_userId};", conn).ExecuteScalar());
                double saldoGlobal = saldoInicialTotal + movsTotal;
                _lblSaldoHeader.Text = $"SALDO GLOBAL: {saldoGlobal.ToString("N2", PtCulture)} €";
                _lblSaldoHeader.ForeColor = saldoGlobal >= 0 ? Color.MediumSpringGreen : Color.IndianRed;
            }
        }
        private void GridMovimentos_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = _gridMovimentos.Rows[e.RowIndex];
            _selectedMovId = Convert.ToInt64(row.Cells["ID"].Value);
            if (DateTime.TryParse(row.Cells["Data"].Value?.ToString(), out DateTime dt))
                _dtpMovData.Value = dt;
            string tipo = row.Cells["Tipo"].Value?.ToString() ?? "Receita";
            _cmbMovTipo.SelectedIndex = tipo.StartsWith("Despesa", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            SelectComboByText(_cmbMovConta, row.Cells["Conta"].Value?.ToString());
            SelectComboByText(_cmbMovEntidade, row.Cells["Entidade"].Value?.ToString());
            _cmbMovCategoria.Text = row.Cells["Categoria"].Value?.ToString();
            _cmbMovMetodo.Text = row.Cells["Meio"].Value?.ToString();
            _txtMovDocRef.Text = row.Cells["DocRef"].Value?.ToString();
            _txtMovDescricao.Text = row.Cells["Descrição"].Value?.ToString();
            _txtMovTalao.Text = row.Cells["Anexo"].Value?.ToString();
            if (TryParseEuro(row.Cells["Valor"].Value?.ToString(), out double v))
                _txtMovValor.Text = Math.Abs(v).ToString("0.00", PtCulture);
            _lblStatus.Text = $"[EDITAR] Movimento ID={_selectedMovId} carregado. Altere o que precisar e clique em 'Atualizar Selecionado'.";
            _lblStatus.ForeColor = Color.FromArgb(95, 195, 225);
        }
        private void GridReceitas_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = _gridReceitas.Rows[e.RowIndex];
            _selectedRecId = Convert.ToInt64(row.Cells["ID"].Value);
            _txtRecTitulo.Text = row.Cells["Receita_Atividade"].Value?.ToString();
            SelectComboByText(_cmbRecEntidade, row.Cells["Entidade_Pagadora"].Value?.ToString());
            SelectComboByText(_cmbRecContaDestino, row.Cells["Conta_Destino"].Value?.ToString());
            _cmbRecCategoria.Text = row.Cells["Categoria"].Value?.ToString();
            _cmbRecPeriodicidade.Text = row.Cells["Periodicidade"].Value?.ToString();
            _txtRecDiaPrev.Text = row.Cells["Dia"].Value?.ToString();
            _cmbRecEstado.Text = row.Cells["Estado"].Value?.ToString();
            _txtRecNotas.Text = row.Cells["Notas"].Value?.ToString();
            if (TryParseEuro(row.Cells["Valor_Previsto"].Value?.ToString(), out double vp))
                _txtRecValorPrev.Text = vp.ToString("0.00", PtCulture);
            _lblStatus.Text = $"[EDITAR] Origem ID={_selectedRecId} carregada acima.";
        }
        private void GridContas_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = _gridContas.Rows[e.RowIndex];
            _selectedContaId = Convert.ToInt64(row.Cells["ID"].Value);
            _txtContaNome.Text = row.Cells["Conta"].Value?.ToString();
            _cmbContaTipo.Text = row.Cells["Tipo"].Value?.ToString();
            _txtContaBanco.Text = row.Cells["Banco"].Value?.ToString();
            _txtContaIban.Text = row.Cells["IBAN_Ref"].Value?.ToString();
            _cmbContaEstado.Text = row.Cells["Estado"].Value?.ToString();
            _txtContaNotas.Text = row.Cells["Notas"].Value?.ToString();
            if (TryParseEuro(row.Cells["Saldo_Inicial"].Value?.ToString(), out double si))
                _txtContaSaldoInicial.Text = si.ToString("0.00", PtCulture);
            if (TryParseEuro(row.Cells["Reserva_Min"].Value?.ToString(), out double rm))
                _txtContaReservaMin.Text = rm.ToString("0.00", PtCulture);
            _lblStatus.Text = $"[EDITAR] Conta ID={_selectedContaId} carregada acima.";
        }
        private void GridEntidades_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = _gridEntidades.Rows[e.RowIndex];
            _selectedEntId = Convert.ToInt64(row.Cells["ID"].Value);
            _txtEntNome.Text = row.Cells["Entidade"].Value?.ToString();
            _cmbEntTipo.Text = row.Cells["Tipo"].Value?.ToString();
            _txtEntNif.Text = row.Cells["NIF"].Value?.ToString();
            _txtEntTelefone.Text = row.Cells["Telefone"].Value?.ToString();
            _txtEntEmail.Text = row.Cells["Email"].Value?.ToString();
            _txtEntContacto.Text = row.Cells["Contacto"].Value?.ToString();
            _txtEntIban.Text = row.Cells["IBAN"].Value?.ToString();
            _txtEntMorada.Text = row.Cells["Morada"].Value?.ToString();
            _txtEntNotas.Text = row.Cells["Notas"].Value?.ToString();
            _lblStatus.Text = $"[EDITAR] Entidade ID={_selectedEntId} carregada acima.";
        }
        private void SaveMovimento(bool isUpdate)
        {
            if (isUpdate && !_selectedMovId.HasValue)
            {
                _lblStatus.Text = "[AVISO] Selecione primeiro um movimento na grelha para atualizar.";
                return;
            }
            if (!TryParseEuro(_txtMovValor.Text, out double val) || val == 0)
            {
                _lblStatus.Text = "[AVISO] Introduza um valor numérico válido em Euros.";
                return;
            }
            bool isReceita = _cmbMovTipo.SelectedIndex == 0;
            double signedVal = isReceita ? Math.Abs(val) : -Math.Abs(val);
            long? contaId = (_cmbMovConta.SelectedItem as ComboItem)?.Id;
            long? entId = (_cmbMovEntidade.SelectedItem as ComboItem)?.Id;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                string sql = isUpdate
                ? "UPDATE financas_movimentos SET conta_id=@cid, entidade_id=@eid, data_movimento=@dt, tipo=@tipo, categoria=@cat, metodo_pagamento=@met, doc_ref=@ref, descricao=@desc, valor=@val, anexo_path=@anx WHERE movimento_id=@id;"
                : "INSERT INTO financas_movimentos (utilizador_id, conta_id, entidade_id, data_movimento, tipo, categoria, metodo_pagamento, doc_ref, descricao, valor, anexo_path, created_at) VALUES (@u,@cid,@eid,@dt,@tipo,@cat,@met,@ref,@desc,@val,@anx,@now);";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    if (isUpdate) cmd.Parameters.AddWithValue("@id", _selectedMovId.Value);
                    else cmd.Parameters.AddWithValue("@u", _userId);
                    cmd.Parameters.AddWithValue("@cid", contaId.HasValue ? (object)contaId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@eid", entId.HasValue ? (object)entId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@dt", _dtpMovData.Value.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@tipo", isReceita ? "Receita" : "Despesa");
                    cmd.Parameters.AddWithValue("@cat", _cmbMovCategoria.Text.Trim());
                    cmd.Parameters.AddWithValue("@met", _cmbMovMetodo.Text.Trim());
                    cmd.Parameters.AddWithValue("@ref", _txtMovDocRef.Text.Trim());
                    cmd.Parameters.AddWithValue("@desc", _txtMovDescricao.Text.Trim());
                    cmd.Parameters.AddWithValue("@val", signedVal);
                    cmd.Parameters.AddWithValue("@anx", _txtMovTalao.Text.Trim());
                    if (!isUpdate) cmd.Parameters.AddWithValue("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.ExecuteNonQuery();
                }
            }
            _lblStatus.Text = isUpdate
            ? $"[OK] Movimento ID={_selectedMovId} atualizado para {signedVal.ToString("N2", PtCulture)} €."
            : $"[OK] Novo movimento de {signedVal.ToString("N2", PtCulture)} € registado.";
            _lblStatus.ForeColor = Color.MediumSpringGreen;
            ClearMovInputs();
            LoadAllFinanceData();
        }
        private void SaveReceitaOrigem(bool isUpdate)
        {
            if (isUpdate && !_selectedRecId.HasValue) return;
            if (string.IsNullOrWhiteSpace(_txtRecTitulo.Text)) return;
            TryParseEuro(_txtRecValorPrev.Text, out double valPrev);
            int.TryParse(_txtRecDiaPrev.Text.Trim(), out int dia);
            if (dia < 1 || dia > 31) dia = 8;
            int ativo = _cmbRecEstado.Text.Equals("Ativa", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            long? entId = (_cmbRecEntidade.SelectedItem as ComboItem)?.Id;
            long? contaId = (_cmbRecContaDestino.SelectedItem as ComboItem)?.Id;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                string sql = isUpdate
                ? "UPDATE financas_receitas_origens SET entidade_id=@eid, conta_destino_id=@cid, titulo_receita=@tit, categoria_atividade=@cat, valor_previsto=@val, periodicidade=@per, dia_previsto=@dia, ativo=@at, notas=@not WHERE origem_id=@id;"
                : "INSERT INTO financas_receitas_origens (utilizador_id, entidade_id, conta_destino_id, titulo_receita, categoria_atividade, valor_previsto, periodicidade, dia_previsto, ativo, notas, created_at) VALUES (@u,@eid,@cid,@tit,@cat,@val,@per,@dia,@at,@not,@now);";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    if (isUpdate) cmd.Parameters.AddWithValue("@id", _selectedRecId.Value);
                    else cmd.Parameters.AddWithValue("@u", _userId);
                    cmd.Parameters.AddWithValue("@eid", entId.HasValue ? (object)entId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@cid", contaId.HasValue ? (object)contaId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@tit", _txtRecTitulo.Text.Trim());
                    cmd.Parameters.AddWithValue("@cat", _cmbRecCategoria.Text.Trim());
                    cmd.Parameters.AddWithValue("@val", valPrev);
                    cmd.Parameters.AddWithValue("@per", _cmbRecPeriodicidade.Text.Trim());
                    cmd.Parameters.AddWithValue("@dia", dia);
                    cmd.Parameters.AddWithValue("@at", ativo);
                    cmd.Parameters.AddWithValue("@not", _txtRecNotas.Text.Trim());
                    if (!isUpdate) cmd.Parameters.AddWithValue("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.ExecuteNonQuery();
                }
            }
            _lblStatus.Text = isUpdate ? $"[OK] Origem ID={_selectedRecId} atualizada." : "[OK] Nova origem de receita guardada.";
            _lblStatus.ForeColor = Color.MediumSpringGreen;
            ClearRecInputs();
            LoadAllFinanceData();
        }
        private void SaveConta(bool isUpdate)
        {
            if (isUpdate && !_selectedContaId.HasValue) return;
            if (string.IsNullOrWhiteSpace(_txtContaNome.Text)) return;
            TryParseEuro(_txtContaSaldoInicial.Text, out double saldoInit);
            TryParseEuro(_txtContaReservaMin.Text, out double resMin);
            int ativo = _cmbContaEstado.Text.Equals("Ativa", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                string sql = isUpdate
                ? "UPDATE financas_contas SET nome_conta=@n, tipo_conta=@t, entidade_bancaria=@b, iban_ou_ref=@i, saldo_inicial=@s, reserva_minima=@rm, ativo=@at, notas=@not WHERE conta_id=@id;"
                : "INSERT INTO financas_contas (utilizador_id, nome_conta, tipo_conta, entidade_bancaria, iban_ou_ref, saldo_inicial, reserva_minima, ativo, notas, created_at) VALUES (@u,@n,@t,@b,@i,@s,@rm,@at,@not,@now);";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    if (isUpdate) cmd.Parameters.AddWithValue("@id", _selectedContaId.Value);
                    else cmd.Parameters.AddWithValue("@u", _userId);
                    cmd.Parameters.AddWithValue("@n", _txtContaNome.Text.Trim());
                    cmd.Parameters.AddWithValue("@t", _cmbContaTipo.Text.Trim());
                    cmd.Parameters.AddWithValue("@b", _txtContaBanco.Text.Trim());
                    cmd.Parameters.AddWithValue("@i", _txtContaIban.Text.Trim());
                    cmd.Parameters.AddWithValue("@s", saldoInit);
                    cmd.Parameters.AddWithValue("@rm", resMin);
                    cmd.Parameters.AddWithValue("@at", ativo);
                    cmd.Parameters.AddWithValue("@not", _txtContaNotas.Text.Trim());
                    if (!isUpdate) cmd.Parameters.AddWithValue("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.ExecuteNonQuery();
                }
            }
            _lblStatus.Text = isUpdate ? $"[OK] Conta ID={_selectedContaId} atualizada." : "[OK] Nova conta adicionada.";
            _lblStatus.ForeColor = Color.MediumSpringGreen;
            ClearContaInputs();
            LoadAllFinanceData();
        }
        private void SaveEntidade(bool isUpdate)
        {
            if (isUpdate && !_selectedEntId.HasValue) return;
            if (string.IsNullOrWhiteSpace(_txtEntNome.Text)) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                string sql = isUpdate
                ? "UPDATE financas_entidades SET nome_entidade=@n, tipo_entidade=@t, nif_entidade=@nif, telefone=@tel, email=@mail, morada=@mor, contacto_pessoa=@cont, iban_entidade=@iban, notas=@not WHERE entidade_id=@id;"
                : "INSERT INTO financas_entidades (utilizador_id, nome_entidade, tipo_entidade, nif_entidade, telefone, email, morada, contacto_pessoa, iban_entidade, notas, created_at) VALUES (@u,@n,@t,@nif,@tel,@mail,@mor,@cont,@iban,@not,@now);";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    if (isUpdate) cmd.Parameters.AddWithValue("@id", _selectedEntId.Value);
                    else cmd.Parameters.AddWithValue("@u", _userId);
                    cmd.Parameters.AddWithValue("@n", _txtEntNome.Text.Trim());
                    cmd.Parameters.AddWithValue("@t", _cmbEntTipo.Text.Trim());
                    cmd.Parameters.AddWithValue("@nif", _txtEntNif.Text.Trim());
                    cmd.Parameters.AddWithValue("@tel", _txtEntTelefone.Text.Trim());
                    cmd.Parameters.AddWithValue("@mail", _txtEntEmail.Text.Trim());
                    cmd.Parameters.AddWithValue("@mor", _txtEntMorada.Text.Trim());
                    cmd.Parameters.AddWithValue("@cont", _txtEntContacto.Text.Trim());
                    cmd.Parameters.AddWithValue("@iban", _txtEntIban.Text.Trim());
                    cmd.Parameters.AddWithValue("@not", _txtEntNotas.Text.Trim());
                    if (!isUpdate) cmd.Parameters.AddWithValue("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.ExecuteNonQuery();
                }
            }
            _lblStatus.Text = isUpdate ? $"[OK] Entidade ID={_selectedEntId} atualizada." : "[OK] Nova entidade adicionada.";
            _lblStatus.ForeColor = Color.MediumSpringGreen;
            ClearEntInputs();
            LoadAllFinanceData();
        }
        private void BtnLancarReceitaSelecionada_Click(object sender, EventArgs e)
        {
            if (_gridReceitas.CurrentRow == null) return;
            long origemId = Convert.ToInt64(_gridReceitas.CurrentRow.Cells["ID"].Value);
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("SELECT entidade_id, conta_destino_id, titulo_receita, categoria_atividade, valor_previsto FROM financas_receitas_origens WHERE origem_id=@id;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", origemId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            double val = Convert.ToDouble(r["valor_previsto"]);
                            string titulo = r["titulo_receita"].ToString();
                            string cat = r["categoria_atividade"].ToString();
                            object eid = r["entidade_id"];
                            object cid = r["conta_destino_id"];
                            r.Close();
                            using (var ins = new SQLiteCommand("INSERT INTO financas_movimentos (utilizador_id, conta_id, entidade_id, data_movimento, tipo, categoria, metodo_pagamento, descricao, valor, created_at) VALUES (@u,@cid,@eid,@dt,'Receita',@cat,'Transferência / IBAN',@desc,@val,@now);", conn))
                            {
                                ins.Parameters.AddWithValue("@u", _userId);
                                ins.Parameters.AddWithValue("@cid", cid ?? DBNull.Value);
                                ins.Parameters.AddWithValue("@eid", eid ?? DBNull.Value);
                                ins.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd"));
                                ins.Parameters.AddWithValue("@cat", cat);
                                ins.Parameters.AddWithValue("@desc", titulo);
                                ins.Parameters.AddWithValue("@val", Math.Abs(val));
                                ins.Parameters.AddWithValue("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                                ins.ExecuteNonQuery();
                            }
                            _lblStatus.Text = $"[OK] Receita '{titulo}' ({val.ToString("N2", PtCulture)} €) lançada no Ledger!";
                            _lblStatus.ForeColor = Color.MediumSpringGreen;
                        }
                    }
                }
            }
            LoadAllFinanceData();
            _tabs.SelectedIndex = 0;
        }
        private void ClearMovInputs()
        {
            _selectedMovId = null;
            _txtMovDescricao.Clear();
            _txtMovDocRef.Clear();
            _txtMovValor.Clear();
            _txtMovTalao.Clear();
        }
        private void ClearRecInputs()
        {
            _selectedRecId = null;
            _txtRecTitulo.Clear();
            _txtRecValorPrev.Clear();
            _txtRecNotas.Clear();
        }
        private void ClearContaInputs()
        {
            _selectedContaId = null;
            _txtContaNome.Clear();
            _txtContaBanco.Clear();
            _txtContaIban.Clear();
            _txtContaSaldoInicial.Clear();
            _txtContaReservaMin.Clear();
            _txtContaNotas.Clear();
        }
        private void ClearEntInputs()
        {
            _selectedEntId = null;
            _txtEntNome.Clear();
            _txtEntNif.Clear();
            _txtEntTelefone.Clear();
            _txtEntEmail.Clear();
            _txtEntContacto.Clear();
            _txtEntIban.Clear();
            _txtEntMorada.Clear();
            _txtEntNotas.Clear();
        }
        private static void SelectComboByText(ComboBox cmb, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                if (string.Equals(cmb.Items[i].ToString(), text, StringComparison.OrdinalIgnoreCase))
                {
                    cmb.SelectedIndex = i;
                    return;
                }
            }
            cmb.Text = text;
        }
        private void BindGrid(SQLiteConnection conn, DataGridView grid, string sql)
        {
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@uid", _userId);
                using (var da = new SQLiteDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    grid.DataSource = dt;
                }
            }
        }
        private void DeleteRow(DataGridView grid, string tableName, string pkCol)
        {
            if (grid.CurrentRow == null) return;
            object idObj = grid.CurrentRow.Cells["ID"].Value;
            if (idObj == null) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand($"DELETE FROM [{tableName}] WHERE [{pkCol}]=@id;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", Convert.ToInt64(idObj));
                    cmd.ExecuteNonQuery();
                }
            }
            LoadAllFinanceData();
        }
        private static bool TryParseEuro(string raw, out double result)
        {
            result = 0;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string clean = raw.Replace("€", "").Replace(" ", "").Replace("\u00A0", "").Trim().Replace(",", ".");
            return double.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out result);
        }
        private static void AddMiniLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label { Text = text, ForeColor = Color.Silver, Font = new Font("Segoe UI", 8F), Location = new Point(x, y), AutoSize = true });
        }
        private static TextBox MakeLabeledTextBox(Control parent, string caption, int x, int y, int width)
        {
            AddMiniLabel(parent, caption, x, y);
            var tb = new TextBox
            {
                BackColor = Color.FromArgb(18, 24, 32),
                ForeColor = Color.WhiteSmoke,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(x, y + 16),
                Width = width
            };
            parent.Controls.Add(tb);
            return tb;
        }
        private static ComboBox MakeLabeledCombo(Control parent, string caption, int x, int y, int width, string[] items, bool isDropDownList)
        {
            AddMiniLabel(parent, caption, x, y);
            var cmb = new ComboBox
            {
                Location = new Point(x, y + 16),
                Width = width,
                DropDownStyle = isDropDownList ? ComboBoxStyle.DropDownList : ComboBoxStyle.DropDown,
                FlatStyle = FlatStyle.Popup,
                BackColor = Color.FromArgb(18, 24, 32),
                ForeColor = Color.WhiteSmoke
            };
            if (items != null) cmb.Items.AddRange(items);
            if (items != null && items.Length > 0) cmb.SelectedIndex = 0;
            parent.Controls.Add(cmb);
            return cmb;
        }
        private static Button CreateActionBtn(string text, Color accent, int width)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(16, 26, 36),
                ForeColor = accent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = accent;
            return btn;
        }
        private static DataGridView CreateStyledGrid() => new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.FromArgb(10, 13, 18),
            ForeColor = Color.WhiteSmoke,
            GridColor = Color.FromArgb(30, 42, 56),
            BorderStyle = BorderStyle.None,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            ReadOnly = true,
            AllowUserToAddRows = false,
            RowHeadersVisible = false,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(16, 24, 34), ForeColor = Color.FromArgb(95, 195, 225), Font = new Font("Segoe UI", 9F, FontStyle.Bold) },
            DefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(12, 16, 22), ForeColor = Color.WhiteSmoke, SelectionBackColor = Color.FromArgb(24, 52, 72) },
            EnableHeadersVisualStyles = false
        };
        private sealed class ComboItem
        {
            public long Id { get; }
            public string Name { get; }
            public ComboItem(long id, string name) { Id = id; Name = name; }
            public override string ToString() => Name;
        }
    }
}
