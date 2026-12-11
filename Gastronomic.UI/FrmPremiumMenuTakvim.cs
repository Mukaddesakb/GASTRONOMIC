using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using DevExpress.XtraScheduler;
using Gastronomic.Business.Concrete;
using Gastronomic.Entities.Concrete;
using Gastronomic.Entities.Enums;
using Gastronomic.UI.Raporlar;

namespace Gastronomic.UI
{
    public class FrmPremiumMenuTakvim : Form
    {
        private readonly PremiumAnalizManager _analizManager = new PremiumAnalizManager();
        private readonly string _aktifTarifAdi;
        private readonly List<string> _aktifMalzemeler;
        private readonly List<string> _aktifAdimlar;
        private readonly int _aktifPorsiyon;
        private readonly int _aktifSureDk;

        private SchedulerControl _scheduler = null!;
        private SchedulerDataStorage _storage = null!;
        private ComboBox _cmbTarifler = null!;
        private ComboBox _cmbOgun = null!;
        private DateTimePicker _dtpTarih = null!;
        private NumericUpDown _nudPorsiyon = null!;
        private List<Tarif> _kayitliTarifler = new();

        public FrmPremiumMenuTakvim(
            string aktifTarifAdi,
            List<string> aktifMalzemeler,
            List<string> aktifAdimlar,
            int aktifPorsiyon,
            int aktifSureDk)
        {
            _aktifTarifAdi = aktifTarifAdi;
            _aktifMalzemeler = aktifMalzemeler ?? new List<string>();
            _aktifAdimlar = aktifAdimlar ?? new List<string>();
            _aktifPorsiyon = Math.Max(1, aktifPorsiyon);
            _aktifSureDk = aktifSureDk > 0 ? aktifSureDk : 35;

            ArayuzuOlustur();
            VerileriYukle();
        }

        private void ArayuzuOlustur()
        {
            Text = "Gastronomic VIP  |  Restoran Menü Takvimi (SchedulerControl) & PDF Reçete Kartı (XtraReport)";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1200, 720);
            BackColor = Color.FromArgb(241, 245, 249);

            var pnlUst = new Panel
            {
                Dock = DockStyle.Top,
                Height = 112,
                BackColor = Color.FromArgb(20, 25, 33)
            };

            var lblBaslik = new Label
            {
                Text = "📅  RESTORAN MENÜ PLANLAMA TAKVİMİ & PDF REÇETE KARTI (DevExpress Scheduler & XtraReport)",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(20, 12),
                AutoSize = true
            };

            var lblTarif = new Label
            {
                Text = "Tarif Seç:",
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(20, 46),
                AutoSize = true
            };
            _cmbTarifler = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(20, 68),
                Size = new Size(280, 28),
                Font = new Font("Segoe UI", 9.5F)
            };

