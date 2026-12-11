using System;
using System.Drawing;
using System.Windows.Forms;
using Gastronomic.Business.Concrete;
using Gastronomic.Entities.Concrete;

namespace Gastronomic.UI
{
    public class FrmGiris : Form
    {
        private readonly KullaniciManager _kullaniciManager;

        private TextBox txtGirisKullanici = null!;
        private TextBox txtGirisSifre = null!;
        private TextBox txtKayitAdSoyad = null!;
        private TextBox txtKayitKullaniciAdi = null!;
        private TextBox txtKayitEposta = null!;
        private TextBox txtKayitSifre = null!;

        private Panel pnlTabGiris = null!;
        private Panel pnlTabKayit = null!;
        private Button btnTabGiris = null!;
        private Button btnTabKayit = null!;

        public FrmGiris()
        {
            _kullaniciManager = new KullaniciManager();
            ArayuzuOlustur();
        }

        private void ArayuzuOlustur()
        {
            Text = "Gastronomic AI | Mutfak Yönetim & Akıllı Şef Platformu";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(920, 560);
            BackColor = Color.FromArgb(24, 28, 35);

            // SOL MARKA & ÖZELLİK PANELİ
            var pnlSol = new Panel
            {
                Dock = DockStyle.Left,
                Width = 390,
                BackColor = Color.FromArgb(18, 22, 28)
            };

            var lblMarkaUst = new Label
            {
                Text = "GASTRONOMIC AI",
                Location = new Point(36, 48),
                Size = new Size(320, 26),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(245, 158, 11)
            };

            var lblBaslik = new Label
            {
                Text = "Akıllı Mutfak &\nGurme Tarif\nAsistanı",
                Location = new Point(36, 84),
                Size = new Size(320, 145),
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                ForeColor = Color.White
            };

            var lblAciklama = new Label
            {
                Text = "• Eldeki malzemeler ve özel baharatlarla\n  saniyeler içinde yapay zeka reçetesi üretin.\n\n" +
                       "• Fire, maliyet ve kalori analizleriyle\n  mutfak stoklarınızı sıfır israfla yönetin.\n\n" +
                       "• Kayıtlı üye olun veya misafir paneliyle\n  anında mutfağa adım atın.",
                Location = new Point(36, 250),
                Size = new Size(320, 195),
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                ForeColor = Color.FromArgb(180, 190, 205)
            };

            var lblTestBilgi = new Label
            {
                Text = "Demo Hesap:  sef / 1234   |   Premium Üye:  pro / 1234",
                Location = new Point(36, 495),
                Size = new Size(340, 24),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(130, 145, 165)
            };



            pnlSol.Controls.AddRange(new Control[] { lblMarkaUst, lblBaslik, lblAciklama, lblTestBilgi });

            // SAĞ GİRİŞ / KAYIT / MİSAFİR PANELİ
            var pnlSag = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 35, 44)
            };

            // ÜST SEKME BUTONLARI
            btnTabGiris = YeniSekmeButonu("Giriş Yap", 40, 32, 224, true);
            btnTabGiris.Click += (s, e) => SekmeDegistir(true);

            btnTabKayit = YeniSekmeButonu("Yeni Kayıt Ol", 266, 32, 224, false);
            btnTabKayit.Click += (s, e) => SekmeDegistir(false);

            // SEKME 1 PANELİ: GİRİŞ YAP
            pnlTabGiris = new Panel
            {
                Location = new Point(40, 76),
                Size = new Size(450, 370),
                BackColor = Color.FromArgb(38, 44, 56)
            };

            var lblGirisBaslik = YeniEtiket("Hoş Geldiniz, Şef", 28, 26, 15F, true, Color.White);
            var lblKul = YeniEtiket("Kullanıcı Adı veya E-Posta", 28, 78, 9.5F, false, Color.FromArgb(180, 190, 205));
            txtGirisKullanici = YeniInput(28, 102, 394, "Örn: sef");

            var lblSif = YeniEtiket("Şifre", 28, 160, 9.5F, false, Color.FromArgb(180, 190, 205));
            txtGirisSifre = YeniInput(28, 184, 394, "••••", true);

            var btnGiris = YeniButon("Sisteme Giriş Yap", 28, 254, 394, 46, Color.FromArgb(217, 119, 6));
            btnGiris.Click += BtnGiris_Click;

            pnlTabGiris.Controls.AddRange(new Control[]
            {
                lblGirisBaslik, lblKul, txtGirisKullanici, lblSif, txtGirisSifre, btnGiris
            });

            // SEKME 2 PANELİ: KAYIT OL
            pnlTabKayit = new Panel
            {
                Location = new Point(40, 76),
                Size = new Size(450, 370),
                BackColor = Color.FromArgb(38, 44, 56),
                Visible = false
            };

            var lblAd = YeniEtiket("Ad Soyad", 28, 18, 9F, false, Color.FromArgb(180, 190, 205));
            txtKayitAdSoyad = YeniInput(28, 40, 394, "Örn: Zeynep Kaya");

