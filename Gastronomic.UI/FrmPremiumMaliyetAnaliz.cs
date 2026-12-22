using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using Gastronomic.Business.Concrete;

namespace Gastronomic.UI
{
    public partial class FrmPremiumMaliyetAnaliz : XtraForm
    {
        private readonly PremiumAnalizManager _analizManager = new PremiumAnalizManager();
        private readonly TarifMaliyetKaloriDto? _aktifTarifAnalizi;
        private List<TarifMaliyetKaloriDto> _tarifAnalizListesi = new();

        private LabelControl lblSeciliTarifAdi = null!;
        private LabelControl lblBirPorsiyonKalori = null!;
        private LabelControl lblToplamKalori = null!;
        private LabelControl lblBirPorsiyonFiyat = null!;
        private LabelControl lblToplamFiyat = null!;
        private LabelControl lblMalzemeDetay = null!;
        private DataGridView dgvTarifAnaliz = null!;

        private static readonly Color RenkGeceLacivert = Color.FromArgb(13, 27, 42);
        private static readonly Color RenkKoyuLacivert = Color.FromArgb(20, 38, 61);
        private static readonly Color RenkKraliyetLacivert = Color.FromArgb(30, 58, 138);
        private static readonly Color RenkSafirMavi = Color.FromArgb(29, 78, 216);
        private static readonly Color RenkOkyanusMavi = Color.FromArgb(2, 132, 199);
        private static readonly Color RenkZemin = Color.FromArgb(234, 242, 254);
        private static readonly Color RenkMetinKoyu = Color.FromArgb(15, 23, 42);

        public FrmPremiumMaliyetAnaliz(
            List<string> seciliMalzemeler,
            int porsiyonSayisi,
            TarifMaliyetKaloriDto? aktifTarifAnalizi = null)
        {
            _aktifTarifAnalizi = aktifTarifAnalizi;
            ArayuzuKur();
            Load += (s, e) => VerileriYukle();
        }

        private void ArayuzuKur()
        {
            SuspendLayout();
            Controls.Clear();

            Text = "GASTRO AI | Tarif Bazlı Maliyet & Kalori Analizi";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1080, 680);
            MinimumSize = new Size(920, 580);
            BackColor = RenkZemin;

            // ÜST LACİVERT BAŞLIK BANDI
            var pnlUst = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = RenkGeceLacivert,
                Padding = new Padding(24, 14, 24, 12)
            };

            var lblBaslik = new LabelControl
            {
                Text = "TARİF BAZLI MALİYET VE KALORİ ANALİZ MERKEZİ",
                Dock = DockStyle.Top,
                Height = 26,
                UseMnemonic = false
            };
            lblBaslik.Appearance.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblBaslik.Appearance.ForeColor = Color.White;

            var lblAlt = new LabelControl
            {
                Text = "Ürettiğiniz ve Reçete Defterinize kaydettiğiniz tariflerin toplam fiyatı, porsiyon maliyeti ve 1 porsiyon kalori değerleri.",
                Dock = DockStyle.Top,
                Height = 20,
                UseMnemonic = false
            };
            lblAlt.Appearance.Font = new Font("Segoe UI", 9F);
            lblAlt.Appearance.ForeColor = Color.FromArgb(186, 230, 253);

            pnlUst.Controls.Add(lblAlt);
            pnlUst.Controls.Add(lblBaslik);

            // SEÇİLİ TARİF ÖZET KARTLARI
            var pnlOzetKapsayici = new Panel
            {
                Dock = DockStyle.Top,
                Height = 195,
                BackColor = RenkZemin,
                Padding = new Padding(22, 16, 22, 10)
            };

            lblSeciliTarifAdi = new LabelControl
            {
                Text = "Seçili Tarif: Henüz seçilmedi",
                Dock = DockStyle.Top,
                Height = 28,
                UseMnemonic = false
            };
            lblSeciliTarifAdi.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblSeciliTarifAdi.Appearance.ForeColor = RenkMetinKoyu;

