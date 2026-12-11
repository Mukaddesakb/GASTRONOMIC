using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraPivotGrid;
using Gastronomic.Business.Concrete;

namespace Gastronomic.UI
{
    public class FrmPremiumMaliyetAnaliz : Form
    {
        private readonly PremiumAnalizManager _analizManager = new PremiumAnalizManager();
        private readonly List<string> _seciliMalzemeler;
        private readonly int _porsiyon;

        private PivotGridControl _pivotGrid = null!;
        private NumericUpDown _nudKarMarji = null!;
        private Label _lblOzetKart = null!;
        private Label _lblAlerjenKart = null!;
        private List<MalzemeMaliyetAnalizDto> _analizVerisi = new();

        public FrmPremiumMaliyetAnaliz(List<string> seciliMalzemeler, int porsiyon)
        {
            _seciliMalzemeler = seciliMalzemeler ?? new List<string>();
            _porsiyon = Math.Max(1, porsiyon);
            ArayuzuOlustur();
            VerileriYukle();
        }

        private void ArayuzuOlustur()
        {
            Text = "Gastronomic VIP  |  OOP Pişmiş Maliyet, Fire & Besin Analizi (DevExpress PivotGrid)";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1160, 700);
            BackColor = Color.FromArgb(241, 245, 249);

            var pnlUst = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.FromArgb(20, 25, 33)
            };

            var lblBaslik = new Label
            {
                Text = "📊  PROFESYONEL MALİYET, FİRE & BESİN ANALİZ MATRİSİ (DevExpress PivotGridControl)",
                Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(20, 14),
                AutoSize = true
            };

            var lblAlt = new Label
            {
                Text = "OOP Polimorfizm (TazeGida / PaketliGida / Baharat -> PismisMaliyetHesapla) + IAlerjenIcerir + IKaloriHesaplanabilir",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(245, 158, 11),
                Location = new Point(22, 44),
                AutoSize = true
            };

