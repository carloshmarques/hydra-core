using System;
using System.Data;
using System.Data.SQLite;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Hydra.Kernel;

namespace Hydra
{
    public class UserProfileView : UserControl
    {
        private readonly string _username;
        private readonly string _sqlitePath;
        private readonly CryptoVaultService _vault = new CryptoVaultService();
        private long _userId = 1;

        public event Action ProfileUpdated;

        private PictureBox _picAvatar;
        private Label _lblHeaderTitle;
        private Label _lblStatus;
        private TabControl _tabs;

        // Tab 1: Identidade, Morada, Mecanográficos & Comprovativos
        private TextBox _txtUserCode, _txtFirstName, _txtLastName, _txtDob;
        private ComboBox _cmbAgeGroup, _cmbOccupation, _cmbNacionalidade, _cmbEstadoCivil, _cmbGrupoSanguineo;
        private TextBox _txtNaturalidade, _txtIbanPrincipal, _txtEntidadeBancaria;
        private TextBox _txtEmail, _txtHomePhone, _txtMobilePhone, _txtAddress, _txtCity, _txtState, _txtZip, _txtCountry, _txtNotes;
        private TextBox _txtNif, _txtNiss, _txtCcBi, _txtCcValidade, _txtUtenteSns, _txtCesd, _txtAtestadoMultiuso, _txtAtestadoValidade, _txtCartaConducao, _txtNumEleitor;
        private ComboBox _cmbDocTipo;
        private DataGridView _gridProfileDocs;

        // Tab 2: Circunstâncias Especiais
        private DataGridView _gridCircumstances;
        private TextBox _txtCircTitle, _txtCircDesc;
        private ComboBox _cmbCircSeverity;

        // Tab 3: Contactos de Emergência
        private DataGridView _gridGuardians;
        private TextBox _txtGFirst, _txtGLast, _txtGRel, _txtGMobile, _txtGHome, _txtGEmail, _txtGNotes;

        // Tab 4: Saúde, Médicos & Especialidades
        private TextBox _txtMedPhysician, _txtMedPhone, _txtMedAllergies, _txtMedMeds, _txtMedInsurance, _txtMedInsNumber;
        private DataGridView _gridDoctors;
        private TextBox _txtDocName, _txtDocSpec, _txtDocClinic, _txtDocPhone, _txtDocAgreement;

        // Tab 5: Consultas & Agendamentos
        private DataGridView _gridConsultas;
        private TextBox _txtConsData, _txtConsMotivo, _txtConsSintomas;
        private ComboBox _cmbConsMedico, _cmbConsTipo, _cmbConsEstado;

        // Tab 6: Perfil Socioeconómico & Habilitações
        private ComboBox _cmbSocSituacao, _cmbSocHabilitacoes, _cmbSocFonteRendimento;
        private TextBox _txtSocProfissao, _txtSocAreaFormacao, _txtSocEntidade, _txtSocNotas;

        public UserProfileView(string username, string sqlitePath)
        {
            _username = string.IsNullOrWhiteSpace(username) ? "carlo" : username.Trim();
            _sqlitePath = sqlitePath;

            this.Dock = DockStyle.Fill;
            this.BackColor = Color.FromArgb(8, 10, 14);
            this.ForeColor = Color.WhiteSmoke;

            EnsureAllTables();
            BuildLayout();
            LoadAllData();
        }

        private string GetUserRootDir()
        {
            string usrDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "OneDrive", "Documents", "Sistema", "Utilizadores", "USR-001");

            if (Directory.Exists(usrDir)) return usrDir;
            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }


        private string GetBackupDocumentsDir()
        {
            string bkp = @"D:\HydraBackups\USR-001\Perfil\Documentos";
            if (!Directory.Exists(@"D:\"))
            {
                bkp = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "HydraOS", "Docs", "BKP", "USR-001", "Documentos");
            }
            Directory.CreateDirectory(bkp);
            return bkp;
        }

        private void EnsureAllTables()
        {
            if (!File.Exists(_sqlitePath)) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                _vault.EnsureProfileTables(conn);

                string sqlMec = @"
                    CREATE TABLE IF NOT EXISTS utilizador_dados_mecanograficos (
                        mec_id              INTEGER PRIMARY KEY AUTOINCREMENT,
                        utilizador_id       INTEGER NOT NULL UNIQUE,
                        nif                 TEXT,
                        niss                TEXT,
                        numero_cc_bi        TEXT,
                        validade_cc         TEXT,
                        numero_utente_sns   TEXT,
                        cartao_europeu_cesd TEXT,
                        atestado_multiuso   TEXT,
                        validade_atestado   TEXT,
                        carta_conducao      TEXT,
                        numero_eleitor      TEXT,
                        naturalidade        TEXT,
                        nacionalidade       TEXT,
                        estado_civil        TEXT,
                        grupo_sanguineo     TEXT,
                        iban_principal      TEXT,
                        entidade_bancaria   TEXT,
                        updated_at          TEXT,
                        FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id)
                    );";

                string sqlSoc = @"
                    CREATE TABLE IF NOT EXISTS utilizador_socioeconomico (
                        soc_id                  INTEGER PRIMARY KEY AUTOINCREMENT,
                        utilizador_id           INTEGER NOT NULL UNIQUE,
                        situacao_social         TEXT,
                        profissao_base          TEXT,
                        habilitacoes_literarias TEXT,
                        area_formacao           TEXT,
                        fonte_rendimento        TEXT,
                        entidade_pagadora       TEXT,
                        notas_socioeconomicas   TEXT,
                        updated_at              TEXT,
                        FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id)
                    );";

