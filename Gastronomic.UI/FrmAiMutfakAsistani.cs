using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using Gastronomic.Business.Abstract;
using Gastronomic.Business.Concrete;
using Gastronomic.DataAccess.Context;
using Gastronomic.Entities.Abstract;
using Gastronomic.Entities.Concrete;
using Gastronomic.Entities.Dtos;
using Gastronomic.Entities.Enums;

namespace Gastronomic.UI
{
    public partial class FrmAiMutfakAsistani : Form
    {
        // Servisler
        private readonly IAiService _aiService = new GeminiManager();
        private readonly PremiumAnalizManager _analizManager = new PremiumAnalizManager();

        // Veri Önbellekleri
        private List<Malzeme> _tumKatalog = new();
        private List<KullaniciKilerUrunu> _kisiselKiler = new();
        private readonly List<string> _seciliTarifMalzemeleri = new();
        private readonly List<(string Rol, string Mesaj)> _sohbetGecmisi = new();
        private readonly List<(string UrunAdi, string Miktar, bool Alindi)> _alisverisListesi = new();

        private string _aktifTarifAdi = string.Empty;
        private string _aktifTarifMetni = string.Empty;
        private List<string> _aktifTarifAdimlari = new();
        private int _aktifTarifPorsiyon = 4;
        private int _aktifTarifSureDk = 30;
        private bool _tatliModu = false;
        private bool _kilerKaynagiSecili = true;
        private string _seciliReyon = "Tümü";

        // Ana İskelet Kontrolleri
        private Panel _pnlSidebar = null!;
        private Panel _pnlTopBar = null!;
        private Panel _pnlContentHost = null!;

        // Üst Bar Kontrolleri
        private Label _lblSayfaBaslik = null!;
        private Label _lblSayfaAltBaslik = null!;
        private Label _lblUyelikRozet = null!;
        private Button _btnPremiumOl = null!;
        private Button _btnCikisYap = null!;
        private Label _lblSolKullaniciAdi = null!;
        private Label _lblSolKullaniciRol = null!;

        // Sayfa Panelleri (Tek seferde yalnızca biri görünür)
        private readonly Dictionary<string, Panel> _sayfalar = new();
        private readonly Dictionary<string, Button> _menuButonlari = new();

        // Genel Bakış Kart Etiketleri
        private Label _lblKpiTarifHakki = null!;
        private Label _lblKpiKilerSayisi = null!;
        private Label _lblKpiSktUyari = null!;
        private Label _lblKpiReceteSayisi = null!;
        private FlowLayoutPanel _flwSktOzet = null!;
        private FlowLayoutPanel _flwSonTarifler = null!;

        // Katalog & Kiler Kontrolleri
        private TextBox _txtKatalogAra = null!;
        private FlowLayoutPanel _flwKatalogListe = null!;
        private DataGridView _dgvKisiselKiler = null!;
        private Label _lblKilerSktBanner = null!;

        // AI Tarif Üretimi Kontrolleri
        private Button _btnTurTuzlu = null!;
        private Button _btnTurTatli = null!;
        private Button _btnKaynakKiler = null!;
        private Button _btnKaynakKatalog = null!;
        private FlowLayoutPanel _flwTarifSecilebilirMalzemeler = null!;
        private FlowLayoutPanel _flwSeciliChipAlani = null!;
        private TextBox _txtEkstraMalzeme = null!;
        private NumericUpDown _nudPorsiyon = null!;
        private ComboBox _cmbDiyetFiltre = null!;
        private Label _lblTarifBaslik = null!;
        private Label _lblTarifMeta = null!;
        private Label _lblPremiumKaloriAlerjen = null!;
        private RichTextBox _rtbTarifIcerik = null!;
        private RichTextBox _rtbSefSohbet = null!;
        private TextBox _txtSefSoru = null!;
        private Label _lblSoruHakkiBilgi = null!;

        // Reçete Defteri & Alışveriş Listesi
        private FlowLayoutPanel _flwReceteKartlari = null!;
        private DataGridView _dgvAlisveris = null!;

        // Renk Paleti
        private static readonly Color RenkSidebar = Color.FromArgb(24, 30, 41);
        private static readonly Color RenkArkaPlan = Color.FromArgb(246, 245, 240);
        private static readonly Color RenkTuruncu = Color.FromArgb(217, 119, 6);
        private static readonly Color RenkYesil = Color.FromArgb(16, 138, 101);
        private static readonly Color RenkKoyuYazi = Color.FromArgb(30, 35, 45);
        private static readonly Color RenkGriYazi = Color.FromArgb(107, 114, 128);

        public FrmAiMutfakAsistani()
        {
            InitializeComponent();
            VeritabaniniHazirlaVeYukle();
            AnaIskeletiKur();
            SayfalariOlustur();
            YetkileriVeRozetleriGuncelle();
            SayfaAc("GenelBakis");
        }

        #region 1. Veritabanı Başlatma ve Kiler CRUD