            var lblKAdi = YeniEtiket("Kullanıcı Adı", 28, 86, 9F, false, Color.FromArgb(180, 190, 205));
            txtKayitKullaniciAdi = YeniInput(28, 108, 394, "Örn: zeynep_sef");

            var lblMail = YeniEtiket("E-Posta Adresi", 28, 154, 9F, false, Color.FromArgb(180, 190, 205));
            txtKayitEposta = YeniInput(28, 176, 394, "ornek@mail.com");

            var lblKSifre = YeniEtiket("Şifre (En az 4 karakter)", 28, 222, 9F, false, Color.FromArgb(180, 190, 205));
            txtKayitSifre = YeniInput(28, 244, 394, "••••", true);

            var btnKayit = YeniButon("Ücretsiz Hesap Oluştur ve Başla", 28, 302, 394, 44, Color.FromArgb(5, 150, 105));
            btnKayit.Click += BtnKayit_Click;

            pnlTabKayit.Controls.AddRange(new Control[]
            {
                lblAd, txtKayitAdSoyad, lblKAdi, txtKayitKullaniciAdi,
                lblMail, txtKayitEposta, lblKSifre, txtKayitSifre, btnKayit
            });

            // ALT MİSAFİR PANELİ BUTONU
            var btnMisafir = YeniButon("Kayıt Olmadan Misafir Paneli ile Devam Et  →", 40, 468, 450, 46, Color.FromArgb(55, 65, 81));
            btnMisafir.Click += BtnMisafir_Click;

            pnlSag.Controls.AddRange(new Control[] { btnTabGiris, btnTabKayit, pnlTabGiris, pnlTabKayit, btnMisafir });

            Controls.Add(pnlSag);
            Controls.Add(pnlSol);
        }

        private void SekmeDegistir(bool girisSecili)
        {
            pnlTabGiris.Visible = girisSecili;
            pnlTabKayit.Visible = !girisSecili;

            btnTabGiris.BackColor = girisSecili ? Color.FromArgb(217, 119, 6) : Color.FromArgb(45, 52, 66);
            btnTabKayit.BackColor = !girisSecili ? Color.FromArgb(5, 150, 105) : Color.FromArgb(45, 52, 66);
        }

        private Button YeniSekmeButonu(string metin, int x, int y, int genislik, bool aktif)
        {
            var btn = new Button
            {
                Text = metin,
                Location = new Point(x, y),
                Size = new Size(genislik, 42),
                FlatStyle = FlatStyle.Flat,
                BackColor = aktif ? Color.FromArgb(217, 119, 6) : Color.FromArgb(45, 52, 66),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private Label YeniEtiket(string metin, int x, int y, float punto, bool kalin, Color renk)
        {
            return new Label
            {
                Text = metin,
                Location = new Point(x, y),
                AutoSize = true,
                Font = new Font("Segoe UI", punto, kalin ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = renk
            };
        }

        private TextBox YeniInput(int x, int y, int genislik, string placeholder, bool sifreMi = false)
        {
            var txt = new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(genislik, 32),
                Font = new Font("Segoe UI", 11F),
                BackColor = Color.FromArgb(24, 28, 35),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = placeholder
            };
            if (sifreMi)
                txt.PasswordChar = '●';
            return txt;
        }

        private Button YeniButon(string metin, int x, int y, int genislik, int yukseklik, Color arkaPlan)
        {
            var btn = new Button
            {
                Text = metin,
                Location = new Point(x, y),
                Size = new Size(genislik, yukseklik),
                FlatStyle = FlatStyle.Flat,
                BackColor = arkaPlan,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void BtnGiris_Click(object? sender, EventArgs e)
        {
            try
            {
                _kullaniciManager.GirisYap(txtGirisKullanici.Text, txtGirisSifre.Text);
                AnaEkraniAc();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Giriş Başarısız", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnKayit_Click(object? sender, EventArgs e)
        {
            try
            {
                _kullaniciManager.KayitOl(
                    txtKayitAdSoyad.Text,
                    txtKayitKullaniciAdi.Text,
                    txtKayitEposta.Text,
                    txtKayitSifre.Text);

                MessageBox.Show("Hesabınız başarıyla oluşturuldu! Şef stüdyosuna yönlendiriliyorsunuz.",
                    "Hoş Geldiniz", MessageBoxButtons.OK, MessageBoxIcon.Information);

                AnaEkraniAc();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnMisafir_Click(object? sender, EventArgs e)
        {
            AktifOturum.MisafirGirisYap();
            AnaEkraniAc();
        }

        private void AnaEkraniAc()
        {
            Hide();
            using var anaForm = new FrmAiMutfakAsistani();
            anaForm.ShowDialog();

            if (AktifOturum.MevcutKullanici == null)
            {
                txtGirisSifre.Text = string.Empty;
                Show();
            }
            else
            {
                Close();
            }
        }
    }
}