                string sqlDoctors = @"
                    CREATE TABLE IF NOT EXISTS saude_medicos_especialidades (
                        medico_id          INTEGER PRIMARY KEY AUTOINCREMENT,
                        utilizador_id      INTEGER NOT NULL,
                        nome_medico        TEXT NOT NULL,
                        especialidade      TEXT NOT NULL,
                        clinica_hospital   TEXT,
                        telefone           TEXT,
                        email              TEXT,
                        acordo_sns_seguro  TEXT,
                        notas              TEXT,
                        created_at         TEXT,
                        FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id)
                    );";

                string sqlConsultas = @"
                    CREATE TABLE IF NOT EXISTS saude_consultas (
                        consulta_id    INTEGER PRIMARY KEY AUTOINCREMENT,
                        utilizador_id  INTEGER NOT NULL,
                        medico_nome    TEXT,
                        data_consulta  TEXT NOT NULL,
                        tipo_consulta  TEXT,
                        estado         TEXT,
                        motivo         TEXT,
                        sintomas       TEXT,
                        created_at     TEXT,
                        FOREIGN KEY (utilizador_id) REFERENCES utilizadores(utilizador_id)
                    );";

                using (var cmd1 = new SQLiteCommand(sqlMec, conn)) cmd1.ExecuteNonQuery();
                using (var cmdSoc = new SQLiteCommand(sqlSoc, conn)) cmdSoc.ExecuteNonQuery();
                using (var cmd2 = new SQLiteCommand(sqlDoctors, conn)) cmd2.ExecuteNonQuery();
                using (var cmd3 = new SQLiteCommand(sqlConsultas, conn)) cmd3.ExecuteNonQuery();

                string[] extraCols = { "naturalidade", "nacionalidade", "estado_civil", "grupo_sanguineo", "iban_principal", "entidade_bancaria" };
                foreach (var col in extraCols)
                {
                    try
                    {
                        using (var alt = new SQLiteCommand($"ALTER TABLE utilizador_dados_mecanograficos ADD COLUMN [{col}] TEXT;", conn))
                            alt.ExecuteNonQuery();
                    }
                    catch { }
                }

                // Garantir entrada no codex e index para os comprovativos do perfil
                try
                {
                    using (var cx = new SQLiteCommand("INSERT OR IGNORE INTO codex (code, category, name, entry_prefix, regex_pattern, description) VALUES ('DOC-USR', 'DOCUMENT', 'Comprovativo Utilizador', 'DOC-USR-', '^DOC-USR-[0-9]{4}$', 'Comprovativos oficiais do perfil do utilizador');", conn))
                        cx.ExecuteNonQuery();

                    string docsDir = GetUserRootDir();
                    using (var ix = new SQLiteCommand("INSERT OR IGNORE INTO [index] (dir_code, scope, domain, dir_path, purpose, created_at) VALUES ('USR-DOC-001', 'USER', 'Documentos Perfil', @p, 'Pasta soberana de comprovativos oficiais (CC, IBAN, Atestado)', @dt);", conn))
                    {
                        ix.Parameters.AddWithValue("@p", docsDir);
                        ix.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd"));
                        ix.ExecuteNonQuery();
                    }
                }
                catch { }
                using (var uCmd = new SQLiteCommand("SELECT utilizador_id FROM utilizadores WHERE LOWER(username)=LOWER(@u) LIMIT 1;", conn))
                {
                    uCmd.Parameters.AddWithValue("@u", _username);
                    object val = uCmd.ExecuteScalar();
                    if (val != null && val != DBNull.Value)
                        _userId = Convert.ToInt64(val);
                }
            }
        }
        private void BuildLayout()
        {
            var pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 92,
                BackColor = Color.FromArgb(12, 16, 22),
                Padding = new Padding(16, 10, 16, 10)
            };
            _picAvatar = new PictureBox
            {
                Size = new Size(68, 68),
                Location = new Point(16, 12),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Black
            };
            _lblHeaderTitle = new Label
            {
                Text = $"COMMAND BRIDGE // IDENTIFY YOURSELF [{_username.ToUpperInvariant()}]",
                Font = new Font("Consolas", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(95, 195, 225),
                Location = new Point(98, 14),
                AutoSize = true
            };
            var lblSub = new Label
            {
                Text = $"Núcleo Soberano: kernel.sqlite (utilizador_id = {_userId})  |  Identidade Biológica, Geográfica, Mecanográfica & Socioeconómica",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.Silver,
                Location = new Point(98, 40),
                AutoSize = true
            };
            var btnChangePic = CreateActionButton("Alterar Foto (picuser)...", Color.FromArgb(95, 195, 225), 170);
            btnChangePic.Location = new Point(98, 60);
            btnChangePic.Height = 24;
            btnChangePic.Click += BtnChangePic_Click;
            var btnSaveAll = CreateActionButton("GUARDAR DOSSIER", Color.MediumSpringGreen, 195);
            btnSaveAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSaveAll.Location = new Point(pnlTop.Width - 211, 24);
            btnSaveAll.Height = 38;
            btnSaveAll.Click += BtnSaveAll_Click;
            pnlTop.Controls.AddRange(new Control[] { _picAvatar, _lblHeaderTitle, lblSub, btnChangePic, btnSaveAll });
            _lblStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                BackColor = Color.FromArgb(10, 14, 18),
                ForeColor = Color.Gold,
                Font = new Font("Consolas", 9F, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                Text = "Pronto. Preencha os campos do dossier e clique em GUARDAR DOSSIER."
            };
            _tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            var tab1 = new TabPage("1. Identidade & Mecanográficos") { BackColor = Color.FromArgb(10, 13, 18), ForeColor = Color.WhiteSmoke, AutoScroll = true };
            var tab2 = new TabPage("2. Circunstâncias Especiais") { BackColor = Color.FromArgb(10, 13, 18), ForeColor = Color.WhiteSmoke };
            var tab3 = new TabPage("3. Contactos Emergência") { BackColor = Color.FromArgb(10, 13, 18), ForeColor = Color.WhiteSmoke };
            var tab4 = new TabPage("4. Saúde & Especialistas") { BackColor = Color.FromArgb(10, 13, 18), ForeColor = Color.WhiteSmoke, AutoScroll = true };
            var tab5 = new TabPage("5. Consultas") { BackColor = Color.FromArgb(10, 13, 18), ForeColor = Color.WhiteSmoke };
            var tab6 = new TabPage("6. Socioeconómico & Habilitações") { BackColor = Color.FromArgb(10, 13, 18), ForeColor = Color.WhiteSmoke, AutoScroll = true };
            BuildTabIdentity(tab1);
            BuildTabCircumstances(tab2);
            BuildTabGuardians(tab3);
            BuildTabMedicalAndDoctors(tab4);
            BuildTabConsultas(tab5);
            BuildTabSocioeconomico(tab6);
            _tabs.TabPages.AddRange(new[] { tab1, tab2, tab3, tab4, tab5, tab6 });
            this.Controls.Add(_tabs);
            this.Controls.Add(pnlTop);
            this.Controls.Add(_lblStatus);
        }
        private void BuildTabIdentity(TabPage tab)
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 4,
                Padding = new Padding(18, 10, 18, 14)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _txtUserCode = AddFieldRow(grid, 0, "User ID / Código:", out _txtFirstName, "Primeiro Nome:");
            _txtLastName = AddFieldRow(grid, 1, "Apelido:", out _txtDob, "Data Nascimento:");
            grid.Controls.Add(MakeFieldLabel("Faixa Etária:"), 0, 2);
            _cmbAgeGroup = MakeEditableCombo(new[] { "Jovem Adulto", "Adulto", "Meia Idade", "Sénior" });
            grid.Controls.Add(_cmbAgeGroup, 1, 2);
            grid.Controls.Add(MakeFieldLabel("Situação / Estatuto:"), 2, 2);
            _cmbOccupation = MakeEditableCombo(new[]
            {
                "Prestação Social para a Inclusão (PSI)",
                "Pensionista por Invalidez",
                "Reformado por Velhice",
                "Trabalhador por Conta de Outrem",
                "Trabalhador Independente",
                "Desempregado",
                "Estudante"
            });
            grid.Controls.Add(_cmbOccupation, 3, 2);
            grid.Controls.Add(MakeFieldLabel("Naturalidade / Freguesia:"), 0, 3);
            _txtNaturalidade = MakeInputBox();
            grid.Controls.Add(_txtNaturalidade, 1, 3);
            grid.Controls.Add(MakeFieldLabel("Nacionalidade:"), 2, 3);
            _cmbNacionalidade = MakeEditableCombo(new[] { "Portuguesa", "Dupla Nacionalidade", "Brasileira", "Outra" });
            grid.Controls.Add(_cmbNacionalidade, 3, 3);
            grid.Controls.Add(MakeFieldLabel("Estado Civil:"), 0, 4);
            _cmbEstadoCivil = MakeEditableCombo(new[] { "Solteiro", "Casado", "União de Facto", "Divorciado", "Viúvo" });
            grid.Controls.Add(_cmbEstadoCivil, 1, 4);
            grid.Controls.Add(MakeFieldLabel("Grupo Sanguíneo:"), 2, 4);
            _cmbGrupoSanguineo = MakeEditableCombo(new[] { "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-", "Desconhecido" });
            grid.Controls.Add(_cmbGrupoSanguineo, 3, 4);
            _txtEmail = AddFieldRow(grid, 5, "E-mail:", out _txtMobilePhone, "Telemóvel:");
            _txtHomePhone = AddFieldRow(grid, 6, "Telefone Fixo:", out _txtAddress, "Morada:");
            _txtCity = AddFieldRow(grid, 7, "Cidade:", out _txtState, "Distrito / Região:");
            _txtZip = AddFieldRow(grid, 8, "Código Postal:", out _txtCountry, "País:");
            var lblMecBanner = new Label
            {
                Text = "── DADOS MECANOGRÁFICOS, IDENTIFICAÇÃO CIVIL & BANCÁRIA ───────────────────────────────────────────────────",
                ForeColor = Color.Gold,
                Font = new Font("Consolas", 9.5F, FontStyle.Bold),
                Dock = DockStyle.Fill,
                Height = 24,
                TextAlign = ContentAlignment.BottomLeft,
                Margin = new Padding(4, 8, 4, 4)
            };
            grid.SetColumnSpan(lblMecBanner, 4);
            grid.Controls.Add(lblMecBanner, 0, 9);
            _txtNif = AddFieldRow(grid, 10, "NIF (Contribuinte):", out _txtNiss, "NISS (Seg. Social):");
            _txtCcBi = AddFieldRow(grid, 11, "Cartão Cidadão / BI:", out _txtCcValidade, "Validade CC:");
            _txtUtenteSns = AddFieldRow(grid, 12, "N.º Utente SNS:", out _txtCesd, "Cartão Europeu (CESD):");
            _txtAtestadoMultiuso = AddFieldRow(grid, 13, "Atestado Multiuso (%):", out _txtAtestadoValidade, "Validade Atestado:");
            _txtCartaConducao = AddFieldRow(grid, 14, "Carta de Condução:", out _txtNumEleitor, "N.º Eleitor:");
            _txtIbanPrincipal = AddFieldRow(grid, 15, "IBAN Principal:", out _txtEntidadeBancaria, "Entidade Bancária:");
            var lblNotes = MakeFieldLabel("Notas do Dossier:");
            lblNotes.TextAlign = ContentAlignment.TopRight;
            lblNotes.Margin = new Padding(4, 8, 8, 4);
            grid.Controls.Add(lblNotes, 0, 16);

            _txtNotes = MakeInputBox(multiline: true);
            _txtNotes.Height = 68;
            _txtNotes.ScrollBars = ScrollBars.Vertical;
            _txtNotes.Margin = new Padding(4, 6, 12, 6);
            grid.SetColumnSpan(_txtNotes, 3);
            grid.Controls.Add(_txtNotes, 1, 16);
            // Secção de Comprovativos Oficiais (Pasta Soberana USR-001\Perfil\Documentos + BKP + office_docs)
            var lblDocsBanner = new Label
            {
                Text = "── COMPROVATIVOS OFICIAIS DO PERFIL (PASTA SOBERANA USR-001 + BKP + INDEX CODEX) ─────────────────────────",
                ForeColor = Color.FromArgb(95, 195, 225),
                Font = new Font("Consolas", 9.5F, FontStyle.Bold),
                Dock = DockStyle.Fill,
                Height = 24,
                TextAlign = ContentAlignment.BottomLeft,
                Margin = new Padding(4, 10, 4, 4)
            };
            grid.SetColumnSpan(lblDocsBanner, 4);
            grid.Controls.Add(lblDocsBanner, 0, 17);
            var pnlDocActions = new Panel { Dock = DockStyle.Fill, Height = 34, Margin = new Padding(4, 2, 12, 4) };
            _cmbDocTipo = new ComboBox
            {
                Location = new Point(0, 4),
                Width = 270,
                DropDownStyle = ComboBoxStyle.DropDown,
                FlatStyle = FlatStyle.Popup,
                BackColor = Color.FromArgb(18, 24, 32),
                ForeColor = Color.WhiteSmoke,
                Font = new Font("Segoe UI", 9F)
            };
            _cmbDocTipo.Items.AddRange(new object[]
            {
                "Cartão de Cidadão (CC)",
                "Comprovativo de IBAN (Banco CTT)",
                "Atestado Médico de Incapacidade Multiuso",
                "Cartão de Utente SNS",
                "Declaração Segurança Social / PSI",
                "Comprovativo de Morada Fiscal",
                "Outro Comprovativo Oficial"
            });
            _cmbDocTipo.SelectedIndex = 0;
            var btnAttachDoc = CreateActionButton("+ Anexar Comprovativo...", Color.MediumSpringGreen, 185);
            btnAttachDoc.Location = new Point(280, 3);
            btnAttachDoc.Height = 26;
            btnAttachDoc.Click += BtnAttachProfileDoc_Click;

            var btnOpenDoc = CreateActionButton("Abrir Ficheiro", Color.FromArgb(95, 195, 225), 120);
            btnOpenDoc.Location = new Point(473, 3);
            btnOpenDoc.Height = 26;
            btnOpenDoc.Click += BtnOpenProfileDoc_Click;
            var btnDelDoc = CreateActionButton("Remover Registo", Color.IndianRed, 130);
            btnDelDoc.Location = new Point(601, 3);
            btnDelDoc.Height = 26;
            btnDelDoc.Click += BtnDelProfileDoc_Click;
            pnlDocActions.Controls.AddRange(new Control[] { _cmbDocTipo, btnAttachDoc, btnOpenDoc, btnDelDoc });
            grid.SetColumnSpan(pnlDocActions, 4);
            grid.Controls.Add(pnlDocActions, 0, 18);
            _gridProfileDocs = CreateStyledGrid();
            _gridProfileDocs.Dock = DockStyle.Fill;
            _gridProfileDocs.Height = 135;
            _gridProfileDocs.Margin = new Padding(4, 2, 12, 8);
            grid.SetColumnSpan(_gridProfileDocs, 4);
            grid.Controls.Add(_gridProfileDocs, 0, 19);
            tab.Controls.Add(grid);
        }

        private void BtnAttachProfileDoc_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog
            {
                Title = "Selecionar Comprovativo Oficial (Indexa localização atual + BKP)",
                InitialDirectory = GetUserRootDir(),
                Filter = "Todos os Ficheiros|*.*|Documentos e Imagens|*.pdf;*.png;*.jpg;*.jpeg;*.doc;*.docx;*.xlsx"
            })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;

                string tipo = string.IsNullOrWhiteSpace(_cmbDocTipo.Text) ? Path.GetFileNameWithoutExtension(ofd.FileName) : _cmbDocTipo.Text.Trim();
                string chosenPath = ofd.FileName;
                string bkpDir = GetBackupDocumentsDir();
                string bkpPath = Path.Combine(bkpDir, Path.GetFileName(chosenPath));

                try { File.Copy(chosenPath, bkpPath, true); } catch { }

                using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
                {
                    conn.Open();
                    // Se o mesmo ficheiro já estava indexado noutra pasta, atualiza o caminho em vez de duplicar
                    using (var chk = new SQLiteCommand("SELECT doc_id, doc_code FROM office_docs WHERE domain_code='DOC-USR' AND (LOWER(title)=LOWER(@t) OR LOWER(target_path) LIKE @fn) LIMIT 1;", conn))
                    {
                        chk.Parameters.AddWithValue("@t", tipo);
                        chk.Parameters.AddWithValue("@fn", "%" + Path.GetFileName(chosenPath).ToLowerInvariant());
                        using (var cr = chk.ExecuteReader())
                        {
                            if (cr.Read())
                            {
                                long existingId = Convert.ToInt64(cr["doc_id"]);
                                string existingCode = cr["doc_code"].ToString();
                                cr.Close();

                                using (var upd = new SQLiteCommand("UPDATE office_docs SET title=@t, target_path=@p, exists_on_disk=1, verified_at=@dt WHERE doc_id=@id;", conn))
                                {
                                    upd.Parameters.AddWithValue("@t", tipo);
                                    upd.Parameters.AddWithValue("@p", chosenPath);
                                    upd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                                    upd.Parameters.AddWithValue("@id", existingId);
                                    upd.ExecuteNonQuery();
                                }

                                _lblStatus.Text = $"[OK] '{existingCode}' re-indexado na nova localização + backup atualizado em BKP.";
                                _lblStatus.ForeColor = Color.MediumSpringGreen;
                                LoadAllData();
                                return;
                            }
                        }
                    }

                    int nextNum = 1;
                    using (var cCmd = new SQLiteCommand("SELECT COUNT(*) + 1 FROM office_docs WHERE domain_code='DOC-USR';", conn))
                        nextNum = Convert.ToInt32(cCmd.ExecuteScalar());

                    string docCode = $"DOC-USR-{nextNum:D4}";
                    using (var ins = new SQLiteCommand("INSERT INTO office_docs (domain_code, doc_code, title, target_path, exists_on_disk, verified_at) VALUES ('DOC-USR', @code, @title, @path, 1, @dt);", conn))
                    {
                        ins.Parameters.AddWithValue("@code", docCode);
                        ins.Parameters.AddWithValue("@title", tipo);
                        ins.Parameters.AddWithValue("@path", chosenPath);
                        ins.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        ins.ExecuteNonQuery();
                    }

                    _lblStatus.Text = $"[OK] Comprovativo '{docCode}' indexado na localização atual + cópia enviada para BKP.";
                    _lblStatus.ForeColor = Color.MediumSpringGreen;
                }

                LoadAllData();
            }
        }


        private void BuildTabCircumstances(TabPage tab)
        {
            var pnlAdd = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.FromArgb(14, 18, 25), Padding = new Padding(12, 8, 12, 8) };
            _txtCircTitle = MakeLabeledMiniInput(pnlAdd, "Condição / Circunstância:", 12, 8, 240);
            var lblSev = new Label { Text = "Severidade:", ForeColor = Color.Silver, Font = new Font("Segoe UI", 8F), Location = new Point(262, 8), AutoSize = true };
            _cmbCircSeverity = new ComboBox
            {
                Location = new Point(262, 23),
                Width = 120,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Popup,
                BackColor = Color.FromArgb(18, 24, 32),
                ForeColor = Color.WhiteSmoke
            };
            _cmbCircSeverity.Items.AddRange(new object[] { "leve", "moderada", "alta" });
            _cmbCircSeverity.SelectedIndex = 1;
            pnlAdd.Controls.Add(lblSev);
            pnlAdd.Controls.Add(_cmbCircSeverity);
            _txtCircDesc = MakeLabeledMiniInput(pnlAdd, "Descrição / Impacto Funcional:", 392, 8, 340);
            var btnAddCirc = CreateActionButton("+ Adicionar", Color.FromArgb(95, 195, 225), 130);
            btnAddCirc.Location = new Point(744, 21);
            btnAddCirc.Height = 28;
            btnAddCirc.Click += BtnAddCirc_Click;
            var btnDelCirc = CreateActionButton("Remover Selecionada", Color.IndianRed, 155);
            btnDelCirc.Location = new Point(882, 21);
            btnDelCirc.Height = 28;
            btnDelCirc.Click += BtnDelCirc_Click;
            pnlAdd.Controls.AddRange(new Control[] { btnAddCirc, btnDelCirc });
            _gridCircumstances = CreateStyledGrid();
            tab.Controls.Add(_gridCircumstances);
            tab.Controls.Add(pnlAdd);
        }
        private void BuildTabGuardians(TabPage tab)
        {
            var pnlAdd = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = Color.FromArgb(14, 18, 25), Padding = new Padding(12, 8, 12, 8) };
            _txtGFirst = MakeLabeledMiniInput(pnlAdd, "Nome:", 12, 8, 130);
            _txtGLast = MakeLabeledMiniInput(pnlAdd, "Apelido:", 150, 8, 130);
            _txtGRel = MakeLabeledMiniInput(pnlAdd, "Parentesco:", 288, 8, 120);
            _txtGMobile = MakeLabeledMiniInput(pnlAdd, "Telemóvel:", 416, 8, 130);
            _txtGHome = MakeLabeledMiniInput(pnlAdd, "Tel. Fixo:", 554, 8, 130);
            _txtGEmail = MakeLabeledMiniInput(pnlAdd, "E-mail:", 692, 8, 190);
            _txtGNotes = MakeLabeledMiniInput(pnlAdd, "Notas:", 12, 46, 534);
            var btnAddG = CreateActionButton("+ Adicionar Contacto", Color.MediumSpringGreen, 165);
            btnAddG.Location = new Point(554, 48);
            btnAddG.Height = 28;
            btnAddG.Click += BtnAddGuardian_Click;
            var btnDelG = CreateActionButton("Remover Selecionado", Color.IndianRed, 155);
            btnDelG.Location = new Point(727, 48);
            btnDelG.Height = 28;
            btnDelG.Click += BtnDelGuardian_Click;
            pnlAdd.Controls.AddRange(new Control[] { btnAddG, btnDelG });
            _gridGuardians = CreateStyledGrid();
            tab.Controls.Add(_gridGuardians);
            tab.Controls.Add(pnlAdd);
        }
        private void BuildTabMedicalAndDoctors(TabPage tab)
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 4,
                Padding = new Padding(18, 12, 18, 10)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _txtMedPhysician = AddFieldRow(grid, 0, "Médico Assistente:", out _txtMedPhone, "Tel. Médico:");
            _txtMedInsurance = AddFieldRow(grid, 1, "Subsistema / Seguro:", out _txtMedInsNumber, "N.º SNS / Apólice:");
            _txtMedAllergies = AddFieldRow(grid, 2, "Alergias:", out _txtMedMeds, "Medicação Base:");
            var pnlDocBar = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Color.FromArgb(14, 18, 25) };
            _txtDocName = MakeLabeledMiniInput(pnlDocBar, "Médico:", 16, 8, 165);
            _txtDocSpec = MakeLabeledMiniInput(pnlDocBar, "Especialidade:", 189, 8, 150);
            _txtDocClinic = MakeLabeledMiniInput(pnlDocBar, "Hospital / Clínica:", 347, 8, 165);
            _txtDocPhone = MakeLabeledMiniInput(pnlDocBar, "Telefone:", 520, 8, 110);
            _txtDocAgreement = MakeLabeledMiniInput(pnlDocBar, "Acordo:", 638, 8, 110);
            var btnAddDoc = CreateActionButton("+ Especialista", Color.FromArgb(95, 195, 225), 125);
            btnAddDoc.Location = new Point(756, 21);
            btnAddDoc.Height = 28;
            btnAddDoc.Click += BtnAddDoctor_Click;
            var btnDelDoc = CreateActionButton("Remover", Color.IndianRed, 95);
            btnDelDoc.Location = new Point(888, 21);
            btnDelDoc.Height = 28;
            btnDelDoc.Click += BtnDelDoctor_Click;
            pnlDocBar.Controls.AddRange(new Control[] { btnAddDoc, btnDelDoc });
            _gridDoctors = CreateStyledGrid();
            _gridDoctors.Dock = DockStyle.Fill;
            tab.Controls.Add(_gridDoctors);
            tab.Controls.Add(pnlDocBar);
            tab.Controls.Add(grid);
        }
        private void BuildTabConsultas(TabPage tab)
        {
            var pnlAdd = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Color.FromArgb(14, 18, 25), Padding = new Padding(12, 8, 12, 8) };
            _txtConsData = MakeLabeledMiniInput(pnlAdd, "Data / Hora (AAAA-MM-DD HH:MM):", 12, 8, 195);
            var lblMed = new Label { Text = "Médico / Especialista:", ForeColor = Color.Silver, Font = new Font("Segoe UI", 8F), Location = new Point(215, 8), AutoSize = true };
            _cmbConsMedico = new ComboBox
            {
                Location = new Point(215, 23),
                Width = 220,
                FlatStyle = FlatStyle.Popup,
                BackColor = Color.FromArgb(18, 24, 32),
                ForeColor = Color.WhiteSmoke
            };
            pnlAdd.Controls.Add(lblMed);
            pnlAdd.Controls.Add(_cmbConsMedico);
            var lblTipo = new Label { Text = "Tipo de Consulta:", ForeColor = Color.Silver, Font = new Font("Segoe UI", 8F), Location = new Point(443, 8), AutoSize = true };
            _cmbConsTipo = new ComboBox
            {
                Location = new Point(443, 23),
                Width = 140,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Popup,
                BackColor = Color.FromArgb(18, 24, 32),
                ForeColor = Color.WhiteSmoke
            };
            _cmbConsTipo.Items.AddRange(new object[] { "Rotina", "Especialidade", "Urgência", "Exame", "Fisioterapia", "Outro" });
            _cmbConsTipo.SelectedIndex = 0;
            pnlAdd.Controls.Add(lblTipo);
            pnlAdd.Controls.Add(_cmbConsTipo);
            var lblEst = new Label { Text = "Estado:", ForeColor = Color.Silver, Font = new Font("Segoe UI", 8F), Location = new Point(591, 8), AutoSize = true };
            _cmbConsEstado = new ComboBox
            {
                Location = new Point(591, 23),
                Width = 120,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Popup,
                BackColor = Color.FromArgb(18, 24, 32),
                ForeColor = Color.WhiteSmoke
            };
            _cmbConsEstado.Items.AddRange(new object[] { "Agendada", "Realizada", "Adiada", "Cancelada" });
            _cmbConsEstado.SelectedIndex = 0;
            pnlAdd.Controls.Add(lblEst);
            pnlAdd.Controls.Add(_cmbConsEstado);
            _txtConsMotivo = MakeLabeledMiniInput(pnlAdd, "Motivo da Consulta:", 12, 48, 330);
            _txtConsSintomas = MakeLabeledMiniInput(pnlAdd, "Sintomas Observados (não diagnóstico):", 350, 48, 361);
            var btnAddCons = CreateActionButton("+ Agendar / Registar", Color.MediumSpringGreen, 155);
            btnAddCons.Location = new Point(722, 50);
            btnAddCons.Height = 28;
            btnAddCons.Click += BtnAddConsulta_Click;
            var btnDelCons = CreateActionButton("Remover", Color.IndianRed, 95);
            btnDelCons.Location = new Point(885, 50);
            btnDelCons.Height = 28;
            btnDelCons.Click += BtnDelConsulta_Click;
            pnlAdd.Controls.AddRange(new Control[] { btnAddCons, btnDelCons });
            _gridConsultas = CreateStyledGrid();
            tab.Controls.Add(_gridConsultas);
            tab.Controls.Add(pnlAdd);
        }
        private void BuildTabSocioeconomico(TabPage tab)
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 4,
                Padding = new Padding(18, 16, 18, 16)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var lblBanner = new Label
            {
                Text = "── PERFIL SOCIOECONÓMICO, HABILITAÇÕES & FONTE DE RENDIMENTO (PONTE FINANÇAS) ──────────────────────────",
                ForeColor = Color.FromArgb(95, 195, 225),
                Font = new Font("Consolas", 9.5F, FontStyle.Bold),
                Dock = DockStyle.Fill,
                Height = 26,
                TextAlign = ContentAlignment.BottomLeft,
                Margin = new Padding(4, 2, 4, 8)
            };
            grid.SetColumnSpan(lblBanner, 4);
            grid.Controls.Add(lblBanner, 0, 0);
            grid.Controls.Add(MakeFieldLabel("Situação / Prestação Social:"), 0, 1);
            _cmbSocSituacao = MakeEditableCombo(new[]
            {
"Prestação Social para a Inclusão (PSI)",
"Pensionista por Invalidez",
"Reformado por Velhice",
"Trabalhador por Conta de Outrem",
"Trabalhador Independente",
"Desempregado",
"Estudante"
});
            grid.Controls.Add(_cmbSocSituacao, 1, 1);
            grid.Controls.Add(MakeFieldLabel("Profissão / Área Base:"), 2, 1);
            _txtSocProfissao = MakeInputBox();
            grid.Controls.Add(_txtSocProfissao, 3, 1);
            grid.Controls.Add(MakeFieldLabel("Habilitações Literárias:"), 0, 2);
            _cmbSocHabilitacoes = MakeEditableCombo(new[]
            {
"Ensino Básico (1.º / 2.º / 3.º Ciclo)",
"Ensino Secundário (12.º Ano)",
"Curso Técnico / Profissional (Nível IV)",
"Curso Técnico Superior (CTeSP / Nível V)",
"Licenciatura",
"Mestrado",
"Doutoramento"
});
            grid.Controls.Add(_cmbSocHabilitacoes, 1, 2);
            grid.Controls.Add(MakeFieldLabel("Área de Formação / Curso:"), 2, 2);
            _txtSocAreaFormacao = MakeInputBox();
            grid.Controls.Add(_txtSocAreaFormacao, 3, 2);
            grid.Controls.Add(MakeFieldLabel("Fonte Principal Rendimento:"), 0, 3);
            _cmbSocFonteRendimento = MakeEditableCombo(new[]
            {
"Prestações Sociais (Segurança Social)",
"Pensão de Invalidez",
"Pensão de Velhice",
"Trabalho Dependente (Salário)",
"Trabalho Independente / Recibos",
"Rendimentos Prediais / Capitais",
"Sem Rendimentos Próprios"
});
            grid.Controls.Add(_cmbSocFonteRendimento, 1, 3);
            grid.Controls.Add(MakeFieldLabel("Entidade Pagadora:"), 2, 3);
            _txtSocEntidade = MakeInputBox();
            grid.Controls.Add(_txtSocEntidade, 3, 3);
            grid.Controls.Add(MakeFieldLabel("Observações Socioeconómicas:"), 0, 4);
            _txtSocNotas = MakeInputBox(multiline: true);
            _txtSocNotas.Height = 90;
            grid.SetColumnSpan(_txtSocNotas, 3);
            grid.Controls.Add(_txtSocNotas, 1, 4);
            tab.Controls.Add(grid);
        }
        private void LoadAllData()
        {
            RefreshAvatarPreview();
            if (!File.Exists(_sqlitePath)) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("SELECT * FROM utilizador_perfil WHERE utilizador_id=@uid LIMIT 1;", conn))
                {
                    cmd.Parameters.AddWithValue("@uid", _userId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            _txtUserCode.Text = r["user_code"]?.ToString();
                            _txtFirstName.Text = r["first_name"]?.ToString();
                            _txtLastName.Text = r["last_name"]?.ToString();
                            _cmbAgeGroup.Text = r["age_group"]?.ToString();
                            _cmbOccupation.Text = r["occupation"]?.ToString();
                            _txtDob.Text = r["date_of_birth"]?.ToString();
                            _txtEmail.Text = r["email"]?.ToString();
                            _txtHomePhone.Text = r["home_phone"]?.ToString();
                            _txtMobilePhone.Text = r["mobile_phone"]?.ToString();
                            _txtAddress.Text = r["address"]?.ToString();
                            _txtCity.Text = r["city"]?.ToString();
                            _txtState.Text = r["state_province"]?.ToString();
                            _txtZip.Text = r["zip_code"]?.ToString();
                            _txtCountry.Text = r["country_region"]?.ToString();
                            _txtMedPhysician.Text = r["physician_name"]?.ToString();
                            _txtMedPhone.Text = r["physician_phone"]?.ToString();
                            _txtMedAllergies.Text = r["allergies"]?.ToString();
                            _txtMedMeds.Text = r["medications"]?.ToString();
                            _txtMedInsurance.Text = r["insurance_carrier"]?.ToString();
                            _txtMedInsNumber.Text = r["insurance_number"]?.ToString();
                            _txtNotes.Text = r["notes"]?.ToString();
                        }
                    }
                }
                using (var mCmd = new SQLiteCommand("SELECT * FROM utilizador_dados_mecanograficos WHERE utilizador_id=@uid LIMIT 1;", conn))
                {
                    mCmd.Parameters.AddWithValue("@uid", _userId);
                    using (var r = mCmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            _txtNif.Text = r["nif"]?.ToString();
                            _txtNiss.Text = r["niss"]?.ToString();
                            _txtCcBi.Text = r["numero_cc_bi"]?.ToString();
                            _txtCcValidade.Text = r["validade_cc"]?.ToString();
                            _txtUtenteSns.Text = r["numero_utente_sns"]?.ToString();
                            _txtCesd.Text = r["cartao_europeu_cesd"]?.ToString();
                            _txtAtestadoMultiuso.Text = r["atestado_multiuso"]?.ToString();
                            _txtAtestadoValidade.Text = r["validade_atestado"]?.ToString();
                            _txtCartaConducao.Text = r["carta_conducao"]?.ToString();
                            _txtNumEleitor.Text = r["numero_eleitor"]?.ToString();
                            _txtNaturalidade.Text = r["naturalidade"]?.ToString();
                            _cmbNacionalidade.Text = r["nacionalidade"]?.ToString();
                            _cmbEstadoCivil.Text = r["estado_civil"]?.ToString();
                            _cmbGrupoSanguineo.Text = r["grupo_sanguineo"]?.ToString();
                            _txtIbanPrincipal.Text = r["iban_principal"]?.ToString();
                            _txtEntidadeBancaria.Text = r["entidade_bancaria"]?.ToString();
                        }
                    }
                }
                using (var sCmd = new SQLiteCommand("SELECT * FROM utilizador_socioeconomico WHERE utilizador_id=@uid LIMIT 1;", conn))
                {
                    sCmd.Parameters.AddWithValue("@uid", _userId);
                    using (var r = sCmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            _cmbSocSituacao.Text = r["situacao_social"]?.ToString();
                            _txtSocProfissao.Text = r["profissao_base"]?.ToString();
                            _cmbSocHabilitacoes.Text = r["habilitacoes_literarias"]?.ToString();
                            _txtSocAreaFormacao.Text = r["area_formacao"]?.ToString();
                            _cmbSocFonteRendimento.Text = r["fonte_rendimento"]?.ToString();
                            _txtSocEntidade.Text = r["entidade_pagadora"]?.ToString();
                            _txtSocNotas.Text = r["notas_socioeconomicas"]?.ToString();
                        }
                        else if (!string.IsNullOrWhiteSpace(_cmbOccupation.Text))
                        {
                            _cmbSocSituacao.Text = _cmbOccupation.Text;
                        }
                    }
                }
                _cmbConsMedico.Items.Clear();
                if (!string.IsNullOrWhiteSpace(_txtMedPhysician.Text))
                    _cmbConsMedico.Items.Add(_txtMedPhysician.Text.Trim());
                using (var dCmd = new SQLiteCommand("SELECT nome_medico, especialidade FROM saude_medicos_especialidades WHERE utilizador_id=@uid ORDER BY medico_id ASC;", conn))
                {
                    dCmd.Parameters.AddWithValue("@uid", _userId);
                    using (var dr = dCmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            string entry = $"{dr["nome_medico"]} ({dr["especialidade"]})";
                            if (!_cmbConsMedico.Items.Contains(entry))
                                _cmbConsMedico.Items.Add(entry);
                        }
                    }
                }
                if (_cmbConsMedico.Items.Count > 0 && _cmbConsMedico.SelectedIndex < 0)
                    _cmbConsMedico.SelectedIndex = 0;

                ReindexProfileDocuments(conn);
                BindGridNoParam(conn, _gridProfileDocs, "SELECT doc_id AS ID, doc_code AS Código, title AS Comprovativo, target_path AS Caminho, exists_on_disk AS Disco FROM office_docs WHERE domain_code IN ('DOC-USR', 'USR', 'GUARD') ORDER BY doc_id ASC;");
                BindGrid(conn, _gridCircumstances, "SELECT circumstance_id AS ID, titulo AS Condição, severidade AS Severidade, descricao AS Descrição, ativo AS Ativo FROM utilizador_special_circumstances WHERE utilizador_id=@uid ORDER BY circumstance_id ASC;");

                BindGrid(conn, _gridGuardians, "SELECT contacto_id AS ID, first_name AS Nome, last_name AS Apelido, relationship AS Parentesco, mobile_phone AS Telemóvel, home_phone AS Fixo, email AS Email, notes AS Notas FROM utilizador_contactos_emergencia WHERE utilizador_id=@uid ORDER BY contacto_id ASC;");
                BindGrid(conn, _gridDoctors, "SELECT medico_id AS ID, nome_medico AS Médico, especialidade AS Especialidade, clinica_hospital AS Local, telefone AS Telefone, acordo_sns_seguro AS Acordo FROM saude_medicos_especialidades WHERE utilizador_id=@uid ORDER BY medico_id ASC;");
                BindGrid(conn, _gridConsultas, "SELECT consulta_id AS ID, data_consulta AS Data, medico_nome AS Médico, tipo_consulta AS Tipo, estado AS Estado, motivo AS Motivo, sintomas AS Sintomas FROM saude_consultas WHERE utilizador_id=@uid ORDER BY data_consulta DESC;");
            }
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
        private static void BindGridNoParam(SQLiteConnection conn, DataGridView grid, string sql)
        {
            using (var cmd = new SQLiteCommand(sql, conn))
            using (var da = new SQLiteDataAdapter(cmd))
            {
                var dt = new DataTable();
                da.Fill(dt);
                grid.DataSource = dt;
            }
        }
        private void ReindexProfileDocuments(SQLiteConnection conn)
        {
            string usrRoot = GetUserRootDir();
            string bkpDir = GetBackupDocumentsDir();

            using (var cmd = new SQLiteCommand("SELECT doc_id, title, target_path FROM office_docs WHERE domain_code='DOC-USR';", conn))
            using (var r = cmd.ExecuteReader())
            {
                var updates = new System.Collections.Generic.List<(long id, string newPath, int exists)>();
                while (r.Read())
                {
                    long id = Convert.ToInt64(r["doc_id"]);
                    string curPath = r["target_path"]?.ToString() ?? string.Empty;

                    if (!string.IsNullOrWhiteSpace(curPath) && File.Exists(curPath))
                    {
                        updates.Add((id, curPath, 1));
                    }
                    else if (!string.IsNullOrWhiteSpace(curPath) && Directory.Exists(usrRoot))
                    {
                        string fileName = Path.GetFileName(curPath);
                        string[] found = Directory.GetFiles(usrRoot, fileName, SearchOption.AllDirectories);
                        if (found.Length > 0)
                        {
                            string relocated = found[0];
                            updates.Add((id, relocated, 1));
                            try { File.Copy(relocated, Path.Combine(bkpDir, fileName), true); } catch { }
                        }
                        else
                        {
                            updates.Add((id, curPath, 0));
                        }
                    }
                }
                r.Close();

                foreach (var u in updates)
                {
                    using (var up = new SQLiteCommand("UPDATE office_docs SET target_path=@p, exists_on_disk=@e, verified_at=@dt WHERE doc_id=@id;", conn))
                    {
                        up.Parameters.AddWithValue("@p", u.newPath);
                        up.Parameters.AddWithValue("@e", u.exists);
                        up.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        up.Parameters.AddWithValue("@id", u.id);
                        up.ExecuteNonQuery();
                    }
                }
            }
        }

        private void BtnOpenProfileDoc_Click(object sender, EventArgs e)
        {
            if (_gridProfileDocs.CurrentRow == null) return;
            string path = _gridProfileDocs.CurrentRow.Cells["Caminho"].Value?.ToString();
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
        }
        private void BtnDelProfileDoc_Click(object sender, EventArgs e)
        {
            if (_gridProfileDocs.CurrentRow == null) return;
            object idObj = _gridProfileDocs.CurrentRow.Cells["ID"].Value;
            if (idObj == null) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("DELETE FROM office_docs WHERE doc_id=@id;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", Convert.ToInt64(idObj));
                    cmd.ExecuteNonQuery();
                }
            }
            LoadAllData();
        }
        private void BtnSaveAll_Click(object sender, EventArgs e)
        {
            if (!File.Exists(_sqlitePath)) return;
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string situacaoAtual = _cmbOccupation.Text.Trim();
            if (!string.IsNullOrWhiteSpace(_cmbSocSituacao.Text) && _tabs.SelectedIndex == 5)
            {
                situacaoAtual = _cmbSocSituacao.Text.Trim();
                _cmbOccupation.Text = situacaoAtual;
            }
            else if (!string.IsNullOrWhiteSpace(situacaoAtual))
            {
                _cmbSocSituacao.Text = situacaoAtual;
            }
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                string sql = @"
INSERT INTO utilizador_perfil (
utilizador_id, user_code, first_name, last_name, age_group, occupation,
date_of_birth, email, home_phone, mobile_phone, address, city,
state_province, zip_code, country_region, physician_name, physician_phone,
allergies, medications, insurance_carrier, insurance_number, notes, updated_at
) VALUES (
@uid, @ucode, @fn, @ln, @age, @occ,
@dob, @mail, @hphone, @mphone, @addr, @city,
@state, @zip, @country, @pname, @pphone,
@allerg, @meds, @inscar, @insnum, @notes, @upd
)
ON CONFLICT(utilizador_id) DO UPDATE SET
user_code=excluded.user_code, first_name=excluded.first_name, last_name=excluded.last_name,
age_group=excluded.age_group, occupation=excluded.occupation, date_of_birth=excluded.date_of_birth,
email=excluded.email, home_phone=excluded.home_phone, mobile_phone=excluded.mobile_phone,
address=excluded.address, city=excluded.city, state_province=excluded.state_province,
zip_code=excluded.zip_code, country_region=excluded.country_region,
physician_name=excluded.physician_name, physician_phone=excluded.physician_phone,
allergies=excluded.allergies, medications=excluded.medications,
insurance_carrier=excluded.insurance_carrier, insurance_number=excluded.insurance_number,
notes=excluded.notes, updated_at=excluded.updated_at;";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", _userId);
                    cmd.Parameters.AddWithValue("@ucode", _txtUserCode.Text.Trim());
                    cmd.Parameters.AddWithValue("@fn", _txtFirstName.Text.Trim());
                    cmd.Parameters.AddWithValue("@ln", _txtLastName.Text.Trim());
                    cmd.Parameters.AddWithValue("@age", _cmbAgeGroup.Text.Trim());
                    cmd.Parameters.AddWithValue("@occ", situacaoAtual);
                    cmd.Parameters.AddWithValue("@dob", _txtDob.Text.Trim());
                    cmd.Parameters.AddWithValue("@mail", _txtEmail.Text.Trim());
                    cmd.Parameters.AddWithValue("@hphone", _txtHomePhone.Text.Trim());
                    cmd.Parameters.AddWithValue("@mphone", _txtMobilePhone.Text.Trim());
                    cmd.Parameters.AddWithValue("@addr", _txtAddress.Text.Trim());
                    cmd.Parameters.AddWithValue("@city", _txtCity.Text.Trim());
                    cmd.Parameters.AddWithValue("@state", _txtState.Text.Trim());
                    cmd.Parameters.AddWithValue("@zip", _txtZip.Text.Trim());
                    cmd.Parameters.AddWithValue("@country", _txtCountry.Text.Trim());
                    cmd.Parameters.AddWithValue("@pname", _txtMedPhysician.Text.Trim());
                    cmd.Parameters.AddWithValue("@pphone", _txtMedPhone.Text.Trim());
                    cmd.Parameters.AddWithValue("@allerg", _txtMedAllergies.Text.Trim());
                    cmd.Parameters.AddWithValue("@meds", _txtMedMeds.Text.Trim());
                    cmd.Parameters.AddWithValue("@inscar", _txtMedInsurance.Text.Trim());
                    cmd.Parameters.AddWithValue("@insnum", _txtMedInsNumber.Text.Trim());
                    cmd.Parameters.AddWithValue("@notes", _txtNotes.Text.Trim());
                    cmd.Parameters.AddWithValue("@upd", now);
                    cmd.ExecuteNonQuery();
                }
                string sqlMec = @"