        private void VeritabaniniHazirlaVeYukle()
        {
            try
            {
                using var ctx = new GastronomicDbContext();
                ctx.Database.ExecuteSqlRaw(@"
                    CREATE TABLE IF NOT EXISTS kullanici_kileri (
                        id INT AUTO_INCREMENT PRIMARY KEY,
                        kullanici_id INT NOT NULL,
                        malzeme_id INT NULL,
                        urun_adi VARCHAR(150) NOT NULL,
                        kategori VARCHAR(100) NOT NULL DEFAULT 'Genel',
                        miktar DECIMAL(10,2) NOT NULL DEFAULT 1,
                        birim VARCHAR(30) NOT NULL DEFAULT 'Gram',
                        son_kullanma_tarihi DATETIME NULL,
                        eklenme_tarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

                _tumKatalog = ctx.Malzemeler
                    .OrderBy(m => m.Kategori)
                    .ThenBy(m => m.Ad)
                    .ToList();
            }
            catch
            {
                _tumKatalog = new List<Malzeme>();
            }

            KisiselKileriYukle();
        }

        private void KisiselKileriYukle()
        {
            int kulId = AktifOturum.MevcutKullanici?.Id ?? 0;
            if (kulId == 0)
            {
                if (_kisiselKiler.Count == 0)
                {
                    _kisiselKiler = new List<KullaniciKilerUrunu>
                    {
                        new() { Id = 1, KullaniciId = 0, UrunAdi = "Tavuk Göğsü", Kategori = "Et", Miktar = 500, Birim = "Gram", SonKullanmaTarihi = DateTime.Today.AddDays(3) },
                        new() { Id = 2, KullaniciId = 0, UrunAdi = "Kabak", Kategori = "Sebze", Miktar = 2, Birim = "Adet", SonKullanmaTarihi = DateTime.Today.AddDays(2) },
                        new() { Id = 3, KullaniciId = 0, UrunAdi = "Kekik", Kategori = "Baharatlar & Çeşniler", Miktar = 50, Birim = "Gram", SonKullanmaTarihi = DateTime.Today.AddMonths(6) }
                    };
                }
                return;
            }

            try
            {
                using var ctx = new GastronomicDbContext();
                _kisiselKiler = ctx.Set<KullaniciKilerUrunu>()
                    .Where(k => k.KullaniciId == kulId)
                    .OrderBy(k => k.SonKullanmaTarihi ?? DateTime.MaxValue)
                    .ToList();
            }
            catch
            {
                _kisiselKiler = new List<KullaniciKilerUrunu>();
            }
        }

        private void KilereUrunEkle(string urunAdi, string kategori, decimal miktar, string birim, DateTime? skt, int? malzemeId = null)
        {
            if (string.IsNullOrWhiteSpace(urunAdi)) return;
            int kulId = AktifOturum.MevcutKullanici?.Id ?? 0;

            if (kulId == 0)
            {
                var mevcut = _kisiselKiler.FirstOrDefault(x => x.UrunAdi.Equals(urunAdi, StringComparison.OrdinalIgnoreCase));
                if (mevcut != null)
                {
                    mevcut.Miktar += miktar;
                    mevcut.SonKullanmaTarihi = skt ?? mevcut.SonKullanmaTarihi;
                }
                else
                {
                    _kisiselKiler.Add(new KullaniciKilerUrunu
                    {
                        Id = _kisiselKiler.Count + 1,
                        KullaniciId = 0,
                        MalzemeId = malzemeId,
                        UrunAdi = urunAdi.Trim(),
                        Kategori = kategori,
                        Miktar = miktar,
                        Birim = birim,
                        SonKullanmaTarihi = skt
                    });
                }
            }
            else
            {
                using var ctx = new GastronomicDbContext();
                var set = ctx.Set<KullaniciKilerUrunu>();
                var mevcut = set.FirstOrDefault(x => x.KullaniciId == kulId && x.UrunAdi == urunAdi.Trim());
                if (mevcut != null)
                {
                    mevcut.Miktar += miktar;
                    if (skt.HasValue) mevcut.SonKullanmaTarihi = skt;
                }
                else
                {
                    set.Add(new KullaniciKilerUrunu
                    {
                        KullaniciId = kulId,
                        MalzemeId = malzemeId,
                        UrunAdi = urunAdi.Trim(),
                        Kategori = kategori,
                        Miktar = miktar,
                        Birim = birim,
                        SonKullanmaTarihi = skt
                    });
                }
                ctx.SaveChanges();
                KisiselKileriYukle();
            }

            KilerTablosunuYenile();
            GenelBakisVerileriniYenile();
        }

        #endregion

        #region 2. Ana İskelet (Sidebar + Üst Bar + Tek Aktif İçerik Alanı)

        private void AnaIskeletiKur()
        {
            BackColor = RenkArkaPlan;

            // SOL DİKEY NAVİGASYON MENÜSÜ
            _pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 245,
                BackColor = RenkSidebar,
                Padding = new Padding(14, 18, 14, 14)
            };

            var lblLogo = new Label
            {
                Text = "🍳  GASTRO AI",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(16, 18),
                AutoSize = true
            };

            var lblAltLogo = new Label
            {
                Text = "AKILLI MUTFAK YÖNETİMİ",
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(245, 158, 11),
                Location = new Point(18, 46),
                AutoSize = true
            };

            int y = 84;
            _pnlSidebar.Controls.Add(GrupBasligi("GENEL MENÜ", 18, y)); y += 24;
            MenuButonuEkle("GenelBakis", "📊  Genel Bakış", ref y, false);
            MenuButonuEkle("AiTarif", "✨  AI Tarif Üret", ref y, false);
            MenuButonuEkle("ReceteDefteri", "📖  Reçete Defterim", ref y, false);

            y += 14;
            _pnlSidebar.Controls.Add(GrupBasligi("STOK YÖNETİMİ", 18, y)); y += 24;
            MenuButonuEkle("KatalogVeKiler", "🗄️  Katalog & Kilerim", ref y, false);
            MenuButonuEkle("AlisverisListesi", "🛒  Alışveriş Listesi", ref y, false);

            y += 14;
            _pnlSidebar.Controls.Add(GrupBasligi("PROFESYONEL ARAÇLAR", 18, y)); y += 24;
            MenuButonuEkle("MaliyetAnaliz", "📈  Maliyet, Fire & Kalori", ref y, true);
            MenuButonuEkle("MenuTakvim", "📅  Menü Takvimi", ref y, true);
            MenuButonuEkle("PdfRecete", "📄  PDF Reçete Kartı", ref y, true);

            // Sol Alt Kullanıcı Kartı
            var pnlSolHesap = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 64,
                BackColor = Color.FromArgb(33, 41, 56),
                Padding = new Padding(12, 10, 12, 10)
            };
            _lblSolKullaniciAdi = new Label
            {
                Text = AktifOturum.GosterimAdi,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(12, 10),
                AutoSize = true
            };
            _lblSolKullaniciRol = new Label
            {
                Text = AktifOturum.RozetMetni,
                Font = new Font("Segoe UI", 8F, FontStyle.Regular),
                ForeColor = Color.FromArgb(156, 163, 175),
                Location = new Point(12, 34),
                AutoSize = true
            };
            pnlSolHesap.Controls.AddRange(new Control[] { _lblSolKullaniciAdi, _lblSolKullaniciRol });

            _pnlSidebar.Controls.AddRange(new Control[] { lblLogo, lblAltLogo, pnlSolHesap });

            // ÜST DURUM ÇUBUĞU
            _pnlTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 74,
                BackColor = Color.White,
                Padding = new Padding(24, 12, 24, 12)
            };
            _pnlTopBar.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(229, 231, 235), 1);
                e.Graphics.DrawLine(pen, 0, _pnlTopBar.Height - 1, _pnlTopBar.Width, _pnlTopBar.Height - 1);
            };

            _lblSayfaBaslik = new Label
            {
                Text = "Genel Bakış",
                Font = new Font("Segoe UI", 14.5F, FontStyle.Bold),
                ForeColor = RenkKoyuYazi,
                Location = new Point(24, 12),
                AutoSize = true
            };

            _lblSayfaAltBaslik = new Label
            {
                Text = "Mutfağının bugünkü durumunu tek ekranda takip et.",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = RenkGriYazi,
                Location = new Point(25, 42),
                AutoSize = true
            };

            var flwSagAksiyon = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 8, 0, 0)
            };

            _lblUyelikRozet = new Label
            {
                Text = AktifOturum.RozetMetni,
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(254, 243, 199),
                ForeColor = Color.FromArgb(146, 64, 14),
                Padding = new Padding(12, 8, 12, 8),
                Margin = new Padding(0, 0, 10, 0)
            };

            _btnPremiumOl = new Button
            {
                Text = "⭐ Premium Ol",
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                BackColor = RenkTuruncu,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Padding = new Padding(12, 5, 12, 5),
                Margin = new Padding(0, 0, 10, 0),
                Cursor = Cursors.Hand
            };
            _btnPremiumOl.FlatAppearance.BorderSize = 0;
            _btnPremiumOl.Click += BtnPremiumOl_Click;

            _btnCikisYap = new Button
            {
                Text = "Çıkış Yap",
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(243, 244, 246),
                ForeColor = Color.FromArgb(55, 65, 81),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Padding = new Padding(12, 5, 12, 5),
                Cursor = Cursors.Hand
            };
            _btnCikisYap.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            _btnCikisYap.Click += BtnCikisYap_Click;

            flwSagAksiyon.Controls.AddRange(new Control[] { _lblUyelikRozet, _btnPremiumOl, _btnCikisYap });
            _pnlTopBar.Controls.AddRange(new Control[] { _lblSayfaBaslik, _lblSayfaAltBaslik, flwSagAksiyon });

            // ANA İÇERİK KONTEYNERİ
            _pnlContentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkArkaPlan,
                Padding = new Padding(22)
            };

            Controls.Add(_pnlContentHost);
            Controls.Add(_pnlTopBar);
            Controls.Add(_pnlSidebar);
        }

        private static Label GrupBasligi(string metin, int x, int y) => new()
        {
            Text = metin,
            Location = new Point(x, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(148, 163, 184)
        };

        private void MenuButonuEkle(string anahtar, string metin, ref int y, bool premiumGerekli)
        {
            var btn = new Button
            {
                Text = metin,
                Tag = premiumGerekli,
                Location = new Point(12, y),
                Size = new Size(220, 38),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 8, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = RenkSidebar,
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) => SayfaAc(anahtar);
            _pnlSidebar.Controls.Add(btn);
            _menuButonlari[anahtar] = btn;
            y += 40;
        }

        private void SayfaAc(string anahtar)
        {
            if (anahtar == "ReceteDefteri" && AktifOturum.MisafirMi)
            {
                PremiumUyariGoster("Reçete Defterim arşivi kayıtlı ve Premium üyelere özeldir.");
                return;
            }
            if (anahtar is "MaliyetAnaliz" or "MenuTakvim" or "PdfRecete" && !AktifOturum.PremiumMu)
            {
                PremiumUyariGoster("Maliyet & Fire Analizi, Kalori Hesabı, Menü Takvimi ve PDF Reçete Kartı yalnızca Premium Üyelere açıktır.");
                return;
            }

            if (anahtar == "MaliyetAnaliz")
            {
                var malzemeler = _seciliTarifMalzemeleri.Count > 0
                    ? _seciliTarifMalzemeleri
                    : _kisiselKiler.Select(k => k.UrunAdi).ToList();
                using var frmMaliyet = new FrmPremiumMaliyetAnaliz(malzemeler, _aktifTarifPorsiyon);
                frmMaliyet.ShowDialog(this);
                return;
            }

            if (anahtar is "MenuTakvim" or "PdfRecete")
            {
                var malzemeler = _seciliTarifMalzemeleri.Count > 0
                    ? _seciliTarifMalzemeleri
                    : _kisiselKiler.Select(k => k.UrunAdi).ToList();
                using var frmTakvim = new FrmPremiumMenuTakvim(
                    string.IsNullOrWhiteSpace(_aktifTarifAdi) ? "Şefin Özel Tabağı" : _aktifTarifAdi,
                    malzemeler,
                    _aktifTarifAdimlari.Count > 0 ? _aktifTarifAdimlari : new List<string> { "Malzemeleri hazırlayın.", "Soteleyip servis edin." },
                    _aktifTarifPorsiyon,
                    _aktifTarifSureDk);
                frmTakvim.ShowDialog(this);
                return;
            }

            foreach (var kv in _sayfalar)
                kv.Value.Visible = kv.Key == anahtar;

            foreach (var kv in _menuButonlari)
            {
                bool aktif = kv.Key == anahtar;
                kv.Value.BackColor = aktif ? Color.FromArgb(45, 55, 72) : RenkSidebar;
                kv.Value.ForeColor = aktif ? Color.FromArgb(251, 191, 36) : Color.FromArgb(226, 232, 240);
                kv.Value.Font = new Font("Segoe UI", 9.5F, aktif ? FontStyle.Bold : FontStyle.Regular);
            }

            (_lblSayfaBaslik.Text, _lblSayfaAltBaslik.Text) = anahtar switch
            {
                "GenelBakis" => ("Genel Bakış", "Mutfağının bugünkü durumunu ve yaklaşan SKT uyarılarını tek ekranda takip et."),
                "AiTarif" => ("AI Tarif Üret", "Kişisel kilerinden veya katalogdan malzemelerini seç, şef reçeteni oluştur."),
                "ReceteDefteri" => ("Reçete Defterim", "Kaydettiğin tüm tuzlu ve tatlı tariflerin kişisel arşivi."),
                "KatalogVeKiler" => ("Malzeme Kataloğu & Kişisel Kilerim", "Ortak veritabanı ürünlerini ve hesabına özel kiler stoklarını ayrı yönet."),
                "AlisverisListesi" => ("Alışveriş Listesi", "Eksik stoklarını ve tarif ihtiyaçlarını tek listede takip et."),
                _ => ("Gastro AI", "")
            };

            if (anahtar == "GenelBakis") GenelBakisVerileriniYenile();
            if (anahtar == "KatalogVeKiler") { KatalogListesiniYenile(); KilerTablosunuYenile(); }
            if (anahtar == "AiTarif") TarifMalzemeSecicisiniYenile();
            if (anahtar == "ReceteDefteri") ReceteDefteriniYenile();
        }

        private void PremiumUyariGoster(string mesaj)
        {
            var cevap = MessageBox.Show(
                $"{mesaj}\n\nŞimdi Premium Üye olarak tüm kilitleri açmak ister misiniz?",
                "👑 Premium Üyelere Özel Özellik",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (cevap == DialogResult.Yes)
                BtnPremiumOl_Click(this, EventArgs.Empty);
        }

        private void BtnPremiumOl_Click(object? sender, EventArgs e)
        {
            if (AktifOturum.PremiumMu)
            {
                MessageBox.Show("Hesabınız zaten Premium Üye statüsündedir.", "Premium Üyelik", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var frm = new FrmPremiumYukselt();
            frm.ShowDialog(this);
            YetkileriVeRozetleriGuncelle();
            GenelBakisVerileriniYenile();
        }

        private void BtnCikisYap_Click(object? sender, EventArgs e)
        {
            AktifOturum.CikisYap();
            Close();
        }

        private void YetkileriVeRozetleriGuncelle()
        {
            _lblUyelikRozet.Text = AktifOturum.RozetMetni;
            _lblSolKullaniciAdi.Text = AktifOturum.GosterimAdi;
            _lblSolKullaniciRol.Text = AktifOturum.RozetMetni;

            if (AktifOturum.PremiumMu)
            {
                _lblUyelikRozet.BackColor = Color.FromArgb(209, 250, 229);
                _lblUyelikRozet.ForeColor = Color.FromArgb(6, 95, 70);
                _btnPremiumOl.Text = "👑 Premium Aktif";
                _btnPremiumOl.BackColor = RenkYesil;
            }
            else
            {
                _lblUyelikRozet.BackColor = Color.FromArgb(254, 243, 199);
                _lblUyelikRozet.ForeColor = Color.FromArgb(146, 64, 14);
                _btnPremiumOl.Text = "⭐ Premium Ol";
                _btnPremiumOl.BackColor = RenkTuruncu;
            }

            if (_menuButonlari.TryGetValue("MaliyetAnaliz", out var b1))
                b1.Text = AktifOturum.PremiumMu ? "📈  Maliyet, Fire & Kalori" : "🔒  Maliyet, Fire & Kalori";
            if (_menuButonlari.TryGetValue("MenuTakvim", out var b2))
                b2.Text = AktifOturum.PremiumMu ? "📅  Menü Takvimi" : "🔒  Menü Takvimi";
            if (_menuButonlari.TryGetValue("PdfRecete", out var b3))
                b3.Text = AktifOturum.PremiumMu ? "📄  PDF Reçete Kartı" : "🔒  PDF Reçete Kartı";
        }

        #endregion

        #region 3. Sayfaların Oluşturulması (Yuvarlatılmış Kart Yapısı)

        private void SayfalariOlustur()
        {
            SayfaGenelBakisOlustur();
            SayfaKatalogVeKilerOlustur();
            SayfaAiTarifOlustur();
            SayfaReceteDefteriOlustur();
            SayfaAlisverisListesiOlustur();

            foreach (var pnl in _sayfalar.Values)
            {
                pnl.Dock = DockStyle.Fill;
                pnl.Visible = false;
                _pnlContentHost.Controls.Add(pnl);
            }
        }

        // --- SAYFA 1: GENEL BAKIŞ ---
        private void SayfaGenelBakisOlustur()
        {
            var pnl = new Panel { BackColor = RenkArkaPlan };

            var kartHero = new KartPanel { Dock = DockStyle.Top, Width = 1080, Height = 96, Padding = new Padding(22) };
            var lblHeroBaslik = new Label
            {
                Text = $"Merhaba {AktifOturum.GosterimAdi}! 👋",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = RenkKoyuYazi,
                Location = new Point(22, 18),
                AutoSize = true
            };
            var lblHeroAlt = new Label
            {
                Text = "Kişisel kilerindeki malzemeleri kontrol et veya yapay zeka ile saniyeler içinde yeni bir reçete oluştur.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = RenkGriYazi,
                Location = new Point(22, 50),
                AutoSize = true
            };
            var btnHizliTarif = YeniYuvarlakButon("+ Tarif Oluştur", RenkYesil, Color.White, 155, 40);
            btnHizliTarif.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnHizliTarif.Location = new Point(kartHero.Width - 180, 26);
            btnHizliTarif.Click += (s, e) => SayfaAc("AiTarif");
            kartHero.Controls.AddRange(new Control[] { lblHeroBaslik, lblHeroAlt, btnHizliTarif });

            var tblKpi = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 128,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(0, 14, 0, 14)
            };
            for (int i = 0; i < 4; i++)
                tblKpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));

            tblKpi.Controls.Add(KpiKartiOlustur("Günlük Tarif Hakkı", "Bugün kalan üretim", out _lblKpiTarifHakki, RenkYesil), 0, 0);
            tblKpi.Controls.Add(KpiKartiOlustur("Kilerimdeki Ürün", "Hesabına kayıtlı stok", out _lblKpiKilerSayisi, RenkKoyuYazi), 1, 0);
            tblKpi.Controls.Add(KpiKartiOlustur("SKT Uyarısı", "Yaklaşan son kullanma", out _lblKpiSktUyari, Color.FromArgb(217, 119, 6)), 2, 0);
            tblKpi.Controls.Add(KpiKartiOlustur("Reçetelerim", "Arşivde kayıtlı tarif", out _lblKpiReceteSayisi, RenkKoyuYazi), 3, 0);

            var tblAlt = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            tblAlt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            tblAlt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));

            var kartSonTarifler = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(18) };
            var lblSonBaslik = new Label { Text = "Son Tariflerim", Font = new Font("Segoe UI", 11.5F, FontStyle.Bold), ForeColor = RenkKoyuYazi, Dock = DockStyle.Top, Height = 30 };
            _flwSonTarifler = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
            kartSonTarifler.Controls.AddRange(new Control[] { _flwSonTarifler, lblSonBaslik });

            var kartSkt = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(10, 0, 0, 0), Padding = new Padding(18) };
            var lblSktBaslik = new Label { Text = "⏳ SKT Yaklaşıyor (İsraf Önleme)", Font = new Font("Segoe UI", 11.5F, FontStyle.Bold), ForeColor = Color.FromArgb(180, 83, 9), Dock = DockStyle.Top, Height = 30 };
            _flwSktOzet = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            var btnSktTarifUret = YeniYuvarlakButon("♻ SKT'ye Göre Tarif Üret", Color.FromArgb(254, 243, 199), Color.FromArgb(146, 64, 14), 240, 38);
            btnSktTarifUret.Dock = DockStyle.Bottom;
            btnSktTarifUret.Click += (s, e) =>
            {
                var yaklasanlar = _kisiselKiler
                    .Where(k => k.SonKullanmaTarihi.HasValue && (k.SonKullanmaTarihi.Value.Date - DateTime.Today).Days <= 5)
                    .Select(k => k.UrunAdi)
                    .ToList();
                if (yaklasanlar.Count > 0)
                {
                    _seciliTarifMalzemeleri.Clear();
                    _seciliTarifMalzemeleri.AddRange(yaklasanlar);
                }
                SayfaAc("AiTarif");
            };
            kartSkt.Controls.AddRange(new Control[] { _flwSktOzet, btnSktTarifUret, lblSktBaslik });

            tblAlt.Controls.Add(kartSonTarifler, 0, 0);
            tblAlt.Controls.Add(kartSkt, 1, 0);

            pnl.Controls.Add(tblAlt);
            pnl.Controls.Add(tblKpi);
            pnl.Controls.Add(kartHero);
            _sayfalar["GenelBakis"] = pnl;
        }

        private static KartPanel KpiKartiOlustur(string baslik, string altMetin, out Label lblDeger, Color degerRengi)
        {
            var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(16, 12, 16, 12) };
            var lblBas = new Label { Text = baslik, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = RenkGriYazi, Location = new Point(16, 12), AutoSize = true };
            lblDeger = new Label { Text = "0", Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = degerRengi, Location = new Point(16, 36), AutoSize = true };
            var lblAlt = new Label { Text = altMetin, Font = new Font("Segoe UI", 8.5F), ForeColor = RenkGriYazi, Location = new Point(16, 72), AutoSize = true };
            kart.Controls.AddRange(new Control[] { lblBas, lblDeger, lblAlt });
            return kart;
        }

        private void GenelBakisVerileriniYenile()
        {
            _lblKpiTarifHakki.Text = AktifOturum.PremiumMu
                ? "∞ Sınırsız"
                : $"{AktifOturum.KalanTarifHakki}/{(AktifOturum.StandartUyeMi ? AktifOturum.StandartGunlukTarifLimiti : AktifOturum.MisafirGunlukTarifLimiti)}";
            _lblKpiKilerSayisi.Text = _kisiselKiler.Count.ToString();

            var sktYaklasanlar = _kisiselKiler
                .Where(k => k.SonKullanmaTarihi.HasValue && (k.SonKullanmaTarihi.Value.Date - DateTime.Today).Days <= 5)
                .ToList();
            _lblKpiSktUyari.Text = sktYaklasanlar.Count.ToString();

            var tarifler = _analizManager.KayitliTarifleriGetir();
            _lblKpiReceteSayisi.Text = tarifler.Count.ToString();

            _flwSktOzet.Controls.Clear();
            if (sktYaklasanlar.Count == 0)
            {
                _flwSktOzet.Controls.Add(new Label { Text = "✓ Yaklaşan son kullanma tarihli ürün bulunmuyor.", AutoSize = true, ForeColor = RenkYesil, Padding = new Padding(0, 8, 0, 0) });
            }
            else
            {
                foreach (var u in sktYaklasanlar)
                {
                    int gun = (u.SonKullanmaTarihi!.Value.Date - DateTime.Today).Days;
                    var satir = new Label
                    {
                        Text = $"• {u.UrunAdi} ({u.Miktar:N0} {u.Birim}) — {(gun < 0 ? "Süresi dolmuş!" : $"Son {gun} gün")}",
                        AutoSize = true,
                        Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                        ForeColor = gun <= 1 ? Color.FromArgb(185, 28, 28) : Color.FromArgb(180, 83, 9),
                        Padding = new Padding(0, 6, 0, 6)
                    };
                    _flwSktOzet.Controls.Add(satir);
                }
            }

            _flwSonTarifler.Controls.Clear();
            foreach (var t in tarifler.Take(6))
            {
                var miniKart = new KartPanel { Size = new Size(210, 92), Margin = new Padding(0, 0, 10, 10), Padding = new Padding(12), BackColor = Color.FromArgb(249, 250, 251) };
                miniKart.Controls.Add(new Label { Text = t.Ad, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = RenkKoyuYazi, Location = new Point(10, 10), Size = new Size(190, 42) });
                miniKart.Controls.Add(new Label { Text = $"⏱ {t.HazirlanmaSuresiDk} dk  •  🍽 {t.PorsiyonSayisi} porsiyon", Font = new Font("Segoe UI", 8.5F), ForeColor = RenkGriYazi, Location = new Point(10, 60), AutoSize = true });
                _flwSonTarifler.Controls.Add(miniKart);
            }
        }

        // --- SAYFA 2: VERİTABANI MALZEME KATALOĞU & KİŞİSEL KİLERİM (YAN YANA) ---
        private void SayfaKatalogVeKilerOlustur()
        {
            var pnl = new Panel { BackColor = RenkArkaPlan };
            var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));

            // SOL KART: VERİTABANI MALZEME & BAHARAT KATALOĞU
            var kartKatalog = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(18) };
            var lblKatBaslik = new Label { Text = "📦 Veritabanı Malzeme & Baharat Kataloğu", Font = new Font("Segoe UI", 11.5F, FontStyle.Bold), ForeColor = RenkKoyuYazi, Dock = DockStyle.Top, Height = 28 };

            _txtKatalogAra = new TextBox
            {
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 10F),
                PlaceholderText = "🔍 Malzeme veya baharat ara..."
            };
            _txtKatalogAra.TextChanged += (s, e) => KatalogListesiniYenile();

            var flwReyonlar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(0, 6, 0, 4) };
            string[] reyonlar = { "Tümü", "Et", "Sebze", "Deniz Ürünleri", "Baharatlar & Çeşniler", "Tatlı & Pastacılık" };
            foreach (var r in reyonlar)
            {
                var btnR = YeniYuvarlakButon(r, Color.FromArgb(243, 244, 246), RenkKoyuYazi, 0, 28);
                btnR.AutoSize = true;
                btnR.Click += (s, e) => { _seciliReyon = r; KatalogListesiniYenile(); };
                flwReyonlar.Controls.Add(btnR);
            }

            _flwKatalogListe = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };

            var btnYeniVeritabaniUrun = YeniYuvarlakButon("+ Veritabanına Yeni Ürün / Baharat Ekle", RenkKoyuYazi, Color.White, 280, 38);
            btnYeniVeritabaniUrun.Dock = DockStyle.Bottom;
            btnYeniVeritabaniUrun.Click += BtnYeniVeritabaniUrun_Click;

            kartKatalog.Controls.AddRange(new Control[] { _flwKatalogListe, btnYeniVeritabaniUrun, flwReyonlar, _txtKatalogAra, lblKatBaslik });

            // SAĞ KART: KİŞİSEL KİLERİM (KULLANICIYA ÖZEL STOK)
            var kartKiler = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(10, 0, 0, 0), Padding = new Padding(18) };
            var pnlKilerUst = new Panel { Dock = DockStyle.Top, Width = 560, Height = 42 };
            var lblKilerBaslik = new Label
            {
                Text = $"🧊 Kişisel Kilerim ({AktifOturum.GosterimAdi})",
                Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
                ForeColor = RenkKoyuYazi,
                Location = new Point(0, 6),
                AutoSize = true
            };
            var btnKilerEkle = YeniYuvarlakButon("+ Kilerime Ürün Ekle", RenkYesil, Color.White, 175, 34);
            btnKilerEkle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnKilerEkle.Location = new Point(pnlKilerUst.Width - 180, 2);
            btnKilerEkle.Click += BtnKilerimeYeniUrunModal_Click;
            pnlKilerUst.Controls.AddRange(new Control[] { lblKilerBaslik, btnKilerEkle });

            _dgvKisiselKiler = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                Font = new Font("Segoe UI", 9.5F)
            };

            var pnlKilerAksiyon = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(0, 6, 0, 0) };
            var btnMiktarGuncelle = YeniYuvarlakButon("✏️ Miktar / SKT Güncelle", Color.FromArgb(243, 244, 246), RenkKoyuYazi, 185, 34);
            btnMiktarGuncelle.Click += BtnKilerMiktarGuncelle_Click;

            var btnKilerdenSil = YeniYuvarlakButon("🗑️ Seçili Ürünü Sil", Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28), 165, 34);
            btnKilerdenSil.Click += BtnKilerdenSil_Click;

            pnlKilerAksiyon.Controls.AddRange(new Control[] { btnMiktarGuncelle, btnKilerdenSil });

            _lblKilerSktBanner = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Color.FromArgb(254, 243, 199),
                ForeColor = Color.FromArgb(146, 64, 14),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0),
                Text = "Son kullanma tarihi yaklaşan ürünler burada vurgulanır."
            };

            kartKiler.Controls.AddRange(new Control[] { _dgvKisiselKiler, pnlKilerAksiyon, _lblKilerSktBanner, pnlKilerUst });

            tbl.Controls.Add(kartKatalog, 0, 0);
            tbl.Controls.Add(kartKiler, 1, 0);
            pnl.Controls.Add(tbl);
            _sayfalar["KatalogVeKiler"] = pnl;
        }

        private void KatalogListesiniYenile()
        {
            _flwKatalogListe.Controls.Clear();
            string arama = _txtKatalogAra.Text.Trim();

            var filtreli = _tumKatalog.Where(m =>
                (_seciliReyon == "Tümü" || (m.Kategori != null && m.Kategori.Contains(_seciliReyon, StringComparison.OrdinalIgnoreCase))) &&
                (string.IsNullOrEmpty(arama) || m.Ad.Contains(arama, StringComparison.OrdinalIgnoreCase)))
                .Take(80)
                .ToList();

            foreach (var m in filtreli)
            {
                var satir = new Panel { Size = new Size(460, 44), Margin = new Padding(0, 2, 0, 2), BackColor = Color.FromArgb(249, 250, 251) };
                var lblAd = new Label { Text = $"{m.Ad}  ({m.Kategori})", Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = RenkKoyuYazi, Location = new Point(10, 12), Size = new Size(310, 22) };
                var btnEkle = YeniYuvarlakButon("+ Kilerime Ekle", Color.FromArgb(209, 250, 229), Color.FromArgb(6, 95, 70), 125, 30);
                btnEkle.Location = new Point(326, 7);
                btnEkle.Click += (s, e) =>
                {
                    KilereUrunEkle(m.Ad, m.Kategori ?? "Genel", 250, "Gram", m.SonKullanmaTarihi ?? DateTime.Today.AddDays(7), m.Id);
                    MessageBox.Show($"'{m.Ad}' kişisel kilerinize eklendi.", "Kiler Güncellendi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };
                satir.Controls.AddRange(new Control[] { lblAd, btnEkle });
                _flwKatalogListe.Controls.Add(satir);
            }
        }

        private void KilerTablosunuYenile()
        {
            _dgvKisiselKiler.DataSource = null;
            _dgvKisiselKiler.DataSource = _kisiselKiler.Select(k =>
            {
                string durum = "Normal";
                if (k.SonKullanmaTarihi.HasValue)
                {
                    int gun = (k.SonKullanmaTarihi.Value.Date - DateTime.Today).Days;
                    if (gun <= 1) durum = "🔴 Kritik";
                    else if (gun <= 5) durum = "🟡 Yaklaşıyor";
                    else durum = "🟢 Normal";
                }
                return new
                {
                    k.Id,
                    Malzeme = k.UrunAdi,
                    Reyon = k.Kategori,
                    Miktar = $"{k.Miktar:N0} {k.Birim}",
                    SonKullanma = k.SonKullanmaTarihi?.ToString("dd.MM.yyyy") ?? "-",
                    Durum = durum
                };
            }).ToList();

            if (_dgvKisiselKiler.Columns["Id"] != null)
                _dgvKisiselKiler.Columns["Id"]!.Visible = false;

            int yaklasan = _kisiselKiler.Count(k => k.SonKullanmaTarihi.HasValue && (k.SonKullanmaTarihi.Value.Date - DateTime.Today).Days <= 5);
            _lblKilerSktBanner.Text = yaklasan > 0
                ? $"⚠ {yaklasan} ürünün son kullanma tarihi yaklaşıyor. İsrafı önlemek için AI Tarif Üret sekmesini kullanabilirsiniz."
                : "✓ Kilerinizdeki tüm ürünlerin son kullanma tarihleri uygun durumda.";
        }

        private void BtnKilerimeYeniUrunModal_Click(object? sender, EventArgs e)
        {
            using var dlg = new Form { Text = "Kişisel Kilerime Ürün Ekle", Size = new Size(380, 310), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false };
            var txtAd = new TextBox { Location = new Point(24, 38), Width = 315, PlaceholderText = "Ürün adı (Örn: Dana Kıyma, Vanilya)" };
            var cmbKat = new ComboBox { Location = new Point(24, 92), Width = 315, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbKat.Items.AddRange(new object[] { "Et", "Sebze", "Deniz Ürünleri", "Baharatlar & Çeşniler", "Tatlı & Pastacılık", "Süt Ürünleri" });
            cmbKat.SelectedIndex = 0;
            var nudMiktar = new NumericUpDown { Location = new Point(24, 146), Width = 150, Minimum = 1, Maximum = 50000, Value = 500 };
            var cmbBirim = new ComboBox { Location = new Point(188, 146), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbBirim.Items.AddRange(new object[] { "Gram", "Adet", "Litre", "Paket" });
            cmbBirim.SelectedIndex = 0;
            var dtpSkt = new DateTimePicker { Location = new Point(24, 200), Width = 315, Value = DateTime.Today.AddDays(7) };
            var btnKaydet = YeniYuvarlakButon("Kilerime Kaydet", RenkYesil, Color.White, 315, 38);
            btnKaydet.Location = new Point(24, 235);
            btnKaydet.Click += (s, ev) =>
            {
                KilereUrunEkle(txtAd.Text, cmbKat.Text, nudMiktar.Value, cmbBirim.Text, dtpSkt.Value.Date);
                dlg.Close();
            };
            dlg.Controls.AddRange(new Control[]
            {
                new Label { Text = "Ürün Adı:", Location = new Point(24, 18), AutoSize = true }, txtAd,
                new Label { Text = "Kategori / Reyon:", Location = new Point(24, 72), AutoSize = true }, cmbKat,
                new Label { Text = "Miktar ve Birim:", Location = new Point(24, 126), AutoSize = true }, nudMiktar, cmbBirim,
                new Label { Text = "Son Kullanma Tarihi:", Location = new Point(24, 180), AutoSize = true }, dtpSkt,
                btnKaydet
            });
            dlg.ShowDialog(this);
        }

        private void BtnKilerMiktarGuncelle_Click(object? sender, EventArgs e)
        {
            if (_dgvKisiselKiler.CurrentRow == null) return;
            int id = Convert.ToInt32(_dgvKisiselKiler.CurrentRow.Cells["Id"].Value);
            var urun = _kisiselKiler.FirstOrDefault(x => x.Id == id);
            if (urun == null) return;

            using var dlg = new Form { Text = $"Güncelle: {urun.UrunAdi}", Size = new Size(340, 210), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog };
            var nud = new NumericUpDown { Location = new Point(24, 40), Width = 275, Minimum = 1, Maximum = 50000, Value = Math.Max(1, urun.Miktar) };
            var dtp = new DateTimePicker { Location = new Point(24, 92), Width = 275, Value = urun.SonKullanmaTarihi ?? DateTime.Today.AddDays(5) };
            var btnOk = YeniYuvarlakButon("Değişiklikleri Kaydet", RenkYesil, Color.White, 275, 36);
            btnOk.Location = new Point(24, 128);
            btnOk.Click += (s, ev) =>
            {
                urun.Miktar = nud.Value;
                urun.SonKullanmaTarihi = dtp.Value.Date;
                if (urun.KullaniciId > 0)
                {
                    using var ctx = new GastronomicDbContext();
                    var dbUrun = ctx.Set<KullaniciKilerUrunu>().Find(urun.Id);
                    if (dbUrun != null) { dbUrun.Miktar = nud.Value; dbUrun.SonKullanmaTarihi = dtp.Value.Date; ctx.SaveChanges(); }
                }
                KilerTablosunuYenile();
                GenelBakisVerileriniYenile();
                dlg.Close();
            };
            dlg.Controls.AddRange(new Control[] { new Label { Text = "Yeni Miktar:", Location = new Point(24, 18), AutoSize = true }, nud, new Label { Text = "Yeni SKT:", Location = new Point(24, 72), AutoSize = true }, dtp, btnOk });
            dlg.ShowDialog(this);
        }

        private void BtnKilerdenSil_Click(object? sender, EventArgs e)
        {
            if (_dgvKisiselKiler.CurrentRow == null) return;
            int id = Convert.ToInt32(_dgvKisiselKiler.CurrentRow.Cells["Id"].Value);
            var urun = _kisiselKiler.FirstOrDefault(x => x.Id == id);
            if (urun == null) return;

            if (urun.KullaniciId > 0)
            {
                using var ctx = new GastronomicDbContext();
                var dbUrun = ctx.Set<KullaniciKilerUrunu>().Find(id);
                if (dbUrun != null) { ctx.Set<KullaniciKilerUrunu>().Remove(dbUrun); ctx.SaveChanges(); }
            }
            _kisiselKiler.Remove(urun);
            KilerTablosunuYenile();
            GenelBakisVerileriniYenile();
        }

        private void BtnYeniVeritabaniUrun_Click(object? sender, EventArgs e)
        {
            using var dlg = new Form
            {
                Text = "Veritabanına Yeni Malzeme / Baharat Ekle",
                Size = new Size(380, 290),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog
            };

            var txtAd = new TextBox { Location = new Point(24, 38), Width = 315, PlaceholderText = "Örn: Sumak, Badem Unu, Somon" };
            var cmbSinif = new ComboBox { Location = new Point(24, 92), Width = 315, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbSinif.Items.AddRange(new object[]
            {
                "TazeGida (Et / Sebze / Deniz Ürünü)",
                "PaketliGida (Tatlı / Pastacılık / Bakliyat)",
                "Baharat (Baharatlar & Çeşniler)"
            });
            cmbSinif.SelectedIndex = 0;

            var nudKalori = new NumericUpDown { Location = new Point(24, 146), Width = 150, Minimum = 0, Maximum = 900, Value = 120 };
            var nudFiyat = new NumericUpDown { Location = new Point(188, 146), Width = 150, Minimum = 1, Maximum = 5000, Value = 150 };

            var btnKaydet = YeniYuvarlakButon("MySQL Kataloğuna Kaydet", RenkTuruncu, Color.White, 315, 38);
            btnKaydet.Location = new Point(24, 195);
            btnKaydet.Click += (s, ev) =>
            {
                if (string.IsNullOrWhiteSpace(txtAd.Text)) return;

                decimal gramKalori = nudKalori.Value / 100m;
                decimal gramFiyat = nudFiyat.Value / 1000m;

                using var ctx = new GastronomicDbContext();
                Malzeme yeni = cmbSinif.SelectedIndex switch
                {
                    1 => new PaketliGida
                    {
                        Ad = txtAd.Text.Trim(),
                        Kategori = "Tatlı & Pastacılık",
                        BirimTipi = BirimTipi.Gram,
                        MalzemeTipi = MalzemeTipi.PaketliGida,
                        BirimFiyat = gramFiyat,
                        KaloriPerGram = gramKalori,
                        StokMiktari = 1000,
                        AlerjenBilgisi = "Yok",
                        SonKullanmaTarihi = DateTime.Today.AddMonths(6)
                    },
                    2 => new Baharat
                    {
                        Ad = txtAd.Text.Trim(),
                        Kategori = "Baharatlar & Çeşniler",
                        BirimTipi = BirimTipi.Gram,
                        MalzemeTipi = MalzemeTipi.Baharat,
                        BirimFiyat = gramFiyat,
                        KaloriPerGram = gramKalori,
                        StokMiktari = 500,
                        AlerjenBilgisi = "Yok",
                        SonKullanmaTarihi = DateTime.Today.AddYears(1)
                    },
                    _ => new TazeGida
                    {
                        Ad = txtAd.Text.Trim(),
                        Kategori = "Sebze",
                        BirimTipi = BirimTipi.Gram,
                        MalzemeTipi = MalzemeTipi.TazeGida,
                        FireOrani = 10m,
                        BirimFiyat = gramFiyat,
                        KaloriPerGram = gramKalori,
                        StokMiktari = 1000,
                        AlerjenBilgisi = "Yok",
                        SonKullanmaTarihi = DateTime.Today.AddDays(5)
                    }
                };

                ctx.Malzemeler.Add(yeni);
                ctx.SaveChanges();
                _tumKatalog = ctx.Malzemeler.OrderBy(m => m.Kategori).ThenBy(m => m.Ad).ToList();
                KatalogListesiniYenile();
                dlg.Close();
            };

            dlg.Controls.AddRange(new Control[]
            {
                new Label { Text = "Ürün Adı:", Location = new Point(24, 18), AutoSize = true }, txtAd,
                new Label { Text = "OOP Malzeme Sınıfı & Reyon:", Location = new Point(24, 72), AutoSize = true }, cmbSinif,
                new Label { Text = "100g Kalori (kcal) / Kg Fiyat (₺):", Location = new Point(24, 126), AutoSize = true }, nudKalori, nudFiyat,
                btnKaydet
            });
            dlg.ShowDialog(this);
        }

        // --- SAYFA 3: AI TARİF ÜRET & ŞEFE SORU SOR ---
        private void SayfaAiTarifOlustur()
        {
            var pnl = new Panel { BackColor = RenkArkaPlan };
            var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));

            // SOL KART: TARİF AYARLARI
            var kartAyar = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(18) };
            var lblAyarBaslik = new Label { Text = "Tarif Ayarları", Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = RenkKoyuYazi, Dock = DockStyle.Top, Height = 30 };

            // 1. Tarif Türü (Tuzlu / Tatlı Ayrımı)
            var pnlTur = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42 };
            _btnTurTuzlu = YeniYuvarlakButon("🍲 Tuzlu Yemek", RenkYesil, Color.White, 175, 34);
            _btnTurTatli = YeniYuvarlakButon("🍰 Tatlı & Pastacılık", Color.FromArgb(243, 244, 246), RenkKoyuYazi, 185, 34);
            _btnTurTuzlu.Click += (s, e) => { _tatliModu = false; TarifModButonlariniGuncelle(); TarifMalzemeSecicisiniYenile(); };
            _btnTurTatli.Click += (s, e) => { _tatliModu = true; TarifModButonlariniGuncelle(); TarifMalzemeSecicisiniYenile(); };
            pnlTur.Controls.AddRange(new Control[] { _btnTurTuzlu, _btnTurTatli });

            // 2. Malzeme Kaynağı (Kişisel Kilerim vs Katalog)
            var pnlKaynak = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40 };
            _btnKaynakKiler = YeniYuvarlakButon("🧊 Kişisel Kilerimden Seç", Color.FromArgb(209, 250, 229), Color.FromArgb(6, 95, 70), 185, 32);
            _btnKaynakKatalog = YeniYuvarlakButon("📦 Katalogdan Seç", Color.FromArgb(243, 244, 246), RenkKoyuYazi, 175, 32);
            _btnKaynakKiler.Click += (s, e) => { _kilerKaynagiSecili = true; TarifModButonlariniGuncelle(); TarifMalzemeSecicisiniYenile(); };
            _btnKaynakKatalog.Click += (s, e) => { _kilerKaynagiSecili = false; TarifModButonlariniGuncelle(); TarifMalzemeSecicisiniYenile(); };
            pnlKaynak.Controls.AddRange(new Control[] { _btnKaynakKiler, _btnKaynakKatalog });

            // Seçilebilir Malzemeler Listesi
            _flwTarifSecilebilirMalzemeler = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };

            // Seçilen Malzeme Rozetleri + Elle Ekstra Malzeme
            var pnlAltAyar = new Panel { Dock = DockStyle.Bottom, Height = 210 };
            _flwSeciliChipAlani = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, AutoScroll = true, BackColor = Color.FromArgb(249, 250, 251) };

            _txtEkstraMalzeme = new TextBox { Location = new Point(0, 66), Width = 380, PlaceholderText = "Elle ekstra malzeme yaz (virgülle ayır)..." };

            var lblPors = new Label { Text = "Porsiyon:", Location = new Point(0, 104), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            _nudPorsiyon = new NumericUpDown { Location = new Point(75, 101), Width = 65, Minimum = 1, Maximum = 50, Value = 4 };

            var lblDiyet = new Label { Text = "👑 Diyet:", Location = new Point(155, 104), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = RenkTuruncu };
            _cmbDiyetFiltre = new ComboBox { Location = new Point(225, 101), Width = 155, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbDiyetFiltre.Items.AddRange(new object[] { "Standart", "Yüksek Protein", "Ketojenik", "Glutensiz", "Vegan", "Düşük Kalorili" });
            _cmbDiyetFiltre.SelectedIndex = 0;

            var btnUret = YeniYuvarlakButon("✨ Yapay Zeka ile Tarif Üret", RenkYesil, Color.White, 380, 44);
            btnUret.Location = new Point(0, 148);
            btnUret.Click += BtnAiTarifUret_Click;

            pnlAltAyar.Controls.AddRange(new Control[] { _flwSeciliChipAlani, _txtEkstraMalzeme, lblPors, _nudPorsiyon, lblDiyet, _cmbDiyetFiltre, btnUret });
            kartAyar.Controls.AddRange(new Control[] { _flwTarifSecilebilirMalzemeler, pnlAltAyar, pnlKaynak, pnlTur, lblAyarBaslik });

            // SAĞ KART: TARİF SONUCU + KALORİ + ŞEFE SORU SOR
            var kartSonuc = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(10, 0, 0, 0), Padding = new Padding(18) };
            _lblTarifBaslik = new Label { Text = "Şefin Reçete Kartı", Font = new Font("Segoe UI", 13F, FontStyle.Bold), ForeColor = RenkKoyuYazi, Dock = DockStyle.Top, Height = 30 };
            _lblTarifMeta = new Label { Text = "Malzemelerinizi seçip 'Tarif Üret' butonuna basın.", Font = new Font("Segoe UI", 9F), ForeColor = RenkGriYazi, Dock = DockStyle.Top, Height = 24 };

            _lblPremiumKaloriAlerjen = new Label
            {
                Dock = DockStyle.Top,
                Height = 32,
                BackColor = Color.FromArgb(243, 244, 246),
                ForeColor = RenkKoyuYazi,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0),
                Text = "🔒 Kalori, Makro Besin & Alerjen Raporu (Premium Üye Özelliği)"
            };

            _rtbTarifIcerik = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ReadOnly = true,
                Font = new Font("Segoe UI", 10F)
            };

            // Aksiyon Çubuğu + Şefe Soru Sor Paneli
            var pnlAltSonuc = new Panel { Dock = DockStyle.Bottom, Height = 215 };
            var flwTarifAksiyon = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40 };
            var btnKaydet = YeniYuvarlakButon("💾 Reçete Defterine Kaydet", RenkYesil, Color.White, 195, 34);
            btnKaydet.Click += BtnTarifiDeftereKaydet_Click;

            var btnPdf = YeniYuvarlakButon("📄 PDF Reçete Kartı", Color.FromArgb(243, 244, 246), RenkKoyuYazi, 165, 34);
            btnPdf.Click += (s, e) => SayfaAc("PdfRecete");

            flwTarifAksiyon.Controls.AddRange(new Control[] { btnKaydet, btnPdf });

            _lblSoruHakkiBilgi = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = RenkTuruncu,
                Text = "👨‍🍳 Şefe Soru Sor (Canlı Sohbet)"
            };

            _rtbSefSohbet = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(249, 250, 251),
                ReadOnly = true,
                Font = new Font("Segoe UI", 9F)
            };

            var pnlSoruGiris = new Panel { Dock = DockStyle.Bottom, Height = 36 };
            _txtSefSoru = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5F), PlaceholderText = "Tarifle ilgili şefe soru sorun (Örn: Krema yerine ne kullanabilirim?)..." };
            var btnSoruGonder = YeniYuvarlakButon("Gönder", RenkKoyuYazi, Color.White, 90, 32);
            btnSoruGonder.Dock = DockStyle.Right;
            btnSoruGonder.Click += BtnSefeSoruGonder_Click;
            pnlSoruGiris.Controls.AddRange(new Control[] { _txtSefSoru, btnSoruGonder });

            pnlAltSonuc.Controls.AddRange(new Control[] { _rtbSefSohbet, pnlSoruGiris, _lblSoruHakkiBilgi, flwTarifAksiyon });
            kartSonuc.Controls.AddRange(new Control[] { _rtbTarifIcerik, pnlAltSonuc, _lblPremiumKaloriAlerjen, _lblTarifMeta, _lblTarifBaslik });

            tbl.Controls.Add(kartAyar, 0, 0);
            tbl.Controls.Add(kartSonuc, 1, 0);
            pnl.Controls.Add(tbl);
            _sayfalar["AiTarif"] = pnl;
        }

        private void TarifModButonlariniGuncelle()
        {
            _btnTurTuzlu.BackColor = !_tatliModu ? RenkYesil : Color.FromArgb(243, 244, 246);
            _btnTurTuzlu.ForeColor = !_tatliModu ? Color.White : RenkKoyuYazi;
            _btnTurTatli.BackColor = _tatliModu ? RenkTuruncu : Color.FromArgb(243, 244, 246);
            _btnTurTatli.ForeColor = _tatliModu ? Color.White : RenkKoyuYazi;

            _btnKaynakKiler.BackColor = _kilerKaynagiSecili ? Color.FromArgb(209, 250, 229) : Color.FromArgb(243, 244, 246);
            _btnKaynakKatalog.BackColor = !_kilerKaynagiSecili ? Color.FromArgb(209, 250, 229) : Color.FromArgb(243, 244, 246);
        }

        private void TarifMalzemeSecicisiniYenile()
        {
            _flwTarifSecilebilirMalzemeler.Controls.Clear();

            IEnumerable<string> adaylar = _kilerKaynagiSecili
                ? _kisiselKiler.Select(k => k.UrunAdi)
                : _tumKatalog
                    .Where(m => _tatliModu
                        ? (m.Kategori != null && m.Kategori.Contains("Tatlı", StringComparison.OrdinalIgnoreCase))
                        : (m.Kategori == null || !m.Kategori.Contains("Tatlı", StringComparison.OrdinalIgnoreCase)))
                    .Select(m => m.Ad)
                    .Take(45);

            foreach (var ad in adaylar.Distinct())
            {
                bool secili = _seciliTarifMalzemeleri.Contains(ad, StringComparer.OrdinalIgnoreCase);
                var btn = YeniYuvarlakButon(secili ? $"✓ {ad}" : $"+ {ad}",
                    secili ? Color.FromArgb(209, 250, 229) : Color.FromArgb(243, 244, 246),
                    secili ? Color.FromArgb(6, 95, 70) : RenkKoyuYazi, 0, 30);
                btn.AutoSize = true;
                btn.Click += (s, e) =>
                {
                    if (_seciliTarifMalzemeleri.Contains(ad, StringComparer.OrdinalIgnoreCase))
                        _seciliTarifMalzemeleri.RemoveAll(x => x.Equals(ad, StringComparison.OrdinalIgnoreCase));
                    else
                        _seciliTarifMalzemeleri.Add(ad);
                    TarifMalzemeSecicisiniYenile();
                };
                _flwTarifSecilebilirMalzemeler.Controls.Add(btn);
            }

            _flwSeciliChipAlani.Controls.Clear();
            foreach (var s in _seciliTarifMalzemeleri)
            {
                var chip = new Label
                {
                    Text = $"{s} ✕",
                    AutoSize = true,
                    BackColor = Color.FromArgb(254, 243, 199),
                    ForeColor = Color.FromArgb(146, 64, 14),
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    Padding = new Padding(8, 4, 8, 4),
                    Margin = new Padding(3),
                    Cursor = Cursors.Hand
                };
                chip.Click += (sender, args) =>
                {
                    _seciliTarifMalzemeleri.Remove(s);
                    TarifMalzemeSecicisiniYenile();
                };
                _flwSeciliChipAlani.Controls.Add(chip);
            }
        }

        private async void BtnAiTarifUret_Click(object? sender, EventArgs e)
        {
            if (!AktifOturum.TarifUretmeHakkiVarMi)
            {
                PremiumUyariGoster("Günlük ücretsiz AI tarif üretme limitinize ulaştınız.");
                return;
            }

            if (_cmbDiyetFiltre.SelectedIndex > 0 && !AktifOturum.PremiumMu)
            {
                _cmbDiyetFiltre.SelectedIndex = 0;
                PremiumUyariGoster("Ketojenik, Yüksek Protein, Glutensiz ve Vegan diyet filtreleri Premium Üyelere özeldir.");
                return;
            }

            var tumSecimler = new List<string>(_seciliTarifMalzemeleri);
            if (!string.IsNullOrWhiteSpace(_txtEkstraMalzeme.Text))
            {
                tumSecimler.AddRange(_txtEkstraMalzeme.Text.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()));
            }

            if (tumSecimler.Count == 0)
            {
                MessageBox.Show("Lütfen en az bir malzeme seçin veya yazın.", "Malzeme Eksik", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _aktifTarifPorsiyon = Convert.ToInt32(_nudPorsiyon.Value);
            string modNotu = _tatliModu ? "[TATLI & PASTACILIK REÇETESİ]" : "[TUZLU ANA YEMEK REÇETESİ]";
            if (AktifOturum.PremiumMu && _cmbDiyetFiltre.SelectedIndex > 0)
                modNotu += $" [DİYET MODU: {_cmbDiyetFiltre.Text}]";

            var baharatlar = tumSecimler.Where(x => _tumKatalog.Any(k => k.Ad.Equals(x, StringComparison.OrdinalIgnoreCase) && k is Baharat)).ToList();
            var anaMalzemeler = tumSecimler.Except(baharatlar).ToList();
            if (anaMalzemeler.Count == 0) anaMalzemeler = new List<string>(tumSecimler);
            anaMalzemeler.Add(modNotu);

            _lblTarifBaslik.Text = "⏳ Şef reçetenizi hazırlıyor...";
            _rtbTarifIcerik.Text = "Seçtiğiniz malzemeler analiz ediliyor, gramajlar ve pişirme adımları oluşturuluyor...";

            try
            {
                var sonuc = await _aiService.EldekiMalzemelerdenTarifUretAsync(anaMalzemeler, baharatlar, _aktifTarifPorsiyon);
                if (sonuc == null) return;

                AktifOturum.TarifHakkiKullan();
                YetkileriVeRozetleriGuncelle();

                _aktifTarifAdi = sonuc.TarifAdi;
                _aktifTarifSureDk = sonuc.HazirlanmaSuresiDk;
                _aktifTarifAdimlari = sonuc.HazirlanisAdimlari ?? new List<string>();
                _sohbetGecmisi.Clear();
                _rtbSefSohbet.Clear();

                _lblTarifBaslik.Text = _aktifTarifAdi;
                _lblTarifMeta.Text = $"⏱ {_aktifTarifSureDk} dk hazırlık  •  🍽 {_aktifTarifPorsiyon} porsiyon  •  {(_tatliModu ? "Tatlı & Pastacılık" : "Tuzlu Yemek")}";

                // Premium Kalori & Alerjen Hesabı (IKaloriHesaplanabilir + IAlerjenIcerir)
                if (AktifOturum.PremiumMu)
                {
                    var analiz = _analizManager.MalzemeListesiAnalizEt(tumSecimler, _aktifTarifPorsiyon);
                    decimal toplamKalori = analiz.Sum(x => x.ToplamKalori);
                    decimal porsiyonKalori = Math.Round(toplamKalori / _aktifTarifPorsiyon, 0);
                    var alerjenler = analiz.Where(x => x.Alerjenler != "Alerjen Yok").Select(x => x.Alerjenler).Distinct().ToList();
                    string alerjenYazi = alerjenler.Count > 0 ? $"⚠ Alerjen: {string.Join(", ", alerjenler)}" : "✓ Majör Alerjen Yok";

                    _lblPremiumKaloriAlerjen.BackColor = Color.FromArgb(236, 253, 245);
                    _lblPremiumKaloriAlerjen.ForeColor = Color.FromArgb(6, 95, 70);
                    _lblPremiumKaloriAlerjen.Text = $"⚡ Toplam: {toplamKalori:N0} kcal  |  Porsiyon Başı: {porsiyonKalori:N0} kcal  |  {alerjenYazi}";
                }
                else
                {
                    _lblPremiumKaloriAlerjen.BackColor = Color.FromArgb(254, 243, 199);
                    _lblPremiumKaloriAlerjen.ForeColor = Color.FromArgb(146, 64, 14);
                    _lblPremiumKaloriAlerjen.Text = "🔒 Porsiyon Kalori & Alerjen Analizi için Premium Üye olun.";
                }

                string baharatStr = sonuc.OnerilenBaharatlar != null && sonuc.OnerilenBaharatlar.Count > 0
                    ? string.Join(", ", sonuc.OnerilenBaharatlar)
                    : "Damak tadına uygun baharatlar";

                _aktifTarifMetni = $"MALZEMELER ({_aktifTarifPorsiyon} Porsiyon):\n• {string.Join("\n• ", tumSecimler.Where(x => !x.StartsWith("[")))}\n\n" +
                                   $"ÖNERİLEN BAHARATLAR:\n• {baharatStr}\n\n" +
                                   $"HAZIRLANIŞ ADIMLARI:\n" +
                                   string.Join("\n\n", _aktifTarifAdimlari.Select((a, i) => $"{i + 1}. {a}"));

                _rtbTarifIcerik.Text = _aktifTarifMetni;
                SoruHakkiEtiketiniGuncelle();
            }
            catch (Exception ex)
            {
                _lblTarifBaslik.Text = "Tarif Üretilemedi";
                _rtbTarifIcerik.Text = ex.Message;
            }
        }

        private async void BtnSefeSoruGonder_Click(object? sender, EventArgs e)
        {
            string soru = _txtSefSoru.Text.Trim();
            if (string.IsNullOrEmpty(soru) || string.IsNullOrEmpty(_aktifTarifAdi)) return;

            if (!AktifOturum.SefeSoruSorabilirMi)
            {
                PremiumUyariGoster("Bu tarif için soru sorma limitinize ulaştınız. Sınırsız şef sohbeti için Premium Üye olun.");
                return;
            }

            _txtSefSoru.Clear();
            _rtbSefSohbet.AppendText($"Siz: {soru}\n");

            try
            {
                string cevap = await _aiService.TarifHakkindaSoruSorAsync(
                    _aktifTarifAdi,
                    _aktifTarifMetni,
                    _seciliTarifMalzemeleri,
                    _sohbetGecmisi,
                    soru);

                AktifOturum.SoruHakkiKullan();
                _sohbetGecmisi.Add(("Kullanıcı", soru));
                _sohbetGecmisi.Add(("Şef", cevap));

                _rtbSefSohbet.AppendText($"👨‍🍳 Şef: {cevap}\n\n");
                SoruHakkiEtiketiniGuncelle();
            }
            catch (Exception ex)
            {
                _rtbSefSohbet.AppendText($"Sistem: {ex.Message}\n");
            }
        }

        private void SoruHakkiEtiketiniGuncelle()
        {
            _lblSoruHakkiBilgi.Text = AktifOturum.PremiumMu
                ? "👨‍🍳 Şefe Soru Sor (👑 Sınırsız Erişim)"
                : $"👨‍🍳 Şefe Soru Sor (Bu tarif için kalan soru hakkınız: {AktifOturum.KalanSoruHakki})";
        }

        private void BtnTarifiDeftereKaydet_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_aktifTarifAdi)) return;

            if (AktifOturum.MisafirMi)
            {
                PremiumUyariGoster("Misafir kullanıcılar reçete defterine kalıcı kayıt yapamaz.");
                return;
            }

            var mevcutlar = _analizManager.KayitliTarifleriGetir();
            if (AktifOturum.StandartUyeMi && mevcutlar.Count >= AktifOturum.StandartMaksimumReceteKaydi)
            {
                PremiumUyariGoster($"Standart üyeler en fazla {AktifOturum.StandartMaksimumReceteKaydi} tarif kaydedebilir. Sınırsız arşiv için Premium Üye olun.");
                return;
            }

            _analizManager.AiTarifiniVeritabaninaKaydet(_aktifTarifAdi, _aktifTarifPorsiyon, _aktifTarifSureDk, _aktifTarifAdimlari);
            MessageBox.Show($"'{_aktifTarifAdi}' Reçete Defterinize kaydedildi!", "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // --- SAYFA 4: REÇETE DEFTERİM (CARDVIEW ARŞİV) ---
        private void SayfaReceteDefteriOlustur()
        {
            var pnl = new Panel { BackColor = RenkArkaPlan };
            _flwReceteKartlari = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
            pnl.Controls.Add(_flwReceteKartlari);
            _sayfalar["ReceteDefteri"] = pnl;
        }

        private void ReceteDefteriniYenile()
        {
            _flwReceteKartlari.Controls.Clear();
            var tarifler = _analizManager.KayitliTarifleriGetir();
            foreach (var t in tarifler)
            {
                var kart = new KartPanel { Size = new Size(310, 150), Margin = new Padding(0, 0, 14, 14), Padding = new Padding(16) };
                kart.Controls.Add(new Label { Text = t.Ad, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = RenkKoyuYazi, Location = new Point(14, 14), Size = new Size(280, 46) });
                kart.Controls.Add(new Label { Text = $"⏱ {t.HazirlanmaSuresiDk} Dk   •   🍽 {t.PorsiyonSayisi} Porsiyon", Font = new Font("Segoe UI", 9F), ForeColor = RenkGriYazi, Location = new Point(14, 68), AutoSize = true });
                var btnAc = YeniYuvarlakButon("Tarifi Görüntüle", Color.FromArgb(209, 250, 229), Color.FromArgb(6, 95, 70), 280, 32);
                btnAc.Location = new Point(14, 102);
                btnAc.Click += (s, e) =>
                {
                    _aktifTarifAdi = t.Ad;
                    _aktifTarifPorsiyon = t.PorsiyonSayisi;
                    _aktifTarifSureDk = t.HazirlanmaSuresiDk;
                    _lblTarifBaslik.Text = t.Ad;
                    _rtbTarifIcerik.Text = t.HazirlanisAdimlari ?? "";
                    SayfaAc("AiTarif");
                };
                kart.Controls.Add(btnAc);
                _flwReceteKartlari.Controls.Add(kart);
            }
        }

        // --- SAYFA 5: ALIŞVERİŞ LİSTESİ ---
        private void SayfaAlisverisListesiOlustur()
        {
            var pnl = new Panel { BackColor = RenkArkaPlan };
            var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(18) };
            var pnlUst = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44 };
            var txtUrun = new TextBox { Width = 240, PlaceholderText = "Alınacak malzeme..." };
            var txtMiktar = new TextBox { Width = 120, PlaceholderText = "Miktar (Örn: 1 kg)" };
            var btnEkle = YeniYuvarlakButon("+ Listeye Ekle", RenkYesil, Color.White, 140, 32);
            btnEkle.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtUrun.Text)) return;
                _alisverisListesi.Add((txtUrun.Text.Trim(), string.IsNullOrWhiteSpace(txtMiktar.Text) ? "1 Adet" : txtMiktar.Text.Trim(), false));
                txtUrun.Clear();
                txtMiktar.Clear();
                _dgvAlisveris.DataSource = _alisverisListesi.Select(x => new { Malzeme = x.UrunAdi, x.Miktar, Durum = x.Alindi ? "Alındı" : "Bekliyor" }).ToList();
            };
            pnlUst.Controls.AddRange(new Control[] { txtUrun, txtMiktar, btnEkle });

            _dgvAlisveris = new DataGridView { Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            kart.Controls.AddRange(new Control[] { _dgvAlisveris, pnlUst });
            pnl.Controls.Add(kart);
            _sayfalar["AlisverisListesi"] = pnl;
        }

        #endregion

        #region 4. Modern Yuvarlatılmış Kart ve Buton Yardımcıları

        private static Button YeniYuvarlakButon(string metin, Color arkaPlan, Color yaziRengi, int genislik, int yukseklik)
        {
            var btn = new Button
            {
                Text = metin,
                BackColor = arkaPlan,
                ForeColor = yaziRengi,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Height = yukseklik
            };
            if (genislik > 0) btn.Width = genislik;
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private class KartPanel : Panel
        {
            public KartPanel()
            {
                BackColor = Color.White;
                DoubleBuffered = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new Rectangle(0, 0, Width - 1, Height - 1);
                using var path = YuvarlakDikdortgen(rect, 14);
                using var pen = new Pen(Color.FromArgb(229, 231, 235), 1);
                e.Graphics.DrawPath(pen, path);
            }

            private static GraphicsPath YuvarlakDikdortgen(Rectangle r, int radius)
            {
                var path = new GraphicsPath();
                int d = radius * 2;
                path.AddArc(r.X, r.Y, d, d, 180, 90);
                path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                return path;
            }
        }

        #endregion
    }
}