            var lblMarj = new Label
            {
                Text = "Hedef Kâr Marjı (%):",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(840, 26),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            _nudKarMarji = new NumericUpDown
            {
                Minimum = 10,
                Maximum = 400,
                Value = 65,
                Increment = 5,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(985, 22),
                Size = new Size(70, 28),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _nudKarMarji.ValueChanged += (s, e) => OzetKartlariGuncelle();

            pnlUst.Controls.AddRange(new Control[] { lblBaslik, lblAlt, lblMarj, _nudKarMarji });

            var pnlKartlar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 96,
                Padding = new Padding(16, 10, 16, 6),
                BackColor = Color.FromArgb(241, 245, 249)
            };

            _lblOzetKart = new Label
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 12, 0)
            };

            _lblAlerjenKart = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 34,
                BackColor = Color.FromArgb(254, 242, 242),
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 12, 0)
            };

            pnlKartlar.Controls.Add(_lblOzetKart);
            pnlKartlar.Controls.Add(_lblAlerjenKart);

            // DEVEXPRESS PIVOTGRIDCONTROL
            _pivotGrid = new PivotGridControl
            {
                Dock = DockStyle.Fill
            };
            _pivotGrid.OptionsView.ShowColumnGrandTotals = true;
            _pivotGrid.OptionsView.ShowRowGrandTotals = true;

            var fieldKategori = new PivotGridField("Kategori", PivotArea.RowArea) { Caption = "Kategori" };
            var fieldMalzeme = new PivotGridField("MalzemeAdi", PivotArea.RowArea) { Caption = "Malzeme Adı" };
            var fieldOopSinif = new PivotGridField("OopSinifi", PivotArea.ColumnArea) { Caption = "OOP Kalıtım Sınıfı" };

            var fieldGramaj = new PivotGridField("KullanilanGramaj", PivotArea.DataArea) { Caption = "Gramaj (g)" };
            fieldGramaj.CellFormat.FormatType = FormatType.Numeric;
            fieldGramaj.CellFormat.FormatString = "n0";

            var fieldHam = new PivotGridField("HamMaliyet", PivotArea.DataArea) { Caption = "Ham Maliyet (₺)" };
            fieldHam.CellFormat.FormatType = FormatType.Numeric;
            fieldHam.CellFormat.FormatString = "n2";

            var fieldPismis = new PivotGridField("PismisMaliyet", PivotArea.DataArea) { Caption = "Pişmiş Fireli (₺)" };
            fieldPismis.CellFormat.FormatType = FormatType.Numeric;
            fieldPismis.CellFormat.FormatString = "n2";

            var fieldFireFark = new PivotGridField("FireFarki", PivotArea.DataArea) { Caption = "Fire Kaybı (₺)" };
            fieldFireFark.CellFormat.FormatType = FormatType.Numeric;
            fieldFireFark.CellFormat.FormatString = "n2";

            var fieldKalori = new PivotGridField("ToplamKalori", PivotArea.DataArea) { Caption = "Kalori (kcal)" };
            fieldKalori.CellFormat.FormatType = FormatType.Numeric;
            fieldKalori.CellFormat.FormatString = "n0";

            _pivotGrid.Fields.AddRange(new[]
            {
                fieldKategori, fieldMalzeme, fieldOopSinif,
                fieldGramaj, fieldHam, fieldPismis, fieldFireFark, fieldKalori
            });

            Controls.Add(_pivotGrid);
            Controls.Add(pnlKartlar);
            Controls.Add(pnlUst);
        }

        private void VerileriYukle()
        {
            _analizVerisi = _analizManager.MalzemeListesiAnalizEt(_seciliMalzemeler, _porsiyon);
            _pivotGrid.DataSource = _analizVerisi;
            _pivotGrid.BestFit();
            OzetKartlariGuncelle();
        }

        private void OzetKartlariGuncelle()
        {
            decimal hamToplam = _analizVerisi.Sum(x => x.HamMaliyet);
            decimal pismisToplam = _analizVerisi.Sum(x => x.PismisMaliyet);
            decimal fireFarki = pismisToplam - hamToplam;
            decimal toplamKalori = _analizVerisi.Sum(x => x.ToplamKalori);
            decimal porsiyonMaliyet = pismisToplam / _porsiyon;
            decimal marj = _nudKarMarji.Value / 100m;
            decimal onerilenSatisFiyati = porsiyonMaliyet * (1 + marj);

            _lblOzetKart.Text =
                $"🍽 {_porsiyon} Porsiyon Ham: {hamToplam:N2} ₺   |   🔥 Pişmiş Fireli Toplam: {pismisToplam:N2} ₺ (+{fireFarki:N2} ₺ fire)   |   " +
                $"💰 Porsiyon Maliyet: {porsiyonMaliyet:N2} ₺   |   🏷 Önerilen Menü Satış Fiyatı: {onerilenSatisFiyati:N2} ₺   |   ⚡ {toplamKalori:N0} kcal";

            var alerjenler = _analizVerisi
                .Where(x => x.Alerjenler != "Alerjen Yok")
                .Select(x => $"{x.MalzemeAdi} ({x.Alerjenler})")
                .ToList();

            if (alerjenler.Count > 0)
            {
                _lblAlerjenKart.BackColor = Color.FromArgb(254, 242, 242);
                _lblAlerjenKart.ForeColor = Color.FromArgb(185, 28, 28);
                _lblAlerjenKart.Text = $"⚠ IAlerjenIcerir Tespiti: {string.Join("  •  ", alerjenler)}";
            }
            else
            {
                _lblAlerjenKart.BackColor = Color.FromArgb(236, 253, 245);
                _lblAlerjenKart.ForeColor = Color.FromArgb(5, 150, 105);
                _lblAlerjenKart.Text = "✓ IAlerjenIcerir Tespiti: Seçili reçete malzemelerinde majör alerjen bulunmamaktadır.";
            }
        }
    }
}