INSERT INTO utilizador_dados_mecanograficos (
utilizador_id, nif, niss, numero_cc_bi, validade_cc,
numero_utente_sns, cartao_europeu_cesd, atestado_multiuso, validade_atestado,
carta_conducao, numero_eleitor, naturalidade, nacionalidade, estado_civil,
grupo_sanguineo, iban_principal, entidade_bancaria, updated_at
) VALUES (
@uid, @nif, @niss, @cc, @ccval,
@sns, @cesd, @atest, @atestval,
@carta, @eleitor, @nat, @nac, @eciv,
@gsang, @iban, @banco, @upd
)
ON CONFLICT(utilizador_id) DO UPDATE SET
nif=excluded.nif, niss=excluded.niss, numero_cc_bi=excluded.numero_cc_bi,
validade_cc=excluded.validade_cc, numero_utente_sns=excluded.numero_utente_sns,
cartao_europeu_cesd=excluded.cartao_europeu_cesd, atestado_multiuso=excluded.atestado_multiuso,
validade_atestado=excluded.validade_atestado, carta_conducao=excluded.carta_conducao,
numero_eleitor=excluded.numero_eleitor, naturalidade=excluded.naturalidade,
nacionalidade=excluded.nacionalidade, estado_civil=excluded.estado_civil,
grupo_sanguineo=excluded.grupo_sanguineo, iban_principal=excluded.iban_principal,
entidade_bancaria=excluded.entidade_bancaria, updated_at=excluded.updated_at;";
                using (var mCmd = new SQLiteCommand(sqlMec, conn))
                {
                    mCmd.Parameters.AddWithValue("@uid", _userId);
                    mCmd.Parameters.AddWithValue("@nif", _txtNif.Text.Trim());
                    mCmd.Parameters.AddWithValue("@niss", _txtNiss.Text.Trim());
                    mCmd.Parameters.AddWithValue("@cc", _txtCcBi.Text.Trim());
                    mCmd.Parameters.AddWithValue("@ccval", _txtCcValidade.Text.Trim());
                    mCmd.Parameters.AddWithValue("@sns", _txtUtenteSns.Text.Trim());
                    mCmd.Parameters.AddWithValue("@cesd", _txtCesd.Text.Trim());
                    mCmd.Parameters.AddWithValue("@atest", _txtAtestadoMultiuso.Text.Trim());
                    mCmd.Parameters.AddWithValue("@atestval", _txtAtestadoValidade.Text.Trim());
                    mCmd.Parameters.AddWithValue("@carta", _txtCartaConducao.Text.Trim());
                    mCmd.Parameters.AddWithValue("@eleitor", _txtNumEleitor.Text.Trim());
                    mCmd.Parameters.AddWithValue("@nat", _txtNaturalidade.Text.Trim());
                    mCmd.Parameters.AddWithValue("@nac", _cmbNacionalidade.Text.Trim());
                    mCmd.Parameters.AddWithValue("@eciv", _cmbEstadoCivil.Text.Trim());
                    mCmd.Parameters.AddWithValue("@gsang", _cmbGrupoSanguineo.Text.Trim());
                    mCmd.Parameters.AddWithValue("@iban", _txtIbanPrincipal.Text.Trim());
                    mCmd.Parameters.AddWithValue("@banco", _txtEntidadeBancaria.Text.Trim());
                    mCmd.Parameters.AddWithValue("@upd", now);
                    mCmd.ExecuteNonQuery();
                }
                string sqlSoc = @"
