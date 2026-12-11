using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Gastronomic.Business.Concrete;
using Gastronomic.Entities.Concrete;
using Gastronomic.Entities.Enums;

namespace Gastronomic.UI
{
    public class FrmPremiumYukselt : XtraForm
    {
        private readonly KullaniciManager _kullaniciManager = new KullaniciManager();

        public bool YukseltmeBasarili { get; private set; }
        public bool GirisEkraninaYonlendir { get; private set; }

        public FrmPremiumYukselt()
        {
            ArayuzuKur();
        }

        private void ArayuzuKur()
        {
            Text = "Gastronomic AI  |  Premium Üyelik";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(500, 420);
            BackColor = Color.White;

            var lblUst = new LabelControl
            {
                Text = "👑  GASTRONOMIC PREMIUM ÜYELİK",
                Location = new Point(28, 24),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(444, 30)
            };
            lblUst.Appearance.Font = new Font("Segoe UI", 13.5F, FontStyle.Bold);
            lblUst.Appearance.ForeColor = Color.FromArgb(217, 119, 6);

            string aciklamaMetni = AktifOturum.MisafirMi
                ? "Şu anda Misafir Modundasınız. Premium Üye olmak için önce ücretsiz bir hesap oluşturmanız veya giriş yapmanız gerekir."
                : $"Merhaba {AktifOturum.GosterimAdi}, hesabınızı tek tıkla Premium Üyeliğe yükselterek tüm profesyonel araçların kilidini açabilirsiniz:";

            var lblAciklama = new LabelControl
            {
                Text = aciklamaMetni,
                Location = new Point(28, 60),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(444, 48)
            };
            lblAciklama.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            lblAciklama.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
            lblAciklama.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            var pnlOzellikler = new PanelControl
            {
                Location = new Point(28, 118),
                Size = new Size(444, 195),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple
            };
            pnlOzellikler.LookAndFeel.UseDefaultLookAndFeel = false;
            pnlOzellikler.LookAndFeel.Style = LookAndFeelStyle.Flat;
            pnlOzellikler.Appearance.BackColor = Color.FromArgb(248, 250, 252);
            pnlOzellikler.Appearance.Options.UseBackColor = true;

            var lblListe = new LabelControl
            {
                Text = "✓  OOP Pişmiş Maliyet, Fire & Alerjen Analizi (PivotGrid)\n\n" +
                       "✓  Haftalık Restoran Menü Takvimi Planlayıcı (Scheduler)\n\n" +
                       "✓  Tek Tıkla Profesyonel PDF Reçete & Maliyet Kartı (XtraReport)\n\n" +
                       "✓  Sınırsız AI Tarif Üretimi ve Şefe Soru Sor Desteği",
                Location = new Point(18, 18),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(408, 160)
            };
            lblListe.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblListe.Appearance.ForeColor = Color.FromArgb(30, 41, 59);
            pnlOzellikler.Controls.Add(lblListe);

            var btnYukselt = new SimpleButton
            {
                Text = AktifOturum.MisafirMi ? "🔑  Giriş / Kayıt Ekranına Git" : "⭐  Hemen Premium Üye Ol",
                Location = new Point(28, 334),
                Size = new Size(305, 46),
                Cursor = Cursors.Hand
            };
            btnYukselt.LookAndFeel.UseDefaultLookAndFeel = false;
            btnYukselt.LookAndFeel.Style = LookAndFeelStyle.UltraFlat;
            btnYukselt.Appearance.BackColor = Color.FromArgb(217, 119, 6);
            btnYukselt.Appearance.ForeColor = Color.White;
            btnYukselt.Appearance.Font = new Font("Segoe UI", 10.2F, FontStyle.Bold);
            btnYukselt.Appearance.Options.UseBackColor = true;
            btnYukselt.Appearance.Options.UseForeColor = true;
            btnYukselt.Appearance.Options.UseFont = true;
            btnYukselt.Click += BtnYukselt_Click;

            var btnVazgec = new SimpleButton
            {
                Text = "Vazgeç",
                Location = new Point(345, 334),
                Size = new Size(127, 46),
                Cursor = Cursors.Hand
            };
            btnVazgec.LookAndFeel.UseDefaultLookAndFeel = false;
            btnVazgec.LookAndFeel.Style = LookAndFeelStyle.UltraFlat;
            btnVazgec.Appearance.BackColor = Color.FromArgb(226, 232, 240);
            btnVazgec.Appearance.ForeColor = Color.FromArgb(30, 41, 59);
            btnVazgec.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnVazgec.Appearance.Options.UseBackColor = true;
            btnVazgec.Appearance.Options.UseForeColor = true;
            btnVazgec.Appearance.Options.UseFont = true;
            btnVazgec.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lblUst, lblAciklama, pnlOzellikler, btnYukselt, btnVazgec });
        }

        private void BtnYukselt_Click(object? sender, EventArgs e)
        {
            try
            {
                if (AktifOturum.MevcutKullanici == null || AktifOturum.MisafirMi)
                {
                    GirisEkraninaYonlendir = true;
                    Close();
                    return;
                }

                var guncelKullanici = _kullaniciManager.PremiumUyelikAktifEt(AktifOturum.MevcutKullanici.Id);
                guncelKullanici.UyelikTipi = UyelikTipi.Premium;
                AktifOturum.GirisYap(guncelKullanici);
                YukseltmeBasarili = true;

                XtraMessageBox.Show("Tebrikler! Hesabınız Premium Üye seviyesine yükseltildi. Tüm Premium araçların kilidi açıldı.",
                    "Premium Üyelik Aktif", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Üyelik yükseltilirken hata oluştu: {ex.Message}",
                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}