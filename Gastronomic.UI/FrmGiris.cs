using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Gastronomic.DataAccess.Context;
using Gastronomic.Entities.Concrete;
using Gastronomic.Entities.Enums;

namespace Gastronomic.UI
{
    public partial class FrmGiris : XtraForm
    {
        private bool _kayitModu;

        private SimpleButton btnSekmeGiris = null!;
        private SimpleButton btnSekmeKayit = null!;
        private LabelControl lblFormBaslik = null!;
        private LabelControl lblAdSoyadBaslik = null!;
        private TextEdit txtAdSoyad = null!;
        private TextEdit txtKullaniciAdi = null!;
        private TextEdit txtSifre = null!;
        private SimpleButton btnAnaIslem = null!;

        private static readonly Color RenkGeceLacivert = Color.FromArgb(13, 27, 42);
        private static readonly Color RenkKraliyetLacivert = Color.FromArgb(30, 58, 138);
        private static readonly Color RenkSafirMavi = Color.FromArgb(29, 78, 216);
        private static readonly Color RenkOkyanusMavi = Color.FromArgb(2, 132, 199);
        private static readonly Color RenkZeminBuzMavi = Color.FromArgb(234, 242, 254);
        private static readonly Color RenkPasif = Color.FromArgb(226, 236, 250);
        private static readonly Color RenkMetinKoyu = Color.FromArgb(15, 23, 42);

        public FrmGiris()
        {
            GirisArayuzunuKur();
        }

        private void GirisArayuzunuKur()
        {
            SuspendLayout();
            Controls.Clear();

            AutoScaleMode = AutoScaleMode.Font;
            Text = "GASTRO AI | Akıllı Mutfak & Restoran Yönetim Stüdyosu";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(960, 580);
            BackColor = RenkZeminBuzMavi;

            var tblRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            tblRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
            tblRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
            tblRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // SOL KOYU LACİVERT MARKA PANELİ
            var pnlSol = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkGeceLacivert,
                Padding = new Padding(38, 56, 34, 38)
            };

            var lblUstEtiket = new LabelControl
            {
                Text = "AKILLI MUTFAK YÖNETİM PLATFORMU",
                Dock = DockStyle.Top,
                Height = 22,
                UseMnemonic = false
            };
            lblUstEtiket.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblUstEtiket.Appearance.ForeColor = Color.FromArgb(125, 211, 252);

            var lblMarka = new LabelControl
            {
                Text = "GASTRO AI",
                Dock = DockStyle.Top,
                Height = 46,
                UseMnemonic = false
            };
            lblMarka.Appearance.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
            lblMarka.Appearance.ForeColor = Color.White;

            var lblAciklama = new LabelControl
            {
                Text = "Kişisel kiler stoklarınızı yönetin, elinizdeki malzemelerle yapay zeka destekli tuzlu yemek ve tatlı reçeteleri üretin, maliyet ve fire analizlerinizi tek panelden takip edin.",
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 350,
                Padding = new Padding(0, 14, 0, 20),
                UseMnemonic = false
            };
            lblAciklama.Appearance.Font = new Font("Segoe UI", 10F);
            lblAciklama.Appearance.ForeColor = Color.FromArgb(203, 213, 225);

            var pnlOzellikKart = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 135,
                BackColor = Color.FromArgb(20, 38, 61),
                Padding = new Padding(18, 14, 18, 14)
            };

            var lblOzellikler = new LabelControl
            {
                Text = "• Kişisel Kiler & Son Kullanma Tarihi Takibi\n• Tuzlu Mutfak & Pastacılık AI Reçete Motoru\n• OOP Pişmiş Maliyet, Fire & Kalori Analizi\n• Profesyonel PDF Reçete Kartı Çıktısı",
                Dock = DockStyle.Fill,
                UseMnemonic = false
            };
            lblOzellikler.Appearance.Font = new Font("Segoe UI", 9.2F, FontStyle.Bold);
            lblOzellikler.Appearance.ForeColor = Color.FromArgb(191, 219, 254);
            pnlOzellikKart.Controls.Add(lblOzellikler);

            pnlSol.Controls.Add(pnlOzellikKart);
            pnlSol.Controls.Add(lblAciklama);
            pnlSol.Controls.Add(lblMarka);
            pnlSol.Controls.Add(lblUstEtiket);