INSERT INTO utilizador_socioeconomico (
utilizador_id, situacao_social, profissao_base, habilitacoes_literarias,
area_formacao, fonte_rendimento, entidade_pagadora, notas_socioeconomicas, updated_at
) VALUES (
@uid, @sit, @prof, @hab,
@area, @fonte, @ent, @notas, @upd
)
ON CONFLICT(utilizador_id) DO UPDATE SET
situacao_social=excluded.situacao_social, profissao_base=excluded.profissao_base,
habilitacoes_literarias=excluded.habilitacoes_literarias, area_formacao=excluded.area_formacao,
fonte_rendimento=excluded.fonte_rendimento, entidade_pagadora=excluded.entidade_pagadora,
notas_socioeconomicas=excluded.notas_socioeconomicas, updated_at=excluded.updated_at;";
                using (var sCmd = new SQLiteCommand(sqlSoc, conn))
                {
                    sCmd.Parameters.AddWithValue("@uid", _userId);
                    sCmd.Parameters.AddWithValue("@sit", _cmbSocSituacao.Text.Trim());
                    sCmd.Parameters.AddWithValue("@prof", _txtSocProfissao.Text.Trim());
                    sCmd.Parameters.AddWithValue("@hab", _cmbSocHabilitacoes.Text.Trim());
                    sCmd.Parameters.AddWithValue("@area", _txtSocAreaFormacao.Text.Trim());
                    sCmd.Parameters.AddWithValue("@fonte", _cmbSocFonteRendimento.Text.Trim());
                    sCmd.Parameters.AddWithValue("@ent", _txtSocEntidade.Text.Trim());
                    sCmd.Parameters.AddWithValue("@notas", _txtSocNotas.Text.Trim());
                    sCmd.Parameters.AddWithValue("@upd", now);
                    sCmd.ExecuteNonQuery();
                }
            }
            _lblStatus.Text = $"[OK] Dossier completo gravado na nave-mãe (kernel.sqlite) às {DateTime.Now:HH:mm:ss}.";
            _lblStatus.ForeColor = Color.MediumSpringGreen;
            ProfileUpdated?.Invoke();
        }
        private void BtnAddCirc_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtCircTitle.Text)) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("INSERT INTO utilizador_special_circumstances (utilizador_id, titulo, descricao, severidade, ativo, created_at) VALUES (@u,@t,@d,@s,1,@dt);", conn))
                {
                    cmd.Parameters.AddWithValue("@u", _userId);
                    cmd.Parameters.AddWithValue("@t", _txtCircTitle.Text.Trim());
                    cmd.Parameters.AddWithValue("@d", _txtCircDesc.Text.Trim());
                    cmd.Parameters.AddWithValue("@s", _cmbCircSeverity.SelectedItem?.ToString() ?? "moderada");
                    cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.ExecuteNonQuery();
                }
            }
            _txtCircTitle.Clear();
            _txtCircDesc.Clear();
            LoadAllData();
        }
        private void BtnDelCirc_Click(object sender, EventArgs e) => DeleteSelectedRow(_gridCircumstances, "utilizador_special_circumstances", "circumstance_id");
        private void BtnAddGuardian_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtGFirst.Text)) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("INSERT INTO utilizador_contactos_emergencia (utilizador_id, first_name, last_name, relationship, mobile_phone, home_phone, email, notes, updated_at) VALUES (@u,@fn,@ln,@rel,@mob,@hom,@mail,@not,@dt);", conn))
                {
                    cmd.Parameters.AddWithValue("@u", _userId);
                    cmd.Parameters.AddWithValue("@fn", _txtGFirst.Text.Trim());
                    cmd.Parameters.AddWithValue("@ln", _txtGLast.Text.Trim());
                    cmd.Parameters.AddWithValue("@rel", _txtGRel.Text.Trim());
                    cmd.Parameters.AddWithValue("@mob", _txtGMobile.Text.Trim());
                    cmd.Parameters.AddWithValue("@hom", _txtGHome.Text.Trim());
                    cmd.Parameters.AddWithValue("@mail", _txtGEmail.Text.Trim());
                    cmd.Parameters.AddWithValue("@not", _txtGNotes.Text.Trim());
                    cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.ExecuteNonQuery();
                }
            }
            _txtGFirst.Clear(); _txtGLast.Clear(); _txtGRel.Clear(); _txtGMobile.Clear(); _txtGHome.Clear(); _txtGEmail.Clear(); _txtGNotes.Clear();
            LoadAllData();
        }
        private void BtnDelGuardian_Click(object sender, EventArgs e) => DeleteSelectedRow(_gridGuardians, "utilizador_contactos_emergencia", "contacto_id");
        private void BtnAddDoctor_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtDocName.Text) || string.IsNullOrWhiteSpace(_txtDocSpec.Text)) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                string sqlDoc = "INSERT INTO saude_medicos_especialidades (utilizador_id, nome_medico, especialidade, clinica_hospital, telefone, acordo_sns_seguro, created_at) VALUES (@u,@n,@s,@c,@p,@a,@dt);";
                using (var cmd = new SQLiteCommand(sqlDoc, conn))
                {
                    cmd.Parameters.AddWithValue("@u", _userId);
                    cmd.Parameters.AddWithValue("@n", _txtDocName.Text.Trim());
                    cmd.Parameters.AddWithValue("@s", _txtDocSpec.Text.Trim());
                    cmd.Parameters.AddWithValue("@c", _txtDocClinic.Text.Trim());
                    cmd.Parameters.AddWithValue("@p", _txtDocPhone.Text.Trim());
                    cmd.Parameters.AddWithValue("@a", _txtDocAgreement.Text.Trim());
                    cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.ExecuteNonQuery();
                }
            }
            _txtDocName.Clear(); _txtDocSpec.Clear(); _txtDocClinic.Clear(); _txtDocPhone.Clear(); _txtDocAgreement.Clear();
            LoadAllData();
        }

        private void BtnDelDoctor_Click(object sender, EventArgs e) => DeleteSelectedRow(_gridDoctors, "saude_medicos_especialidades", "medico_id");
        private void BtnAddConsulta_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtConsData.Text)) return;
            using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("INSERT INTO saude_consultas (utilizador_id, medico_nome, data_consulta, tipo_consulta, estado, motivo, sintomas, created_at) VALUES (@u,@m,@d,@t,@e,@mot,@sin,@dt);", conn))
                {
                    cmd.Parameters.AddWithValue("@u", _userId);
                    cmd.Parameters.AddWithValue("@m", _cmbConsMedico.Text.Trim());
                    cmd.Parameters.AddWithValue("@d", _txtConsData.Text.Trim());
                    cmd.Parameters.AddWithValue("@t", _cmbConsTipo.SelectedItem?.ToString() ?? "Rotina");
                    cmd.Parameters.AddWithValue("@e", _cmbConsEstado.SelectedItem?.ToString() ?? "Agendada");
                    cmd.Parameters.AddWithValue("@mot", _txtConsMotivo.Text.Trim());
                    cmd.Parameters.AddWithValue("@sin", _txtConsSintomas.Text.Trim());
                    cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.ExecuteNonQuery();
                }
            }
            _txtConsData.Clear(); _txtConsMotivo.Clear(); _txtConsSintomas.Clear();
            LoadAllData();
        }
        private void BtnDelConsulta_Click(object sender, EventArgs e) => DeleteSelectedRow(_gridConsultas, "saude_consultas", "consulta_id");
        private void DeleteSelectedRow(DataGridView grid, string tableName, string pkCol)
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
            LoadAllData();
        }
        private void BtnChangePic_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog
            {
                Title = "Selecionar Foto de Perfil (picuser)",
                InitialDirectory = GetUserRootDir(),
                Filter = "Todos os Ficheiros|*.*|Imagens|*.png;*.jpg;*.jpeg;*.bmp"
            })
            {
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    string saved = _vault.SaveUserAvatarPath(_username, ofd.FileName, _sqlitePath);
                    if (!string.IsNullOrEmpty(saved))
                    {
                        RefreshAvatarPreview();
                        _lblStatus.Text = "[OK] Foto atualizada no kernel.sqlite e BKP.";
                        _lblStatus.ForeColor = Color.MediumSpringGreen;
                        ProfileUpdated?.Invoke();
                    }
                }
            }
        }

        private void RefreshAvatarPreview()
        {
            string avatarPath = _vault.GetUserAvatarPath(_username, _sqlitePath);
            if (!string.IsNullOrWhiteSpace(avatarPath) && File.Exists(avatarPath))
            {
                using (var fs = new FileStream(avatarPath, FileMode.Open, FileAccess.Read))
                using (var raw = Image.FromStream(fs))
                {
                    var bmp = new Bitmap(68, 68);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using (var p = new GraphicsPath())
                        {
                            p.AddEllipse(1, 1, 66, 66);
                            g.SetClip(p);
                            g.DrawImage(raw, 1, 1, 66, 66);
                        }
                        using (var pen = new Pen(Color.FromArgb(95, 195, 225), 1.8f))
                            g.DrawEllipse(pen, 1, 1, 65, 65);
                    }
                    var old = _picAvatar.Image;
                    _picAvatar.Image = bmp;
                    old?.Dispose();
                }
            }
        }
        private static TextBox AddFieldRow(TableLayoutPanel grid, int row, string lblLeft, out TextBox rightBox, string lblRight)
        {
            grid.Controls.Add(MakeFieldLabel(lblLeft), 0, row);
            var leftBox = MakeInputBox();
            grid.Controls.Add(leftBox, 1, row);
            grid.Controls.Add(MakeFieldLabel(lblRight), 2, row);
            rightBox = MakeInputBox();
            grid.Controls.Add(rightBox, 3, row);
            return leftBox;
        }
        private static Label MakeFieldLabel(string text) => new Label
        {
            Text = text,
            ForeColor = Color.FromArgb(165, 205, 225),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleRight,
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 4, 8, 4)
        };
        private static TextBox MakeInputBox(bool multiline = false) => new TextBox
        {
            BackColor = Color.FromArgb(18, 24, 32),
            ForeColor = Color.WhiteSmoke,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9.5F),
            Multiline = multiline,
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 3, 12, 3)
        };
        private static ComboBox MakeEditableCombo(string[] items)
        {
            var cmb = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDown,
                BackColor = Color.FromArgb(18, 24, 32),
                ForeColor = Color.WhiteSmoke,
                FlatStyle = FlatStyle.Popup,
                Font = new Font("Segoe UI", 9.5F),
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 3, 12, 3)
            };
            if (items != null) cmb.Items.AddRange(items);
            return cmb;
        }
        private static TextBox MakeLabeledMiniInput(Control parent, string caption, int x, int y, int width)
        {
            var lbl = new Label { Text = caption, ForeColor = Color.Silver, Font = new Font("Segoe UI", 8F), Location = new Point(x, y), AutoSize = true };
            var tb = new TextBox { BackColor = Color.FromArgb(18, 24, 32), ForeColor = Color.WhiteSmoke, BorderStyle = BorderStyle.FixedSingle, Location = new Point(x, y + 15), Width = width };
            parent.Controls.Add(lbl);
            parent.Controls.Add(tb);
            return tb;
        }
        private static Button CreateActionButton(string text, Color accent, int width)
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
    }
}


