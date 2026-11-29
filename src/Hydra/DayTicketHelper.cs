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
    public static class DayTicketHelper
    {
        private static string StoragePath =>
            Path.Combine(new HostDriverService().ActiveDataDir, "tickets_agenda.json");

        public static List<AgendaTicketEntry> LoadTickets()
        {
            string path = StoragePath;
            if (!File.Exists(path)) return new List<AgendaTicketEntry>();
            try
            {
                var arr = JsonConvert.DeserializeObject<AgendaTicketEntry[]>(File.ReadAllText(path, Encoding.UTF8));
                return arr != null ? new List<AgendaTicketEntry>(arr) : new List<AgendaTicketEntry>();
            }
            catch { return new List<AgendaTicketEntry>(); }
        }

        public static void SaveTickets(List<AgendaTicketEntry> tickets)
        {
            try
            {
                string path = StoragePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonConvert.SerializeObject(tickets, Formatting.Indented), Encoding.UTF8);
            }
            catch { }
        }

        public static void RefreshCalendarBoldedDates(MonthCalendar cal)
        {
            var tickets = LoadTickets();
            DateTime today = DateTime.Today;
            var futureDates = new List<DateTime>();

            foreach (var t in tickets)
            {
                if (!t.Concluido && DateTime.TryParse(t.DataIso, out DateTime dt) && dt.Date > today)
                    futureDates.Add(dt.Date);
            }

            cal.BoldedDates = futureDates.Distinct().ToArray();
            cal.UpdateBoldedDates();
        }

        public static void OpenDayTicketModal(
            IWin32Window owner,
            DateTime selectedDate,
            MonthCalendar cal,
            EventHorizonService events,
            string currentDomain,
            Action<string> navigateAction)
        {
            string dateIso = selectedDate.ToString("yyyy-MM-dd");
            var tickets = LoadTickets();
            var existing = tickets.FirstOrDefault(t => t.DataIso == dateIso && !t.Concluido);

            using (var dlg = new Form())
            {
                dlg.Text = $"HYDRA TICKET // {selectedDate:dd/MM/yyyy}";
                dlg.Size = new Size(430, 260);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.FromArgb(14, 18, 24);
                dlg.ForeColor = Color.FromArgb(225, 232, 240);
                dlg.Font = new Font("Consolas", 9.5F, FontStyle.Regular);

                string badge = selectedDate.Date > DateTime.Today ? "[DATA FUTURA -> NEGRITO]" : "[HOJE / HISTÓRICO]";
                var lblHeader = new Label
                {
                    Text = $"DATA: {selectedDate:dd/MM/yyyy}  {badge}",
                    ForeColor = Color.FromArgb(0, 250, 154),
                    Font = new Font("Consolas", 9F, FontStyle.Bold),
                    AutoSize = true,
                    Location = new Point(16, 14)
                };

                var lblDom = new Label { Text = "Escolher Domínio:", Location = new Point(16, 46), AutoSize = true, ForeColor = Color.FromArgb(160, 175, 195) };
                var cmbDom = new ComboBox
                {
                    Location = new Point(16, 66),
                    Width = 380,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    BackColor = Color.FromArgb(20, 25, 34),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                cmbDom.Items.AddRange(new object[] { "SISTEMA", "SAUDE", "FINANCAS", "HABITACAO", "ALIMENTACAO", "EDUCACAO" });
                cmbDom.SelectedItem = existing != null ? existing.Dominio : currentDomain;

                var lblTit = new Label { Text = "Missão / Ticket do Dia:", Location = new Point(16, 102), AutoSize = true, ForeColor = Color.FromArgb(160, 175, 195) };
                var txtTit = new TextBox
                {
                    Location = new Point(16, 122),
                    Width = 380,
                    BackColor = Color.FromArgb(20, 25, 34),
                    ForeColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    Text = existing != null ? existing.Titulo : ""
                };

                var btnSave = new Button
                {
                    Text = "GUARDAR & IR P/ DOMÍNIO",
                    Location = new Point(16, 168),
                    Width = 210,
                    Height = 32,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(0, 150, 136),
                    ForeColor = Color.White,
                    Font = new Font("Consolas", 8.5F, FontStyle.Bold)
                };
                btnSave.FlatAppearance.BorderSize = 0;
                btnSave.Click += (s, e) =>
                {
                    string titulo = txtTit.Text.Trim();
                    string dom = cmbDom.SelectedItem?.ToString() ?? "SISTEMA";
                    if (!string.IsNullOrWhiteSpace(titulo))
                    {
                        if (existing != null)
                        {
                            existing.Dominio = dom;
                            existing.Titulo = titulo;
                        }
                        else
                        {
                            tickets.Add(new AgendaTicketEntry
                            {
                                Id = "TKT-" + Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant(),
                                DataIso = dateIso,
                                Dominio = dom,
                                Titulo = titulo,
                                Concluido = false
                            });
                        }
                        SaveTickets(tickets);
                        RefreshCalendarBoldedDates(cal);
                        events?.Record("TICKET_SET", $"Ticket [{dateIso} | {dom}]: {titulo}");
                        navigateAction?.Invoke(dom);
                    }
                    dlg.Close();
                };

                var btnDone = new Button
                {
                    Text = "CONCLUIR / LIMPAR",
                    Location = new Point(236, 168),
                    Width = 160,
                    Height = 32,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(175, 55, 65),
                    ForeColor = Color.White,
                    Font = new Font("Consolas", 8.5F, FontStyle.Bold),
                    Enabled = existing != null
                };
                btnDone.FlatAppearance.BorderSize = 0;
                btnDone.Click += (s, e) =>
                {
                    if (existing != null)
                    {
                        existing.Concluido = true;
                        SaveTickets(tickets);
                        RefreshCalendarBoldedDates(cal);
                        events?.Record("TICKET_DONE", $"Ticket concluído [{dateIso}]: {existing.Titulo}");
                    }
                    dlg.Close();
                };

                dlg.Controls.AddRange(new Control[] { lblHeader, lblDom, cmbDom, lblTit, txtTit, btnSave, btnDone });
                dlg.ShowDialog(owner);
            }
        }
    }

    public sealed class AgendaTicketEntry
    {
        public string Id { get; set; }
        public string DataIso { get; set; }
        public string Dominio { get; set; }
        public string Titulo { get; set; }
        public bool Concluido { get; set; }
    }
}