            // SAĞ BUZ MAVİSİ & BEYAZ GİRİŞ FORMU ALANI
            var pnlSagZemin = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkZeminBuzMavi,
                Padding = new Padding(36, 34, 36, 34)
            };

            var pnlKart = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(28, 24, 28, 24)
            };

            var pnlSekme = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Color.White };
            btnSekmeGiris = ButonOlustur("Giriş Yap", 180, 36, RenkKraliyetLacivert, Color.White, 9.8F);
            btnSekmeGiris.Location = new Point(0, 0);
            btnSekmeGiris.Click += (s, e) => ModAyarla(false);

            btnSekmeKayit = ButonOlustur("Yeni Hesap Oluştur", 195, 36, RenkPasif, RenkMetinKoyu, 9.8F);
            btnSekmeKayit.Location = new Point(190, 0);
            btnSekmeKayit.Click += (s, e) => ModAyarla(true);

            pnlSekme.Controls.Add(btnSekmeGiris);
            pnlSekme.Controls.Add(btnSekmeKayit);

            lblFormBaslik = new LabelControl
            {
                Text = "Hesabınıza Giriş Yapın",
                Dock = DockStyle.Top,
                Height = 36,
                Padding = new Padding(0, 8, 0, 0),
                UseMnemonic = false
            };
            lblFormBaslik.Appearance.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblFormBaslik.Appearance.ForeColor = RenkMetinKoyu;

            var pnlAlanlar = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 12, 0, 0),
                BackColor = Color.White
            };

            lblAdSoyadBaslik = AlanBasligiOlustur("Ad Soyad", 0);
            txtAdSoyad = GirisKutusuOlustur(24, "Adınız ve soyadınız...");
            lblAdSoyadBaslik.Visible = false;
            txtAdSoyad.Visible = false;

            var lblKullanici = AlanBasligiOlustur("Kullanıcı Adı", 68);
            txtKullaniciAdi = GirisKutusuOlustur(92, "Kullanıcı adınızı girin...");

            var lblSifre = AlanBasligiOlustur("Şifre", 136);
            txtSifre = GirisKutusuOlustur(160, "Şifrenizi girin...");
            txtSifre.Properties.UseSystemPasswordChar = true;

            btnAnaIslem = ButonOlustur("Giriş Yap", 385, 42, RenkSafirMavi, Color.White, 10.2F);
            btnAnaIslem.Location = new Point(0, 212);
            btnAnaIslem.Click += BtnAnaIslem_Click;

            var btnMisafir = ButonOlustur("Kayıt Olmadan Misafir Paneli ile Devam Et", 385, 38, RenkPasif, RenkKraliyetLacivert, 9.2F);
            btnMisafir.Location = new Point(0, 266);
            btnMisafir.Click += (s, e) =>
            {
                AktifOturum.MisafirGirisYap();
                AnaPencereyiAc();
            };

            pnlAlanlar.Controls.AddRange(new Control[]
            {
                lblAdSoyadBaslik, txtAdSoyad,
                lblKullanici, txtKullaniciAdi,
                lblSifre, txtSifre,
                btnAnaIslem, btnMisafir
            });

            pnlKart.Controls.Add(pnlAlanlar);
            pnlKart.Controls.Add(lblFormBaslik);
            pnlKart.Controls.Add(pnlSekme);

            pnlSagZemin.Controls.Add(pnlKart);
            tblRoot.Controls.Add(pnlSol, 0, 0);
            tblRoot.Controls.Add(pnlSagZemin, 1, 0);
            Controls.Add(tblRoot);

            ModAyarla(false);
            ResumeLayout(true);
        }

        private void ModAyarla(bool kayit)
        {
            _kayitModu = kayit;

            lblAdSoyadBaslik.Visible = kayit;
            txtAdSoyad.Visible = kayit;

            btnSekmeGiris.Appearance.BackColor = !kayit ? RenkKraliyetLacivert : RenkPasif;
            btnSekmeGiris.Appearance.ForeColor = !kayit ? Color.White : RenkMetinKoyu;

            btnSekmeKayit.Appearance.BackColor = kayit ? RenkOkyanusMavi : RenkPasif;
            btnSekmeKayit.Appearance.ForeColor = kayit ? Color.White : RenkMetinKoyu;

            lblFormBaslik.Text = kayit ? "Yeni Şef / Kullanıcı Kaydı" : "Hesabınıza Giriş Yapın";
            btnAnaIslem.Text = kayit ? "Kaydı Tamamla ve Giriş Yap" : "Giriş Yap";
            btnAnaIslem.Appearance.BackColor = kayit ? RenkOkyanusMavi : RenkSafirMavi;
        }

        private void BtnAnaIslem_Click(object? sender, EventArgs e)
        {
            string kAdi = txtKullaniciAdi.Text.Trim();
            string sifre = txtSifre.Text.Trim();

            if (string.IsNullOrWhiteSpace(kAdi) || string.IsNullOrWhiteSpace(sifre))
            {
                XtraMessageBox.Show("Lütfen kullanıcı adı ve şifre alanlarını doldurun.",
                    "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using var db = new GastronomicDbContext();

                if (_kayitModu)
                {
                    string adSoyad = string.IsNullOrWhiteSpace(txtAdSoyad.Text) ? kAdi : txtAdSoyad.Text.Trim();
                    if (db.Kullanicilar.Any(x => x.KullaniciAdi == kAdi))
                    {
                        XtraMessageBox.Show("Bu kullanıcı adı zaten kayıtlı. Lütfen farklı bir kullanıcı adı seçin.",
                            "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    var yeniKullanici = new Kullanici
                    {
                        AdSoyad = adSoyad,
                        KullaniciAdi = kAdi,
                        Sifre = sifre,
                        UyelikTipi = UyelikTipi.Standart
                    };

                    db.Kullanicilar.Add(yeniKullanici);
                    db.SaveChanges();

                    AktifOturum.GirisYap(yeniKullanici);
                    AnaPencereyiAc();
                }
                else
                {
                    var kullanici = db.Kullanicilar.FirstOrDefault(x => x.KullaniciAdi == kAdi && x.Sifre == sifre);
                    if (kullanici == null)
                    {
                        XtraMessageBox.Show("Kullanıcı adı veya şifre hatalı.",
                            "Giriş Başarısız", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    AktifOturum.GirisYap(kullanici);
                    AnaPencereyiAc();
                }
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Veritabanı bağlantısı kurulamadı: {ex.Message}",
                    "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AnaPencereyiAc()
        {
            Hide();
            var anaForm = new FrmAiMutfakAsistani();
            anaForm.FormClosed += (s, e) =>
            {
                if (AktifOturum.MevcutKullanici == null)
                {
                    txtSifre.Text = string.Empty;
                    Show();
                }
                else
                {
                    Close();
                }
            };
            anaForm.Show();
        }

        private static LabelControl AlanBasligiOlustur(string metin, int y)
        {
            var lbl = new LabelControl
            {
                Text = metin,
                AutoSizeMode = LabelAutoSizeMode.None,
                Location = new Point(0, y),
                Size = new Size(385, 22),
                UseMnemonic = false
            };
            lbl.Appearance.Font = new Font("Segoe UI", 9.2F, FontStyle.Bold);
            lbl.Appearance.ForeColor = RenkMetinKoyu;
            return lbl;
        }

        private static TextEdit GirisKutusuOlustur(int y, string ipucu)
        {
            var txt = new TextEdit
            {
                Location = new Point(0, y),
                Size = new Size(385, 34)
            };
            txt.Properties.NullValuePrompt = ipucu;
            txt.Properties.NullValuePromptShowForEmptyValue = true;
            txt.Properties.Appearance.Font = new Font("Segoe UI", 10F);
            return txt;
        }

        private static SimpleButton ButonOlustur(string metin, int w, int h, Color arkaPlan, Color yaziRengi, float fontSize)
        {
            var btn = new SimpleButton
            {
                Text = metin,
                Size = new Size(w, h),
                Cursor = Cursors.Hand,
                AllowFocus = false
            };
            btn.LookAndFeel.UseDefaultLookAndFeel = false;
            btn.LookAndFeel.Style = LookAndFeelStyle.UltraFlat;
            btn.Appearance.BackColor = arkaPlan;
            btn.Appearance.ForeColor = yaziRengi;
            btn.Appearance.Font = new Font("Segoe UI", fontSize, FontStyle.Bold);
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
            return btn;
        }
    }
}