            var lblTarih = new Label
            {
                Text = "Servis Tarihi:",
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(315, 46),
                AutoSize = true
            };
            _dtpTarih = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Location = new Point(315, 68),
                Size = new Size(125, 28),
                Font = new Font("Segoe UI", 9.5F)
            };

            var lblOgun = new Label
            {
                Text = "Öğün / Servis:",
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(455, 46),
                AutoSize = true
            };
            _cmbOgun = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(455, 68),
                Size = new Size(140, 28),
                Font = new Font("Segoe UI", 9.5F)
            };
            _cmbOgun.Items.AddRange(new object[] { "Kahvaltı", "Öğle Servisi", "Akşam Servisi", "Aperatif / Tadım" });
            _cmbOgun.SelectedIndex = 2;

            var lblPors = new Label
            {
                Text = "Porsiyon:",
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(610, 46),
                AutoSize = true
            };
            _nudPorsiyon = new NumericUpDown
            {
                Minimum = 1,
                Maximum = 500,
                Value = _aktifPorsiyon,
                Location = new Point(610, 68),
                Size = new Size(70, 28),
                Font = new Font("Segoe UI", 9.5F)
            };

            var btnTakvimeEkle = new Button
            {
                Text = "➕ Takvime Planla",
                BackColor = Color.FromArgb(5, 150, 105),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Location = new Point(695, 64),
                Size = new Size(155, 34),
                Cursor = Cursors.Hand
            };
            btnTakvimeEkle.FlatAppearance.BorderSize = 0;
            btnTakvimeEkle.Click += BtnTakvimeEkle_Click;

            var btnPdfIndir = new Button
            {
                Text = "📄 PDF Reçete Kartı (XtraReport)",
                BackColor = Color.FromArgb(217, 119, 6),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Location = new Point(865, 64),
                Size = new Size(245, 34),
                Cursor = Cursors.Hand
            };
            btnPdfIndir.FlatAppearance.BorderSize = 0;
            btnPdfIndir.Click += BtnPdfIndir_Click;

            var btnHaftalikGorunum = new Button
            {
                Text = "Haftalık",
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Location = new Point(955, 14),
                Size = new Size(75, 28),
                Cursor = Cursors.Hand
            };
            btnHaftalikGorunum.FlatAppearance.BorderSize = 0;
            btnHaftalikGorunum.Click += (s, e) => _scheduler.ActiveViewType = SchedulerViewType.WorkWeek;

            var btnAylikGorunum = new Button
            {
                Text = "Aylık",
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Location = new Point(1035, 14),
                Size = new Size(75, 28),
                Cursor = Cursors.Hand
            };
            btnAylikGorunum.FlatAppearance.BorderSize = 0;
            btnAylikGorunum.Click += (s, e) => _scheduler.ActiveViewType = SchedulerViewType.Month;

            pnlUst.Controls.AddRange(new Control[]
            {
                lblBaslik, lblTarif, _cmbTarifler, lblTarih, _dtpTarih,
                lblOgun, _cmbOgun, lblPors, _nudPorsiyon, btnTakvimeEkle,
                btnPdfIndir, btnHaftalikGorunum, btnAylikGorunum
            });

            // DEVEXPRESS SCHEDULERCONTROL
            _storage = new SchedulerDataStorage();
            _scheduler = new SchedulerControl
            {
                Dock = DockStyle.Fill,
                DataStorage = _storage,
                ActiveViewType = SchedulerViewType.WorkWeek,
                Start = DateTime.Today
            };

            Controls.Add(_scheduler);
            Controls.Add(pnlUst);
        }

        private void VerileriYukle()
        {
            if (!string.IsNullOrWhiteSpace(_aktifTarifAdi) && _aktifAdimlar.Count > 0)
            {
                _analizManager.AiTarifiniVeritabaninaKaydet(
                    _aktifTarifAdi,
                    _aktifPorsiyon,
                    _aktifSureDk,
                    _aktifAdimlar);
            }

            _kayitliTarifler = _analizManager.KayitliTarifleriGetir();
            _cmbTarifler.DataSource = _kayitliTarifler;
            _cmbTarifler.DisplayMember = "Ad";
            _cmbTarifler.ValueMember = "Id";

            TakvimiYenile();
        }

        private void TakvimiYenile()
        {
            _storage.Appointments.Clear();
            var planlar = _analizManager.TumMenuPlanlariniGetir();

            foreach (var plan in planlar)
            {
                int baslangicSaat = plan.OgunTipi switch
                {
                    OgunTipi.Kahvalti => 9,
                    OgunTipi.Ogle => 12,
                    OgunTipi.Aksam => 19,
                    _ => 16
                };

                DateTime start = plan.Tarih.Date.AddHours(baslangicSaat);
                var apt = _storage.CreateAppointment(AppointmentType.Normal);
                apt.Start = start;
                apt.End = start.AddHours(2);
                apt.Subject = $"{plan.Tarif?.Ad ?? "Şef Menüsü"} ({plan.HedefPorsiyon} Porsiyon)";
                apt.Location = plan.OgunTipi.ToString();
                apt.Description = $"Planlanan Servis: {plan.OgunTipi} | Hedef Porsiyon: {plan.HedefPorsiyon}";
                apt.LabelKey = (int)plan.OgunTipi;
                _storage.Appointments.Add(apt);
            }
        }

        private void BtnTakvimeEkle_Click(object? sender, EventArgs e)
        {
            if (_cmbTarifler.SelectedItem is not Tarif seciliTarif)
            {
                MessageBox.Show("Lütfen takvime eklemek için önce bir tarif oluşturun veya seçin.",
                    "Tarif Seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            OgunTipi ogun = _cmbOgun.SelectedIndex switch
            {
                0 => OgunTipi.Kahvalti,
                1 => OgunTipi.Ogle,
                2 => OgunTipi.Aksam,
                _ => OgunTipi.Aperatif
            };

            _analizManager.MenuPlaninaEkle(
                _dtpTarih.Value.Date,
                seciliTarif.Id,
                Convert.ToInt32(_nudPorsiyon.Value),
                ogun);

            _scheduler.Start = _dtpTarih.Value.Date;
            TakvimiYenile();

            MessageBox.Show($"'{seciliTarif.Ad}' tarifi {_dtpTarih.Value:dd.MM.yyyy} tarihindeki {ogun} menüsüne eklendi.",
                "Menü Planlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnPdfIndir_Click(object? sender, EventArgs e)
        {
            string tarifAdi = _aktifTarifAdi;
            int porsiyon = _aktifPorsiyon;
            int sure = _aktifSureDk;
            List<string> adimlar = _aktifAdimlar;

            if (_cmbTarifler.SelectedItem is Tarif seciliTarif)
            {
                tarifAdi = seciliTarif.Ad;
                porsiyon = seciliTarif.PorsiyonSayisi;
                sure = seciliTarif.HazirlanmaSuresiDk;

                if (!string.IsNullOrWhiteSpace(seciliTarif.HazirlanisAdimlari))
                {
                    try
                    {
                        var parsed = JsonSerializer.Deserialize<List<string>>(seciliTarif.HazirlanisAdimlari);
                        if (parsed != null && parsed.Count > 0)
                            adimlar = parsed;
                    }
                    catch
                    {
                        adimlar = new List<string> { seciliTarif.HazirlanisAdimlari };
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(tarifAdi))
            {
                MessageBox.Show("PDF çıktısı almak için önce bir tarif oluşturun veya listeden seçin.",
                    "Tarif Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Filter = "PDF Dosyası (*.pdf)|*.pdf",
                FileName = $"{tarifAdi.Replace(' ', '_')}_Sef_Recete_Karti.pdf"
            };

            if (sfd.ShowDialog() != DialogResult.OK)
                return;

            var maliyetAnalizi = _analizManager.MalzemeListesiAnalizEt(_aktifMalzemeler, porsiyon);
            using var rapor = new XtraReportReceteKarti(
                tarifAdi,
                AktifOturum.GosterimAdi,
                porsiyon,
                sure,
                _aktifMalzemeler,
                adimlar,
                maliyetAnalizi);

            rapor.ExportToPdf(sfd.FileName);

            MessageBox.Show("Şef Reçete & Maliyet Kartı PDF olarak oluşturuldu!",
                "DevExpress XtraReport PDF", MessageBoxButtons.OK, MessageBoxIcon.Information);

            if (File.Exists(sfd.FileName))
            {
                Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
            }
        }
    }
}