            var tblKartlar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 104,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(0, 6, 0, 6),
                BackColor = RenkZemin
            };
            for (int i = 0; i < 4; i++)
                tblKartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tblKartlar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            tblKartlar.Controls.Add(KartOlustur("1 PORSİYON KALORİ", "0 kcal", RenkKraliyetLacivert, out lblBirPorsiyonKalori), 0, 0);
            tblKartlar.Controls.Add(KartOlustur("TOPLAM TARİF KALORİSİ", "0 kcal", RenkKoyuLacivert, out lblToplamKalori), 1, 0);
            tblKartlar.Controls.Add(KartOlustur("1 PORSİYON MALİYET", "0,00 ₺", RenkSafirMavi, out lblBirPorsiyonFiyat), 2, 0);
            tblKartlar.Controls.Add(KartOlustur("TOPLAM TARİF FİYATI", "0,00 ₺", RenkOkyanusMavi, out lblToplamFiyat), 3, 0);

            lblMalzemeDetay = new LabelControl
            {
                Text = "Hesaplama Detayı: -",
                Dock = DockStyle.Bottom,
                Height = 24,
                UseMnemonic = false
            };
            lblMalzemeDetay.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblMalzemeDetay.Appearance.ForeColor = RenkKraliyetLacivert;

            pnlOzetKapsayici.Controls.Add(lblMalzemeDetay);
            pnlOzetKapsayici.Controls.Add(tblKartlar);
            pnlOzetKapsayici.Controls.Add(lblSeciliTarifAdi);

            // ORTA TABLO: TÜM KAYITLI TARİFLERİN MALİYET & KALORİ LİSTESİ
            var pnlTabloKapsayici = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkZemin,
                Padding = new Padding(22, 6, 22, 20)
            };

            var pnlKartTablo = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(14)
            };

            var lblTabloBaslik = new LabelControl
            {
                Text = "Tüm Kayıtlı Tariflerinizin Maliyet ve Kalori Listesi (İncelemek için bir tarife tıklayın)",
                Dock = DockStyle.Top,
                Height = 28,
                UseMnemonic = false
            };
            lblTabloBaslik.Appearance.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            lblTabloBaslik.Appearance.ForeColor = RenkMetinKoyu;

            dgvTarifAnaliz = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                Font = new Font("Segoe UI", 9.8F)
            };
            dgvTarifAnaliz.RowTemplate.Height = 36;
            dgvTarifAnaliz.ColumnHeadersHeight = 40;
            dgvTarifAnaliz.ColumnHeadersDefaultCellStyle.BackColor = RenkGeceLacivert;
            dgvTarifAnaliz.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvTarifAnaliz.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            dgvTarifAnaliz.EnableHeadersVisualStyles = false;
            dgvTarifAnaliz.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(241, 246, 254);
            dgvTarifAnaliz.SelectionChanged += (s, e) =>
            {
                if (dgvTarifAnaliz.CurrentRow != null &&
                    dgvTarifAnaliz.CurrentRow.Index >= 0 &&
                    dgvTarifAnaliz.CurrentRow.Index < _tarifAnalizListesi.Count)
                {
                    KartlariGuncelle(_tarifAnalizListesi[dgvTarifAnaliz.CurrentRow.Index]);
                }
            };

            pnlKartTablo.Controls.Add(dgvTarifAnaliz);
            pnlKartTablo.Controls.Add(lblTabloBaslik);
            pnlTabloKapsayici.Controls.Add(pnlKartTablo);

            Controls.Add(pnlTabloKapsayici);
            Controls.Add(pnlOzetKapsayici);
            Controls.Add(pnlUst);
            ResumeLayout(true);
        }

        private void VerileriYukle()
        {
            _tarifAnalizListesi = _analizManager.TumKayitliTariflerinMaliyetVeKalorisiniGetir();

            if (_aktifTarifAnalizi != null &&
                !_tarifAnalizListesi.Any(x => x.TarifAdi.Equals(_aktifTarifAnalizi.TarifAdi, StringComparison.OrdinalIgnoreCase)))
            {
                _tarifAnalizListesi.Insert(0, _aktifTarifAnalizi);
            }

            dgvTarifAnaliz.DataSource = _tarifAnalizListesi.Select(t => new
            {
                TarifAdi = t.TarifAdi,
                Porsiyon = $"{t.PorsiyonSayisi} Kişilik",
                Sure = $"{t.HazirlanmaSuresiDk} Dk",
                BirPorsiyonKalori = $"{t.BirPorsiyonKalori:N0} kcal",
                ToplamKalori = $"{t.ToplamKalori:N0} kcal",
                BirPorsiyonFiyat = $"{t.BirPorsiyonFiyat:N2} ₺",
                ToplamTarifFiyati = $"{t.ToplamFiyat:N2} ₺"
            }).ToList();

            if (dgvTarifAnaliz.Columns["TarifAdi"] != null) dgvTarifAnaliz.Columns["TarifAdi"].HeaderText = "Tarif Adı";
            if (dgvTarifAnaliz.Columns["Porsiyon"] != null) dgvTarifAnaliz.Columns["Porsiyon"].HeaderText = "Porsiyon";
            if (dgvTarifAnaliz.Columns["Sure"] != null) dgvTarifAnaliz.Columns["Sure"].HeaderText = "Süre";
            if (dgvTarifAnaliz.Columns["BirPorsiyonKalori"] != null) dgvTarifAnaliz.Columns["BirPorsiyonKalori"].HeaderText = "1 Porsiyon Kalori";
            if (dgvTarifAnaliz.Columns["ToplamKalori"] != null) dgvTarifAnaliz.Columns["ToplamKalori"].HeaderText = "Toplam Kalori";
            if (dgvTarifAnaliz.Columns["BirPorsiyonFiyat"] != null) dgvTarifAnaliz.Columns["BirPorsiyonFiyat"].HeaderText = "1 Porsiyon Fiyat";
            if (dgvTarifAnaliz.Columns["ToplamTarifFiyati"] != null) dgvTarifAnaliz.Columns["ToplamTarifFiyati"].HeaderText = "Toplam Fiyat";

            if (_aktifTarifAnalizi != null)
                KartlariGuncelle(_aktifTarifAnalizi);
            else if (_tarifAnalizListesi.Count > 0)
                KartlariGuncelle(_tarifAnalizListesi[0]);
        }

        private void KartlariGuncelle(TarifMaliyetKaloriDto dto)
        {
            lblSeciliTarifAdi.Text = $"Seçili Tarif: {dto.TarifAdi} ({dto.PorsiyonSayisi} Kişilik)";
            lblBirPorsiyonKalori.Text = $"{dto.BirPorsiyonKalori:N0} kcal";
            lblToplamKalori.Text = $"{dto.ToplamKalori:N0} kcal";
            lblBirPorsiyonFiyat.Text = $"{dto.BirPorsiyonFiyat:N2} ₺";
            lblToplamFiyat.Text = $"{dto.ToplamFiyat:N2} ₺";
            lblMalzemeDetay.Text = $"Hesaplamaya Dahil Edilen İçerik: {dto.MalzemeOzeti}";
        }

        private static Panel KartOlustur(string baslik, string deger, Color renk, out LabelControl lblDegerOut)
        {
            var pnl = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = renk,
                Padding = new Padding(14, 10, 14, 10),
                Margin = new Padding(0, 0, 10, 0)
            };

            var lblUst = new LabelControl
            {
                Text = baslik,
                Dock = DockStyle.Top,
                Height = 18,
                UseMnemonic = false
            };
            lblUst.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblUst.Appearance.ForeColor = Color.FromArgb(186, 230, 253);

            lblDegerOut = new LabelControl
            {
                Text = deger,
                Dock = DockStyle.Fill,
                UseMnemonic = false
            };
            lblDegerOut.Appearance.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblDegerOut.Appearance.ForeColor = Color.White;
            lblDegerOut.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            pnl.Controls.Add(lblDegerOut);
            pnl.Controls.Add(lblUst);
            return pnl;
        }
    }
}