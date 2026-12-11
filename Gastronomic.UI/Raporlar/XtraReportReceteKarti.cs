using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using Gastronomic.Business.Concrete;

namespace Gastronomic.UI.Raporlar
{
    public class XtraReportReceteKarti : XtraReport
    {
        private TopMarginBand topMarginBand1;
        private DetailBand detailBand1;
        private BottomMarginBand bottomMarginBand1;

        public XtraReportReceteKarti(
            string tarifAdi,
            string sefAdi,
            int porsiyon,
            int sureDk,
            List<string> malzemeler,
            List<string> adimlar,
            List<MalzemeMaliyetAnalizDto> maliyetAnalizi)
        {
            PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
            Margins = new DevExpress.Drawing.DXMargins(45, 45, 45, 45);

            var reportHeader = new ReportHeaderBand { HeightF = 115 };
            var detailBand = new DetailBand { HeightF = 560 };
            var pageFooter = new PageFooterBand { HeightF = 35 };

            Bands.AddRange(new Band[] { reportHeader, detailBand, pageFooter });

            // ÜST BAŞLIK BANDI
            var lblMarka = new XRLabel
            {
                Text = "GASTRONOMIC AI  |  PREMIUM ŞEF REÇETE & MALİYET KARTI",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(217, 119, 6),
                LocationF = new PointF(0, 0),
                SizeF = new SizeF(700, 22)
            };

            var lblBaslik = new XRLabel
            {
                Text = tarifAdi.ToUpperInvariant(),
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = Color.FromArgb(20, 25, 33),
                LocationF = new PointF(0, 26),
                SizeF = new SizeF(700, 36)
            };

            decimal toplamHam = maliyetAnalizi.Sum(x => x.HamMaliyet);
            decimal toplamPismis = maliyetAnalizi.Sum(x => x.PismisMaliyet);
            decimal toplamKalori = maliyetAnalizi.Sum(x => x.ToplamKalori);
            decimal porsiyonMaliyet = porsiyon > 0 ? toplamPismis / porsiyon : toplamPismis;

            var lblMeta = new XRLabel
            {
                Text = $"Hazırlayan: {sefAdi}   |   Porsiyon: {porsiyon} Kişilik   |   Süre: {sureDk} Dk   |   Tarih: {DateTime.Now:dd.MM.yyyy}",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(71, 85, 105),
                LocationF = new PointF(0, 66),
                SizeF = new SizeF(700, 22)
            };

            var lblOzetKutusu = new XRLabel
            {
                Text = $"Ham Maliyet: {toplamHam:N2} ₺   |   Pişmiş Fireli Maliyet: {toplamPismis:N2} ₺   |   Porsiyon Başı: {porsiyonMaliyet:N2} ₺   |   Toplam Kalori: {toplamKalori:N0} kcal",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(30, 41, 59),
                Padding = new PaddingInfo(8, 8, 4, 4),
                LocationF = new PointF(0, 92),
                SizeF = new SizeF(700, 26)
            };

            reportHeader.Controls.AddRange(new XRControl[] { lblMarka, lblBaslik, lblMeta, lblOzetKutusu });

            // DETAY BANDI: MALZEME & ALERJEN LİSTESİ + HAZIRLANIŞ ADIMLARI
            var alerjenler = maliyetAnalizi
                .Select(x => x.Alerjenler)
                .Where(a => !string.IsNullOrWhiteSpace(a) && a != "Alerjen Yok" && a != "Yok")
                .Distinct()
                .ToList();

            string alerjenUyari = alerjenler.Count > 0
                ? $"⚠ ALERJEN UYARISI: {string.Join(" | ", alerjenler)}"
                : "✓ ALERJEN DURUMU: Bilinen majör alerjen tespit edilmedi.";

            var lblAlerjen = new XRLabel
            {
                Text = alerjenUyari,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = alerjenler.Count > 0 ? Color.FromArgb(185, 28, 28) : Color.FromArgb(5, 150, 105),
                LocationF = new PointF(0, 8),
                SizeF = new SizeF(700, 24)
            };

            var lblMalzemeBaslik = new XRLabel
            {
                Text = "1. REÇETE MALZEMELERİ & FİRE ANALİZİ",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 118, 110),
                LocationF = new PointF(0, 40),
                SizeF = new SizeF(700, 24)
            };

            string malzemeMetni = maliyetAnalizi.Count > 0
                ? string.Join(Environment.NewLine, maliyetAnalizi.Select(m =>
                    $"• {m.MalzemeAdi} ({m.OopSinifi}) — {m.KullanilanGramaj:N0} g/ml | Ham: {m.HamMaliyet:N2} ₺ → Pişmiş: {m.PismisMaliyet:N2} ₺ | {m.ToplamKalori:N0} kcal"))
                : string.Join(Environment.NewLine, malzemeler.Select(m => $"• {m}"));

            var lblMalzemeIcerik = new XRLabel
            {
                Text = malzemeMetni,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(30, 41, 59),
                Multiline = true,
                WordWrap = true,
                CanGrow = true,
                LocationF = new PointF(0, 68),
                SizeF = new SizeF(700, 140)
            };

            var lblAdimBaslik = new XRLabel
            {
                Text = "2. ŞEFİN ADIM ADIM HAZIRLANIŞ REHBERİ",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(217, 119, 6),
                LocationF = new PointF(0, 220),
                SizeF = new SizeF(700, 24)
            };

            string adimMetni = adimlar.Count > 0
                ? string.Join(Environment.NewLine + Environment.NewLine, adimlar.Select((a, idx) => $"{idx + 1}. {a}"))
                : "Hazırlanış adımı bulunamadı.";

            var lblAdimIcerik = new XRLabel
            {
                Text = adimMetni,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(30, 41, 59),
                Multiline = true,
                WordWrap = true,
                CanGrow = true,
                LocationF = new PointF(0, 248),
                SizeF = new SizeF(700, 300)
            };

            detailBand.Controls.AddRange(new XRControl[]
            {
                lblAlerjen, lblMalzemeBaslik, lblMalzemeIcerik, lblAdimBaslik, lblAdimIcerik
            });

            var lblFooter = new XRLabel
            {
                Text = "Gastronomic AI Akıllı Mutfak & Restoran Maliyet Otomasyonu — DevExpress XtraReport Çıktısı",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                ForeColor = Color.Gray,
                LocationF = new PointF(0, 8),
                SizeF = new SizeF(700, 20)
            };
            pageFooter.Controls.Add(lblFooter);
        }

        private void InitializeComponent()
        {
            this.topMarginBand1 = new DevExpress.XtraReports.UI.TopMarginBand();
            this.detailBand1 = new DevExpress.XtraReports.UI.DetailBand();
            this.bottomMarginBand1 = new DevExpress.XtraReports.UI.BottomMarginBand();
            ((System.ComponentModel.ISupportInitialize)(this)).BeginInit();
            // 
            // topMarginBand1
            // 
            this.topMarginBand1.Name = "topMarginBand1";
            // 
            // detailBand1
            // 
            this.detailBand1.Name = "detailBand1";
            // 
            // bottomMarginBand1
            // 
            this.bottomMarginBand1.Name = "bottomMarginBand1";
            // 
            // XtraReportReceteKarti
            // 
            this.Bands.AddRange(new DevExpress.XtraReports.UI.Band[] {
            this.topMarginBand1,
            this.detailBand1,
            this.bottomMarginBand1});
            this.Version = "24.1";
            ((System.ComponentModel.ISupportInitialize)(this)).EndInit();

        }
    }
}
