using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Gastronomic.Business.Concrete;
using Gastronomic.Entities.Concrete;
using Gastronomic.Entities.Enums;
using Gastronomic.UI.Raporlar;
using Gastronomic.Entities.Dtos;

namespace Gastronomic.UI
{
    public partial class FrmAiMutfakAsistani : XtraForm
    {
        private readonly GeminiManager _aiService = new GeminiManager();
        private readonly PremiumAnalizManager _analizManager = new PremiumAnalizManager();
        private readonly KilerManager _kilerManager = new KilerManager();

        private List<KullaniciKilerUrunu> _kilerListesi = new();
        private List<string> _katalogKategorileri = new();
        private List<KatalogOgeDto> _kilerKatalogUrunleri = new();
        private List<Tarif> _kayitliTarifler = new();
        private readonly List<string> _seciliMalzemeler = new();
        private readonly List<(string Rol, string Mesaj)> _sefSohbetGecmisi = new();

        private bool _tatliModu;
        private bool _katalogKaynakModu;
        private string _aktifSayfa = "tarif";

        private string _sonTarifAdi = string.Empty;
        private string _sonTarifIcerigi = string.Empty;
        private int _sonTarifSureDk = 30;
        private List<string> _sonTarifAdimlari = new();
        private TarifMaliyetKaloriDto? _sonTarifAnalizi;

        // Sol Menü Butonları
        private readonly Dictionary<string, SimpleButton> _menuButonlari = new();
        private LabelControl lblSolKullaniciAdi = null!;
        private LabelControl lblSolUyelikDurumu = null!;

        // Üst Header Bileşenleri
        private LabelControl lblSayfaBaslik = null!;
        private LabelControl lblSayfaAltBaslik = null!;
        private SimpleButton btnUyelikRozet = null!;
        private SimpleButton btnPremiumDurum = null!;

        // Ana İçerik Alanı ve Sayfa Panelleri
        private Panel pnlIcerikKapsayici = null!;
        private Panel pnlSayfaGenelBakis = null!;
        private Panel pnlSayfaTarif = null!;
        private Panel pnlSayfaDefter = null!;
        private Panel pnlSayfaKiler = null!;
        private Panel pnlSayfaAlisveris = null!;

        // Genel Bakış (Ana Sayfa) İstatistik Etiketleri
        private LabelControl lblOzetKilerSayi = null!;
        private LabelControl lblOzetTarifSayi = null!;
        private LabelControl lblOzetSktSayi = null!;
        private LabelControl lblOzetUyelik = null!;

        // AI Tarif Üret Sayfası Bileşenleri
        private SimpleButton btnModTuzlu = null!;
        private SimpleButton btnModTatli = null!;
        private SimpleButton btnKaynakKiler = null!;
        private SimpleButton btnKaynakKatalog = null!;
        private Panel pnlTarifKategoriFiltre = null!;
        private ComboBoxEdit cmbTarifKategori = null!;
        private TextEdit txtTarifMalzemeAra = null!;
        private FlowLayoutPanel flowHizliMalzemeler = null!;
        private FlowLayoutPanel flowSeciliMalzemeler = null!;
        private Panel pnlSeciliKutu = null!;
        private TextEdit txtEkstraMalzeme = null!;
        private SpinEdit nudPorsiyon = null!;
        private ComboBoxEdit cmbDiyet = null!;
        private SimpleButton btnTarifUret = null!;

        private LabelControl lblTarifBaslik = null!;
        private LabelControl lblTarifAltBilgi = null!;
        private Panel pnlKaloriBanner = null!;
        private LabelControl lblKaloriBanner = null!;
        private RichTextBox rtbTarifSonuc = null!;
        private SimpleButton btnDeftereKaydet = null!;
        private SimpleButton btnPdfKart = null!;
        private LabelControl lblSefBaslik = null!;
        private RichTextBox rtbSefSohbet = null!;
        private TextEdit txtSefSoru = null!;
        private SimpleButton btnSefeSor = null!;

        // Reçete Defterim Bileşenleri
        private ListBoxControl lstDefterTarifler = null!;
        private LabelControl lblDefterSeciliBaslik = null!;
        private LabelControl lblDefterKaloriFiyatBanner = null!;
        private RichTextBox rtbDefterDetay = null!;

        // Katalog & Kilerim Bileşenleri (2 Panelli Yeni Düzen)
        private ComboBoxEdit cmbKilerKatalogKategori = null!;
        private TextEdit txtKilerKatalogAra = null!;
        private ListBoxControl lstKilerKatalogUrunler = null!;
        private TextEdit txtKilerUrunAdi = null!;
        private SpinEdit nudKilerMiktar = null!;
        private ComboBoxEdit cmbKilerBirim = null!;
        private DateEdit dtKilerSkt = null!;
        private DataGridView dgvKiler = null!;
        private LabelControl lblKilerOzet = null!;

        // Alışveriş Listesi Bileşenleri
        private CheckedListBoxControl chkAlisverisListesi = null!;
        private TextEdit txtAlisverisEkle = null!;

        // LACİVERT & MAVİ RENK PALETİ (SIFIR TURUNCU, SIFIR EMOJİ)
        private static readonly Color RenkGeceLacivert = Color.FromArgb(13, 27, 42);
        private static readonly Color RenkKoyuLacivert = Color.FromArgb(20, 38, 61);
        private static readonly Color RenkKraliyetLacivert = Color.FromArgb(30, 58, 138);
        private static readonly Color RenkSafirMavi = Color.FromArgb(29, 78, 216);
        private static readonly Color RenkOkyanusMavi = Color.FromArgb(2, 132, 199);
        private static readonly Color RenkKoyuGokMavi = Color.FromArgb(3, 105, 161);

        private static readonly Color RenkZeminAnaSayfa = Color.FromArgb(224, 235, 250);
        private static readonly Color RenkZeminTuzlu = Color.FromArgb(234, 242, 254);
        private static readonly Color RenkZeminTatli = Color.FromArgb(220, 241, 254);
        private static readonly Color RenkZeminVarsayilan = Color.FromArgb(236, 243, 253);

        private static readonly Color RenkKart = Color.White;
        private static readonly Color RenkBuzMaviAcik = Color.FromArgb(219, 234, 254);
        private static readonly Color RenkGokMaviAcik = Color.FromArgb(186, 230, 253);
        private static readonly Color RenkPasifButon = Color.FromArgb(238, 244, 252);
        private static readonly Color RenkKenarlikMavi = Color.FromArgb(191, 219, 254);
        private static readonly Color RenkMetinKoyu = Color.FromArgb(15, 23, 42);
        private static readonly Color RenkMetinIkincil = Color.FromArgb(71, 85, 105);

        public FrmAiMutfakAsistani()
        {
            InitializeComponent();
            ArayuzuKur();
            Load += FrmAiMutfakAsistani_Load;
        }

        private void ArayuzuKur()
        {
            SuspendLayout();
            Controls.Clear();

            Text = "GASTRO AI | Akıllı Mutfak & Restoran Yönetim Stüdyosu";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1240, 760);
            Size = new Size(1380, 830);
            BackColor = RenkZeminTuzlu;

            var tblRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            tblRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 245F));
            tblRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tblRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // 1. SOL LACİVERT NAVİGASYON MENÜSÜ
            var pnlSolMenu = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkGeceLacivert,
                Padding = new Padding(0)
            };

            var pnlMarka = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = RenkGeceLacivert,
                Padding = new Padding(18, 16, 14, 10)
            };

            var lblMarkaAna = new LabelControl
            {
                Text = "GASTRO AI",
                Dock = DockStyle.Top,
                Height = 28,
                UseMnemonic = false
            };
            lblMarkaAna.Appearance.Font = new Font("Segoe UI", 14.5F, FontStyle.Bold);
            lblMarkaAna.Appearance.ForeColor = Color.White;

            var lblMarkaAlt = new LabelControl
            {
                Text = "AKILLI MUTFAK YÖNETİMİ",
                Dock = DockStyle.Top,
                Height = 18,
                UseMnemonic = false
            };
            lblMarkaAlt.Appearance.Font = new Font("Segoe UI", 7.8F, FontStyle.Bold);
            lblMarkaAlt.Appearance.ForeColor = Color.FromArgb(125, 211, 252);

            pnlMarka.Controls.Add(lblMarkaAlt);
            pnlMarka.Controls.Add(lblMarkaAna);

            var pnlKullaniciKart = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 68,
                BackColor = RenkKoyuLacivert,
                Padding = new Padding(16, 12, 14, 10)
            };

            lblSolKullaniciAdi = new LabelControl
            {
                Text = AktifOturum.GosterimAdi.ToLowerInvariant(),
                Dock = DockStyle.Top,
                Height = 22,
                UseMnemonic = false
            };
            lblSolKullaniciAdi.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblSolKullaniciAdi.Appearance.ForeColor = Color.White;

            lblSolUyelikDurumu = new LabelControl
            {
                Text = AktifOturum.RozetMetni,
                Dock = DockStyle.Top,
                Height = 18,
                UseMnemonic = false
            };
            lblSolUyelikDurumu.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblSolUyelikDurumu.Appearance.ForeColor = Color.FromArgb(147, 197, 253);

            pnlKullaniciKart.Controls.Add(lblSolUyelikDurumu);
            pnlKullaniciKart.Controls.Add(lblSolKullaniciAdi);

            var pnlMenuListe = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkGeceLacivert,
                Padding = new Padding(10, 6, 10, 6)
            };

            var flowMenu = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = RenkGeceLacivert
            };

            flowMenu.Controls.Add(MenuGrupBasligiOlustur("GENEL MENÜ"));
            flowMenu.Controls.Add(MenuButonuOlustur("genel", "Genel Bakış"));
            flowMenu.Controls.Add(MenuButonuOlustur("tarif", "AI Tarif Üret"));
            flowMenu.Controls.Add(MenuButonuOlustur("defter", "Reçete Defterim"));

            flowMenu.Controls.Add(MenuGrupBasligiOlustur("STOK YÖNETİMİ"));
            flowMenu.Controls.Add(MenuButonuOlustur("kiler", "Katalog & Kilerim"));
            flowMenu.Controls.Add(MenuButonuOlustur("alisveris", "Alışveriş Listesi"));

            flowMenu.Controls.Add(MenuGrupBasligiOlustur("PROFESYONEL ARAÇLAR"));
            flowMenu.Controls.Add(MenuButonuOlustur("maliyet", "Maliyet & Kalori Analizi"));
            flowMenu.Controls.Add(MenuButonuOlustur("takvim", "Menü Takvimi"));
            flowMenu.Controls.Add(MenuButonuOlustur("pdf", "PDF Reçete Kartı"));

            pnlMenuListe.Controls.Add(flowMenu);
            pnlSolMenu.Controls.Add(pnlMenuListe);
            pnlSolMenu.Controls.Add(pnlMarka);
            pnlSolMenu.Controls.Add(pnlKullaniciKart);

            // 2. SAĞ ANA ALAN
            var tblSag = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            tblSag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tblSag.RowStyles.Add(new RowStyle(SizeType.Absolute, 74F));
            tblSag.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var pnlHeader = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(24, 12, 24, 10)
            };

            var pnlHeaderSol = new Panel
            {
                Dock = DockStyle.Left,
                Width = 620,
                BackColor = Color.White
            };

            lblSayfaBaslik = new LabelControl
            {
                Text = "AI Tarif Üret",
                Dock = DockStyle.Top,
                Height = 28,
                UseMnemonic = false
            };
            lblSayfaBaslik.Appearance.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblSayfaBaslik.Appearance.ForeColor = RenkMetinKoyu;

            lblSayfaAltBaslik = new LabelControl
            {
                Text = "Kişisel kilerinden veya kategorili katalogdan malzemelerini seç, şef reçeteni oluştur.",
                Dock = DockStyle.Top,
                Height = 20,
                UseMnemonic = false
            };
            lblSayfaAltBaslik.Appearance.Font = new Font("Segoe UI", 9F);
            lblSayfaAltBaslik.Appearance.ForeColor = RenkMetinIkincil;

            pnlHeaderSol.Controls.Add(lblSayfaAltBaslik);
            pnlHeaderSol.Controls.Add(lblSayfaBaslik);

            var flowHeaderSag = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Color.White
            };

            btnUyelikRozet = ButonOlustur(AktifOturum.RozetMetni, 152, 36, RenkBuzMaviAcik, RenkKraliyetLacivert, 8.8F);
            btnUyelikRozet.Margin = new Padding(0, 0, 10, 0);
            btnUyelikRozet.Click += (s, e) => PremiumPenceresiAc();

            btnPremiumDurum = ButonOlustur("Premium Aktif", 142, 36, RenkSafirMavi, Color.White, 9.2F);
            btnPremiumDurum.Margin = new Padding(0, 0, 10, 0);
            btnPremiumDurum.Click += (s, e) => PremiumPenceresiAc();

            var btnCikis = ButonOlustur("Çıkış Yap", 104, 36, RenkPasifButon, RenkMetinKoyu, 9.2F);
            btnCikis.Click += (s, e) =>
            {
                AktifOturum.CikisYap();
                Close();
            };

            flowHeaderSag.Controls.AddRange(new Control[] { btnUyelikRozet, btnPremiumDurum, btnCikis });

            var pnlHeaderAltCizgi = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = RenkKenarlikMavi };

            pnlHeader.Controls.Add(pnlHeaderSol);
            pnlHeader.Controls.Add(flowHeaderSag);
            pnlHeader.Controls.Add(pnlHeaderAltCizgi);

            pnlIcerikKapsayici = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkZeminTuzlu,
                Padding = new Padding(22, 18, 22, 20)
            };

            pnlSayfaGenelBakis = GenelBakisSayfasiniOlustur();
            pnlSayfaTarif = TarifSayfasiniOlustur();
            pnlSayfaDefter = DefterSayfasiniOlustur();
            pnlSayfaKiler = KilerSayfasiniOlustur();
            pnlSayfaAlisveris = AlisverisSayfasiniOlustur();

            pnlIcerikKapsayici.Controls.Add(pnlSayfaGenelBakis);
            pnlIcerikKapsayici.Controls.Add(pnlSayfaTarif);
            pnlIcerikKapsayici.Controls.Add(pnlSayfaDefter);
            pnlIcerikKapsayici.Controls.Add(pnlSayfaKiler);
            pnlIcerikKapsayici.Controls.Add(pnlSayfaAlisveris);

            tblSag.Controls.Add(pnlHeader, 0, 0);
            tblSag.Controls.Add(pnlIcerikKapsayici, 0, 1);

            tblRoot.Controls.Add(pnlSolMenu, 0, 0);
            tblRoot.Controls.Add(tblSag, 1, 0);
            Controls.Add(tblRoot);

            UyelikDurumunuGuncelle();
            SayfaAc("tarif");
            ResumeLayout(true);
        }

        // =========================================================================
        // SAYFA 0: GENEL BAKIŞ (LACİVERT KURUMSAL ANA SAYFA)
        // =========================================================================
        private Panel GenelBakisSayfasiniOlustur()
        {
            var sayfa = new Panel { Dock = DockStyle.Fill, BackColor = RenkZeminAnaSayfa };

            var pnlHero = new Panel
            {
                Dock = DockStyle.Top,
                Height = 135,
                BackColor = RenkGeceLacivert,
                Padding = new Padding(26, 22, 26, 20)
            };

            var lblHeroBaslik = new LabelControl
            {
                Text = "GASTRO AI | Akıllı Mutfak Kontrol Merkezi",
                Dock = DockStyle.Top,
                Height = 32,
                UseMnemonic = false
            };
            lblHeroBaslik.Appearance.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblHeroBaslik.Appearance.ForeColor = Color.White;

            var lblHeroAciklama = new LabelControl
            {
                Text = "Kişisel kiler stoklarınızı yönetin, kategorili katalogdan malzeme seçerek şef reçeteleri oluşturun ve tariflerinizin 1 porsiyon kalori ile toplam fiyatını hesaplayın.",
                Dock = DockStyle.Top,
                Height = 24,
                UseMnemonic = false
            };
            lblHeroAciklama.Appearance.Font = new Font("Segoe UI", 9.6F);
            lblHeroAciklama.Appearance.ForeColor = Color.FromArgb(191, 219, 254);

            var flowHeroButonlar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = RenkGeceLacivert
            };

            var btnHizliTarif = ButonOlustur("Yeni Tarif Üret", 165, 36, RenkSafirMavi, Color.White, 9.5F);
            btnHizliTarif.Margin = new Padding(0, 0, 12, 0);
            btnHizliTarif.Click += (s, e) => SayfaAc("tarif");

            var btnHizliKiler = ButonOlustur("Katalog & Kilerim", 175, 36, RenkKoyuLacivert, Color.FromArgb(219, 234, 254), 9.5F);
            btnHizliKiler.Margin = new Padding(0, 0, 12, 0);
            btnHizliKiler.Click += (s, e) => SayfaAc("kiler");

            var btnHizliDefter = ButonOlustur("Reçete Defterim", 165, 36, RenkKoyuLacivert, Color.FromArgb(219, 234, 254), 9.5F);
            btnHizliDefter.Click += (s, e) => SayfaAc("defter");

            flowHeroButonlar.Controls.AddRange(new Control[] { btnHizliTarif, btnHizliKiler, btnHizliDefter });

            pnlHero.Controls.Add(flowHeroButonlar);
            pnlHero.Controls.Add(lblHeroAciklama);
            pnlHero.Controls.Add(lblHeroBaslik);

            var tblKartlar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 148,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(0, 18, 0, 0),
                BackColor = RenkZeminAnaSayfa
            };
            for (int i = 0; i < 4; i++)
                tblKartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tblKartlar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            tblKartlar.Controls.Add(IstatistikKartiOlustur("KİLERDEKİ ÜRÜN", "0 Ürün", "Kişisel stok kaydı", RenkKraliyetLacivert, out lblOzetKilerSayi), 0, 0);
            tblKartlar.Controls.Add(IstatistikKartiOlustur("KAYITLI REÇETE", "0 Tarif", "Reçete defterinizde", RenkKoyuLacivert, out lblOzetTarifSayi), 1, 0);
            tblKartlar.Controls.Add(IstatistikKartiOlustur("SKT UYARISI", "0 Ürün", "5 gün içinde dolacak", RenkSafirMavi, out lblOzetSktSayi), 2, 0);
            tblKartlar.Controls.Add(IstatistikKartiOlustur("HESAP STATÜSÜ", AktifOturum.RozetMetni, AktifOturum.GosterimAdi, RenkGeceLacivert, out lblOzetUyelik), 3, 0);

            var pnlAltBilgi = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(24, 20, 24, 20),
                Margin = new Padding(0, 18, 0, 0)
            };

            var lblModullerBaslik = new LabelControl
            {
                Text = "Profesyonel Mutfak & Restoran Araçları",
                Dock = DockStyle.Top,
                Height = 30,
                UseMnemonic = false
            };
            lblModullerBaslik.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblModullerBaslik.Appearance.ForeColor = RenkMetinKoyu;

            var flowAraclar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 95,
                Padding = new Padding(0, 12, 0, 0),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = Color.White
            };

            var btnKartMaliyet = ButonOlustur("Tarif Bazlı Maliyet & Kalori Analizi", 300, 56, RenkKraliyetLacivert, Color.White, 9.8F);
            btnKartMaliyet.Margin = new Padding(0, 0, 14, 10);
            btnKartMaliyet.Click += (s, e) => MaliyetAnalizAc();

            var btnKartTakvim = ButonOlustur("Haftalık Restoran Menü Takvimi", 290, 56, RenkSafirMavi, Color.White, 9.8F);
            btnKartTakvim.Margin = new Padding(0, 0, 14, 10);
            btnKartTakvim.Click += (s, e) => MenuTakvimAc();

            var btnKartPdf = ButonOlustur("Profesyonel PDF Reçete Kartı", 290, 56, RenkOkyanusMavi, Color.White, 9.8F);
            btnKartPdf.Click += (s, e) => AktifTarifiPdfOlarakIndir();

            flowAraclar.Controls.AddRange(new Control[] { btnKartMaliyet, btnKartTakvim, btnKartPdf });
            pnlAltBilgi.Controls.Add(flowAraclar);
            pnlAltBilgi.Controls.Add(lblModullerBaslik);

            sayfa.Controls.Add(pnlAltBilgi);
            sayfa.Controls.Add(tblKartlar);
            sayfa.Controls.Add(pnlHero);
            return sayfa;
        }

        // =========================================================================
        // SAYFA 1: AI TARİF ÜRET (KATEGORİLİ KATALOG + TARİF KALORİ/FİYAT)
        // =========================================================================
        private Panel TarifSayfasiniOlustur()
        {
            var sayfa = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
            tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // SOL KART: TARİF AYARLARI
            var pnlSolKart = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkKart,
                Padding = new Padding(20, 16, 20, 16),
                Margin = new Padding(0, 0, 14, 0)
            };

            var lblSolBaslik = new LabelControl
            {
                Text = "Tarif Ayarları",
                Dock = DockStyle.Top,
                Height = 28,
                UseMnemonic = false
            };
            lblSolBaslik.Appearance.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
            lblSolBaslik.Appearance.ForeColor = RenkMetinKoyu;

            var tblMod = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 3, 0, 3),
                BackColor = RenkKart
            };
            tblMod.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tblMod.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            btnModTuzlu = ButonOlustur("Tuzlu Yemek", 180, 36, RenkKraliyetLacivert, Color.White, 9.5F);
            btnModTuzlu.Dock = DockStyle.Fill;
            btnModTuzlu.Margin = new Padding(0, 0, 6, 0);
            btnModTuzlu.Click += (s, e) => ModDegistir(false);

            btnModTatli = ButonOlustur("Tatlı & Pastacılık", 180, 36, RenkPasifButon, RenkMetinKoyu, 9.5F);
            btnModTatli.Dock = DockStyle.Fill;
            btnModTatli.Margin = new Padding(6, 0, 0, 0);
            btnModTatli.Click += (s, e) => ModDegistir(true);

            tblMod.Controls.Add(btnModTuzlu, 0, 0);
            tblMod.Controls.Add(btnModTatli, 1, 0);

            var tblKaynak = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 2, 0, 3),
                BackColor = RenkKart
            };
            tblKaynak.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tblKaynak.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            btnKaynakKiler = ButonOlustur("Kişisel Kilerimden", 180, 34, RenkBuzMaviAcik, RenkKraliyetLacivert, 9F);
            btnKaynakKiler.Dock = DockStyle.Fill;
            btnKaynakKiler.Margin = new Padding(0, 0, 6, 0);
            btnKaynakKiler.Click += (s, e) => KaynakDegistir(false);

            btnKaynakKatalog = ButonOlustur("Katalogdan Seç", 180, 34, RenkPasifButon, RenkMetinKoyu, 9F);
            btnKaynakKatalog.Dock = DockStyle.Fill;
            btnKaynakKatalog.Margin = new Padding(6, 0, 0, 0);
            btnKaynakKatalog.Click += (s, e) => KaynakDegistir(true);

            tblKaynak.Controls.Add(btnKaynakKiler, 0, 0);
            tblKaynak.Controls.Add(btnKaynakKatalog, 1, 0);

            // KATEGORİ SEÇİCİ & ARAMA ÇUBUĞU (Katalogdan Seç veya Kiler Filtresi için)
            pnlTarifKategoriFiltre = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(0, 4, 0, 4),
                BackColor = RenkKart
            };

            var tblFiltre = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = RenkKart
            };
            tblFiltre.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            tblFiltre.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));

            cmbTarifKategori = new ComboBoxEdit
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 6, 0)
            };
            cmbTarifKategori.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            cmbTarifKategori.Properties.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            cmbTarifKategori.SelectedIndexChanged += (s, e) => HizliMalzemeleriYenile();

            txtTarifMalzemeAra = new TextEdit
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 0, 0, 0)
            };
            txtTarifMalzemeAra.Properties.NullValuePrompt = "Malzeme ara...";
            txtTarifMalzemeAra.Properties.NullValuePromptShowForEmptyValue = true;
            txtTarifMalzemeAra.Properties.Appearance.Font = new Font("Segoe UI", 9F);
            txtTarifMalzemeAra.EditValueChanged += (s, e) => HizliMalzemeleriYenile();

            tblFiltre.Controls.Add(cmbTarifKategori, 0, 0);
            tblFiltre.Controls.Add(txtTarifMalzemeAra, 1, 0);
            pnlTarifKategoriFiltre.Controls.Add(tblFiltre);

            // ALT KISIM: ELLE MALZEME + PORSİYON/DİYET + TARİF ÜRET BUTONU
            var pnlSolAlt = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 144,
                BackColor = RenkKart,
                Padding = new Padding(0, 6, 0, 0)
            };

            txtEkstraMalzeme = new TextEdit
            {
                Dock = DockStyle.Top,
                Height = 32
            };
            txtEkstraMalzeme.Properties.NullValuePrompt = "Elle ekstra malzeme yaz (virgülle ayır)...";
            txtEkstraMalzeme.Properties.NullValuePromptShowForEmptyValue = true;
            txtEkstraMalzeme.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);

            var pnlAyarSatir = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                Padding = new Padding(0, 6, 0, 4),
                BackColor = RenkKart
            };

            var lblPorsiyon = new LabelControl
            {
                Text = "Porsiyon:",
                AutoSizeMode = LabelAutoSizeMode.None,
                Location = new Point(0, 10),
                Size = new Size(68, 24),
                UseMnemonic = false
            };
            lblPorsiyon.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblPorsiyon.Appearance.ForeColor = RenkMetinKoyu;

            nudPorsiyon = new SpinEdit
            {
                Location = new Point(70, 8),
                Size = new Size(68, 28)
            };
            nudPorsiyon.Properties.MinValue = 1;
            nudPorsiyon.Properties.MaxValue = 30;
            nudPorsiyon.Value = 2;
            nudPorsiyon.Properties.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);

            var lblDiyet = new LabelControl
            {
                Text = "Diyet:",
                AutoSizeMode = LabelAutoSizeMode.None,
                Location = new Point(152, 10),
                Size = new Size(46, 24),
                UseMnemonic = false
            };
            lblDiyet.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblDiyet.Appearance.ForeColor = RenkKraliyetLacivert;

            cmbDiyet = new ComboBoxEdit
            {
                Location = new Point(200, 8),
                Size = new Size(185, 28)
            };
            cmbDiyet.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            cmbDiyet.Properties.Items.AddRange(new object[]
            {
                "Standart",
                "Yüksek Protein",
                "Ketojenik",
                "Glutensiz",
                "Vegan",
                "Düşük Kalorili"
            });
            cmbDiyet.SelectedIndex = 0;
            cmbDiyet.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);

            pnlAyarSatir.Controls.AddRange(new Control[] { lblPorsiyon, nudPorsiyon, lblDiyet, cmbDiyet });

            btnTarifUret = ButonOlustur("Yapay Zeka ile Tarif Üret", 360, 44, RenkKraliyetLacivert, Color.White, 10.5F);
            btnTarifUret.Dock = DockStyle.Bottom;
            btnTarifUret.Click += BtnTarifUret_Click;

            pnlSolAlt.Controls.Add(pnlAyarSatir);
            pnlSolAlt.Controls.Add(txtEkstraMalzeme);
            pnlSolAlt.Controls.Add(btnTarifUret);

            pnlSeciliKutu = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 64,
                BackColor = Color.FromArgb(241, 246, 254),
                Padding = new Padding(8, 6, 8, 6),
                Margin = new Padding(0, 6, 0, 6)
            };

            flowSeciliMalzemeler = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                BackColor = Color.FromArgb(241, 246, 254)
            };
            pnlSeciliKutu.Controls.Add(flowSeciliMalzemeler);

            flowHizliMalzemeler = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                Padding = new Padding(0, 6, 0, 6),
                BackColor = RenkKart
            };

            pnlSolKart.Controls.Add(flowHizliMalzemeler);
            pnlSolKart.Controls.Add(pnlSeciliKutu);
            pnlSolKart.Controls.Add(pnlTarifKategoriFiltre);
            pnlSolKart.Controls.Add(tblKaynak);
            pnlSolKart.Controls.Add(tblMod);
            pnlSolKart.Controls.Add(lblSolBaslik);
            pnlSolKart.Controls.Add(pnlSolAlt);

            // SAĞ KART: REÇETE PANOSU & TARİF KALORİ/FİYAT ÖZETİ
            var pnlSagKart = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkKart,
                Padding = new Padding(20, 16, 20, 16)
            };

            lblTarifBaslik = new LabelControl
            {
                Text = "Şefin Reçete Panosu",
                Dock = DockStyle.Top,
                Height = 30,
                UseMnemonic = false
            };
            lblTarifBaslik.Appearance.Font = new Font("Segoe UI", 13.5F, FontStyle.Bold);
            lblTarifBaslik.Appearance.ForeColor = RenkMetinKoyu;

            lblTarifAltBilgi = new LabelControl
            {
                Text = "Malzemelerinizi seçip 'Yapay Zeka ile Tarif Üret' butonuna basın.",
                Dock = DockStyle.Top,
                Height = 20,
                UseMnemonic = false
            };
            lblTarifAltBilgi.Appearance.Font = new Font("Segoe UI", 8.8F);
            lblTarifAltBilgi.Appearance.ForeColor = RenkMetinIkincil;

            // TARİFİN 1 PORSİYON KALORİSİ VE TOPLAM FİYAT ŞERİDİ
            pnlKaloriBanner = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.FromArgb(232, 241, 253),
                Padding = new Padding(12, 8, 12, 6)
            };
            lblKaloriBanner = new LabelControl
            {
                Text = "Tarif üretildiğinde 1 Porsiyon Kalori, Toplam Kalori ve Toplam Tarif Fiyatı burada gösterilir.",
                Dock = DockStyle.Fill,
                UseMnemonic = false
            };
            lblKaloriBanner.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblKaloriBanner.Appearance.ForeColor = RenkKraliyetLacivert;
            pnlKaloriBanner.Controls.Add(lblKaloriBanner);

            var pnlSohbetAlt = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 144,
                BackColor = RenkKart,
                Padding = new Padding(0, 6, 0, 0)
            };

            lblSefBaslik = new LabelControl
            {
                Text = "Şefe Soru Sor (Canlı Sohbet)",
                Dock = DockStyle.Top,
                Height = 24,
                UseMnemonic = false
            };
            lblSefBaslik.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblSefBaslik.Appearance.ForeColor = RenkKraliyetLacivert;

            var pnlSoruGirisBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 34,
                BackColor = RenkKart
            };

            txtSefSoru = new TextEdit { Dock = DockStyle.Fill };
            txtSefSoru.Properties.NullValuePrompt = "Tarifle ilgili şefe soru sorun (Örn: Krema yerine ne kullanabilirim?)...";
            txtSefSoru.Properties.NullValuePromptShowForEmptyValue = true;
            txtSefSoru.Properties.Appearance.Font = new Font("Segoe UI", 9.2F);

            btnSefeSor = ButonOlustur("Gönder", 92, 32, RenkGeceLacivert, Color.White, 9.2F);
            btnSefeSor.Dock = DockStyle.Right;
            btnSefeSor.Click += BtnSefeSor_Click;

            pnlSoruGirisBar.Controls.Add(txtSefSoru);
            pnlSoruGirisBar.Controls.Add(btnSefeSor);

            rtbSefSohbet = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(248, 251, 255),
                ForeColor = RenkMetinKoyu,
                Font = new Font("Segoe UI", 9.2F),
                Text = "Aktif tarif oluşturduğunuzda şefe soru sorabilirsiniz."
            };

            pnlSohbetAlt.Controls.Add(rtbSefSohbet);
            pnlSohbetAlt.Controls.Add(lblSefBaslik);
            pnlSohbetAlt.Controls.Add(pnlSoruGirisBar);

            var pnlAksiyonBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                Padding = new Padding(0, 6, 0, 4),
                BackColor = RenkKart
            };

            btnDeftereKaydet = ButonOlustur("Reçete Defterine Kaydet", 205, 36, RenkSafirMavi, Color.White, 9.2F);
            btnDeftereKaydet.Location = new Point(0, 6);
            btnDeftereKaydet.Click += BtnDeftereKaydet_Click;

            btnPdfKart = ButonOlustur("PDF Reçete Kartı", 168, 36, RenkPasifButon, RenkMetinKoyu, 9.2F);
            btnPdfKart.Location = new Point(215, 6);
            btnPdfKart.Click += (s, e) => AktifTarifiPdfOlarakIndir();

            pnlAksiyonBar.Controls.Add(btnDeftereKaydet);
            pnlAksiyonBar.Controls.Add(btnPdfKart);

            rtbTarifSonuc = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                ForeColor = RenkMetinKoyu,
                Font = new Font("Segoe UI", 10.2F),
                Text = "Sol panelden kilerinizdeki veya kategorili katalogdaki malzemeleri seçin, ardından 'Yapay Zeka ile Tarif Üret' butonuna tıklayın."
            };

            pnlSagKart.Controls.Add(rtbTarifSonuc);
            pnlSagKart.Controls.Add(pnlKaloriBanner);
            pnlSagKart.Controls.Add(lblTarifAltBilgi);
            pnlSagKart.Controls.Add(lblTarifBaslik);
            pnlSagKart.Controls.Add(pnlAksiyonBar);
            pnlSagKart.Controls.Add(pnlSohbetAlt);

            tbl.Controls.Add(pnlSolKart, 0, 0);
            tbl.Controls.Add(pnlSagKart, 1, 0);
            sayfa.Controls.Add(tbl);
            return sayfa;
        }

        // =========================================================================
        // SAYFA 2: REÇETE DEFTERİM (TARİF + 1 PORSİYON KALORİ & TOPLAM FİYAT)
        // =========================================================================
        private Panel DefterSayfasiniOlustur()
        {
            var sayfa = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 365F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var pnlSol = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkKart,
                Padding = new Padding(18),
                Margin = new Padding(0, 0, 14, 0)
            };

            var lblBaslik = new LabelControl
            {
                Text = "Kayıtlı Tariflerim",
                Dock = DockStyle.Top,
                Height = 30,
                UseMnemonic = false
            };
            lblBaslik.Appearance.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
            lblBaslik.Appearance.ForeColor = RenkMetinKoyu;

            lstDefterTarifler = new ListBoxControl
            {
                Dock = DockStyle.Fill,
                ItemHeight = 34
            };
            lstDefterTarifler.Appearance.Font = new Font("Segoe UI", 9.8F, FontStyle.Bold);
            lstDefterTarifler.Appearance.ForeColor = RenkMetinKoyu;
            lstDefterTarifler.SelectedIndexChanged += (s, e) => DefterTarifiGoster();

            pnlSol.Controls.Add(lstDefterTarifler);
            pnlSol.Controls.Add(lblBaslik);

            var pnlSag = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkKart,
                Padding = new Padding(22)
            };

            lblDefterSeciliBaslik = new LabelControl
            {
                Text = "Kayıtlı Reçete Detayı",
                Dock = DockStyle.Top,
                Height = 32,
                UseMnemonic = false
            };
            lblDefterSeciliBaslik.Appearance.Font = new Font("Segoe UI", 13.5F, FontStyle.Bold);
            lblDefterSeciliBaslik.Appearance.ForeColor = RenkKraliyetLacivert;

            var pnlDefterBilgiSerit = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.FromArgb(232, 241, 253),
                Padding = new Padding(12, 8, 12, 6)
            };

            lblDefterKaloriFiyatBanner = new LabelControl
            {
                Text = "Soldan bir tarif seçtiğinizde 1 Porsiyon Kalorisi ve Toplam Fiyatı burada görüntülenir.",
                Dock = DockStyle.Fill,
                UseMnemonic = false
            };
            lblDefterKaloriFiyatBanner.Appearance.Font = new Font("Segoe UI", 9.2F, FontStyle.Bold);
            lblDefterKaloriFiyatBanner.Appearance.ForeColor = RenkKraliyetLacivert;
            pnlDefterBilgiSerit.Controls.Add(lblDefterKaloriFiyatBanner);

            var pnlDefterAlt = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                Padding = new Padding(0, 8, 0, 0),
                BackColor = RenkKart
            };

            var btnDefterPdf = ButonOlustur("Seçili Tarifi PDF Olarak İndir", 230, 36, RenkSafirMavi, Color.White, 9.2F);
            btnDefterPdf.Click += (s, e) => AktifTarifiPdfOlarakIndir();
            pnlDefterAlt.Controls.Add(btnDefterPdf);

            rtbDefterDetay = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(248, 251, 255),
                ForeColor = RenkMetinKoyu,
                Font = new Font("Segoe UI", 10.5F),
                Text = "Sol listeden bir tarif seçtiğinizde tüm malzeme listesi ve hazırlanış adımları burada okunaklı şekilde görüntülenir."
            };

            pnlSag.Controls.Add(rtbDefterDetay);
            pnlSag.Controls.Add(pnlDefterBilgiSerit);
            pnlSag.Controls.Add(lblDefterSeciliBaslik);
            pnlSag.Controls.Add(pnlDefterAlt);

            tbl.Controls.Add(pnlSol, 0, 0);
            tbl.Controls.Add(pnlSag, 1, 0);
            sayfa.Controls.Add(tbl);
            return sayfa;
        }

        // =========================================================================
        // SAYFA 3: KATALOG & KİLERİM (SOLDA KATEGORİLİ KATALOG + ELLE EKLEME, SAĞDA STOK)
        // =========================================================================
        private Panel KilerSayfasiniOlustur()
        {
            var sayfa = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // ---------------------------------------------------------------------
            // SOL KART: KATEGORİLİ KATALOG SEÇİMİ & ELLE ÜRÜN + ADET EKLEME
            // ---------------------------------------------------------------------
            var pnlSol = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkKart,
                Padding = new Padding(18, 16, 18, 16),
                Margin = new Padding(0, 0, 14, 0)
            };

            var lblSolBaslik = new LabelControl
            {
                Text = "Katalogdan Seç veya Elle Ürün Ekle",
                Dock = DockStyle.Top,
                Height = 28,
                UseMnemonic = false
            };
            lblSolBaslik.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblSolBaslik.Appearance.ForeColor = RenkMetinKoyu;

            var lblKatEtiket = new LabelControl
            {
                Text = "1. Kategori Seçin (Seçtiğiniz kategorideki tüm ürünler aşağıda listelenir):",
                Dock = DockStyle.Top,
                Height = 20,
                UseMnemonic = false
            };
            lblKatEtiket.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblKatEtiket.Appearance.ForeColor = RenkMetinIkincil;

            cmbKilerKatalogKategori = new ComboBoxEdit
            {
                Dock = DockStyle.Top,
                Height = 32
            };
            cmbKilerKatalogKategori.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            cmbKilerKatalogKategori.Properties.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            cmbKilerKatalogKategori.SelectedIndexChanged += (s, e) => KilerKatalogListesiniYenile();

            var pnlAra = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(0, 6, 0, 2), BackColor = RenkKart };
            txtKilerKatalogAra = new TextEdit { Dock = DockStyle.Fill };
            txtKilerKatalogAra.Properties.NullValuePrompt = "Seçili kategori içinde ürün ara...";
            txtKilerKatalogAra.Properties.NullValuePromptShowForEmptyValue = true;
            txtKilerKatalogAra.EditValueChanged += (s, e) => KilerKatalogListesiniYenile();
            pnlAra.Controls.Add(txtKilerKatalogAra);

            // Alt Ekleme Formu (Seçilen ürün veya elle yazılan ürün + Miktar/Adet + Birim + SKT)
            var pnlEkleForm = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 165,
                BackColor = Color.FromArgb(241, 246, 254),
                Padding = new Padding(12, 10, 12, 10)
            };

            var lblElleBaslik = new LabelControl
            {
                Text = "2. Seçilen veya Elle Yazılan Ürün Bilgisi & Kiler Adedi / Miktarı:",
                Dock = DockStyle.Top,
                Height = 20,
                UseMnemonic = false
            };
            lblElleBaslik.Appearance.Font = new Font("Segoe UI", 8.6F, FontStyle.Bold);
            lblElleBaslik.Appearance.ForeColor = RenkKraliyetLacivert;

            txtKilerUrunAdi = new TextEdit
            {
                Dock = DockStyle.Top,
                Height = 32
            };
            txtKilerUrunAdi.Properties.NullValuePrompt = "Listeden seçin veya özel ürün adını elle yazın...";
            txtKilerUrunAdi.Properties.NullValuePromptShowForEmptyValue = true;
            txtKilerUrunAdi.Properties.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);

            var pnlMiktarSatir = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                Padding = new Padding(0, 8, 0, 4),
                BackColor = Color.FromArgb(241, 246, 254)
            };

            var lblAdet = new LabelControl
            {
                Text = "Adet/Miktar:",
                AutoSizeMode = LabelAutoSizeMode.None,
                Location = new Point(0, 11),
                Size = new Size(78, 22),
                UseMnemonic = false
            };
            lblAdet.Appearance.Font = new Font("Segoe UI", 8.8F, FontStyle.Bold);
            lblAdet.Appearance.ForeColor = RenkMetinKoyu;

            nudKilerMiktar = new SpinEdit
            {
                Location = new Point(80, 8),
                Size = new Size(78, 28)
            };
            nudKilerMiktar.Properties.MinValue = 1;
            nudKilerMiktar.Properties.MaxValue = 100000;
            nudKilerMiktar.Value = 2;

            cmbKilerBirim = new ComboBoxEdit
            {
                Location = new Point(164, 8),
                Size = new Size(92, 28)
            };
            cmbKilerBirim.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            cmbKilerBirim.Properties.Items.AddRange(new object[] { "Adet", "Gram", "Mililitre", "Kilogram", "Litre" });
            cmbKilerBirim.SelectedIndex = 0;

            dtKilerSkt = new DateEdit
            {
                Location = new Point(262, 8),
                Size = new Size(125, 28)
            };
            dtKilerSkt.Properties.NullValuePrompt = "SKT (İsteğe bağlı)";
            dtKilerSkt.Properties.NullValuePromptShowForEmptyValue = true;

            pnlMiktarSatir.Controls.AddRange(new Control[] { lblAdet, nudKilerMiktar, cmbKilerBirim, dtKilerSkt });

            var btnKilerEkle = ButonOlustur("Kişisel Kilerime Ekle", 360, 38, RenkSafirMavi, Color.White, 9.8F);
            btnKilerEkle.Dock = DockStyle.Bottom;
            btnKilerEkle.Click += BtnKilerEkle_Click;

            pnlEkleForm.Controls.Add(pnlMiktarSatir);
            pnlEkleForm.Controls.Add(txtKilerUrunAdi);
            pnlEkleForm.Controls.Add(lblElleBaslik);
            pnlEkleForm.Controls.Add(btnKilerEkle);

            // Orta Katalog Ürün Listesi
            lstKilerKatalogUrunler = new ListBoxControl
            {
                Dock = DockStyle.Fill,
                ItemHeight = 30
            };
            lstKilerKatalogUrunler.Appearance.Font = new Font("Segoe UI", 9.5F);
            lstKilerKatalogUrunler.Appearance.ForeColor = RenkMetinKoyu;
            lstKilerKatalogUrunler.SelectedIndexChanged += (s, e) =>
            {
                int idx = lstKilerKatalogUrunler.SelectedIndex;
                if (idx >= 0 && idx < _kilerKatalogUrunleri.Count)
                {
                    txtKilerUrunAdi.Text = _kilerKatalogUrunleri[idx].Ad;
                }
            };

            pnlSol.Controls.Add(lstKilerKatalogUrunler);
            pnlSol.Controls.Add(pnlAra);
            pnlSol.Controls.Add(cmbKilerKatalogKategori);
            pnlSol.Controls.Add(lblKatEtiket);
            pnlSol.Controls.Add(lblSolBaslik);
            pnlSol.Controls.Add(pnlEkleForm);

            // ---------------------------------------------------------------------
            // SAĞ KART: KİŞİSEL KİLERİM (STOK & ADET TABLOSU)
            // ---------------------------------------------------------------------
            var pnlSag = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = RenkKart,
                Padding = new Padding(18, 16, 18, 16)
            };

            var lblSagBaslik = new LabelControl
            {
                Text = "Kişisel Kilerim (Elimdeki Ürünler ve Adet / Miktarları)",
                Dock = DockStyle.Top,
                Height = 30,
                UseMnemonic = false
            };
            lblSagBaslik.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblSagBaslik.Appearance.ForeColor = RenkMetinKoyu;

            dgvKiler = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                Font = new Font("Segoe UI", 9.6F)
            };
            dgvKiler.RowTemplate.Height = 34;
            dgvKiler.ColumnHeadersHeight = 38;
            dgvKiler.ColumnHeadersDefaultCellStyle.BackColor = RenkGeceLacivert;
            dgvKiler.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvKiler.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.2F, FontStyle.Bold);
            dgvKiler.EnableHeadersVisualStyles = false;
            dgvKiler.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(241, 246, 254);
            dgvKiler.SelectionChanged += DgvKiler_SelectionChanged;

            var pnlSagAlt = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                Padding = new Padding(0, 10, 0, 0),
                BackColor = RenkKart
            };

            lblKilerOzet = new LabelControl
            {
                Text = "Kilerinizde 0 ürün bulunuyor.",
                Dock = DockStyle.Left,
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(220, 36),
                UseMnemonic = false
            };
            lblKilerOzet.Appearance.Font = new Font("Segoe UI", 9.2F, FontStyle.Bold);
            lblKilerOzet.Appearance.ForeColor = RenkMetinKoyu;
            lblKilerOzet.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            var flowSagButonlar = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = RenkKart
            };

            var btnGuncelle = ButonOlustur("Adet / SKT Güncelle", 160, 36, RenkKraliyetLacivert, Color.White, 9F);
            btnGuncelle.Margin = new Padding(0, 0, 8, 0);
            btnGuncelle.Click += BtnKilerGuncelle_Click;

            var btnSil = ButonOlustur("Seçili Ürünü Sil", 132, 36, Color.FromArgb(185, 28, 28), Color.White, 9F);
            btnSil.Margin = new Padding(0, 0, 8, 0);
            btnSil.Click += BtnKilerSil_Click;

            var btnTarifeGec = ButonOlustur("Kilerimle Tarif Üret", 155, 36, RenkOkyanusMavi, Color.White, 9F);
            btnTarifeGec.Click += (s, e) => SayfaAc("tarif");

            flowSagButonlar.Controls.AddRange(new Control[] { btnGuncelle, btnSil, btnTarifeGec });
            pnlSagAlt.Controls.Add(lblKilerOzet);
            pnlSagAlt.Controls.Add(flowSagButonlar);

            pnlSag.Controls.Add(dgvKiler);
            pnlSag.Controls.Add(lblSagBaslik);
            pnlSag.Controls.Add(pnlSagAlt);

            tbl.Controls.Add(pnlSol, 0, 0);
            tbl.Controls.Add(pnlSag, 1, 0);
            sayfa.Controls.Add(tbl);
            return sayfa;
        }

        // =========================================================================
        // SAYFA 4: ALIŞVERİŞ LİSTESİ
        // =========================================================================
        private Panel AlisverisSayfasiniOlustur()
        {
            var sayfa = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            var pnlKart = new Panel { Dock = DockStyle.Fill, BackColor = RenkKart, Padding = new Padding(22) };

            var lblBaslik = new LabelControl
            {
                Text = "Eksik Stok & Alışveriş Listesi",
                Dock = DockStyle.Top,
                Height = 32,
                UseMnemonic = false
            };
            lblBaslik.Appearance.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
            lblBaslik.Appearance.ForeColor = RenkMetinKoyu;

            var pnlEkleBar = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 6, 0, 6), BackColor = RenkKart };
            txtAlisverisEkle = new TextEdit { Dock = DockStyle.Fill };
            txtAlisverisEkle.Properties.NullValuePrompt = "Alınacak malzeme yazın (Örn: 500g Tereyağı, 1L Süt)...";
            txtAlisverisEkle.Properties.NullValuePromptShowForEmptyValue = true;

            var btnEkle = ButonOlustur("Listeye Ekle", 140, 34, RenkSafirMavi, Color.White, 9.2F);
            btnEkle.Dock = DockStyle.Right;
            btnEkle.Click += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(txtAlisverisEkle.Text))
                {
                    chkAlisverisListesi.Items.Add(txtAlisverisEkle.Text.Trim(), false);
                    txtAlisverisEkle.Text = string.Empty;
                }
            };

            pnlEkleBar.Controls.Add(txtAlisverisEkle);
            pnlEkleBar.Controls.Add(btnEkle);

            chkAlisverisListesi = new CheckedListBoxControl
            {
                Dock = DockStyle.Fill,
                CheckOnClick = true,
                ItemHeight = 32
            };
            chkAlisverisListesi.Appearance.Font = new Font("Segoe UI", 10F);

            var pnlAlt = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(0, 8, 0, 0), BackColor = RenkKart };
            var btnTemizle = ButonOlustur("Alınanları (İşaretlileri) Temizle", 235, 36, RenkKraliyetLacivert, Color.White, 9.2F);
            btnTemizle.Click += (s, e) =>
            {
                for (int i = chkAlisverisListesi.Items.Count - 1; i >= 0; i--)
                {
                    if (chkAlisverisListesi.Items[i].CheckState == CheckState.Checked)
                        chkAlisverisListesi.Items.RemoveAt(i);
                }
            };
            pnlAlt.Controls.Add(btnTemizle);

            pnlKart.Controls.Add(chkAlisverisListesi);
            pnlKart.Controls.Add(pnlEkleBar);
            pnlKart.Controls.Add(lblBaslik);
            pnlKart.Controls.Add(pnlAlt);
            sayfa.Controls.Add(pnlKart);
            return sayfa;
        }

        // =========================================================================
        // SAYFA GEÇİŞLERİ VE DİNAMİK MAVİ TEMA YÖNETİMİ
        // =========================================================================
        private void SayfaAc(string sayfa)
        {
            if (sayfa == "maliyet") { MaliyetAnalizAc(); return; }
            if (sayfa == "takvim") { MenuTakvimAc(); return; }
            if (sayfa == "pdf") { AktifTarifiPdfOlarakIndir(); return; }

            _aktifSayfa = sayfa;

            pnlSayfaGenelBakis.Visible = sayfa == "genel";
            pnlSayfaTarif.Visible = sayfa == "tarif";
            pnlSayfaDefter.Visible = sayfa == "defter";
            pnlSayfaKiler.Visible = sayfa == "kiler";
            pnlSayfaAlisveris.Visible = sayfa == "alisveris";

            foreach (var kv in _menuButonlari)
            {
                bool aktif = kv.Key == sayfa;
                kv.Value.Appearance.BackColor = aktif ? RenkKoyuLacivert : RenkGeceLacivert;
                kv.Value.Appearance.ForeColor = aktif ? Color.White : Color.FromArgb(203, 213, 225);
            }

            switch (sayfa)
            {
                case "genel":
                    lblSayfaBaslik.Text = "Genel Bakış";
                    lblSayfaAltBaslik.Text = "Mutfak stoklarınız, kayıtlı reçeteleriniz ve üyelik durumunuzun özeti.";
                    pnlIcerikKapsayici.BackColor = RenkZeminAnaSayfa;
                    pnlSayfaGenelBakis.BringToFront();
                    GenelBakisGuncelle();
                    break;

                case "tarif":
                    lblSayfaBaslik.Text = "AI Tarif Üret";
                    lblSayfaAltBaslik.Text = "Kişisel kilerinden veya kategorili katalogdan malzemelerini seç, şef reçeteni oluştur.";
                    pnlSayfaTarif.BringToFront();
                    ModTemasiniUygula();
                    TarifKategoriListesiniDoldur();
                    HizliMalzemeleriYenile();
                    break;

                case "defter":
                    lblSayfaBaslik.Text = "Reçete Defterim";
                    lblSayfaAltBaslik.Text = "Kaydettiğiniz şef reçetelerini, 1 porsiyon kalorilerini ve toplam fiyatlarını inceleyin.";
                    pnlIcerikKapsayici.BackColor = RenkZeminVarsayilan;
                    pnlSayfaDefter.BringToFront();
                    KayitliTarifleriYukle();
                    break;

                case "kiler":
                    lblSayfaBaslik.Text = "Katalog & Kilerim";
                    lblSayfaAltBaslik.Text = "Soldan kategorisine göre katalogdan seçin veya elle ürün ekleyin, sağdan kiler stoklarınızı yönetin.";
                    pnlIcerikKapsayici.BackColor = RenkZeminVarsayilan;
                    pnlSayfaKiler.BringToFront();
                    KilerKategorileriniDoldur();
                    KileriYenile();
                    break;

                case "alisveris":
                    lblSayfaBaslik.Text = "Alışveriş Listesi";
                    lblSayfaAltBaslik.Text = "Eksik mutfak malzemelerinizi not alın ve tamamlananları işaretleyin.";
                    pnlIcerikKapsayici.BackColor = RenkZeminVarsayilan;
                    pnlSayfaAlisveris.BringToFront();
                    break;
            }
        }

        private void ModDegistir(bool tatli)
        {
            _tatliModu = tatli;
            ModTemasiniUygula();

            if (_katalogKaynakModu && tatli)
            {
                string tatliKat = _katalogKategorileri.FirstOrDefault(k =>
                    k.Contains("Tatlı", StringComparison.OrdinalIgnoreCase) ||
                    k.Contains("Meyve", StringComparison.OrdinalIgnoreCase)) ?? "Tüm Kategoriler";
                cmbTarifKategori.Text = tatliKat;
            }

            HizliMalzemeleriYenile();
        }

        private void ModTemasiniUygula()
        {
            if (!_tatliModu)
            {
                btnModTuzlu.Appearance.BackColor = RenkKraliyetLacivert;
                btnModTuzlu.Appearance.ForeColor = Color.White;

                btnModTatli.Appearance.BackColor = RenkPasifButon;
                btnModTatli.Appearance.ForeColor = RenkMetinKoyu;

                btnTarifUret.Appearance.BackColor = RenkKraliyetLacivert;
                pnlKaloriBanner.BackColor = Color.FromArgb(232, 241, 253);
                lblKaloriBanner.Appearance.ForeColor = RenkKraliyetLacivert;

                if (_aktifSayfa == "tarif")
                    pnlIcerikKapsayici.BackColor = RenkZeminTuzlu;
            }
            else
            {
                btnModTatli.Appearance.BackColor = RenkOkyanusMavi;
                btnModTatli.Appearance.ForeColor = Color.White;

                btnModTuzlu.Appearance.BackColor = RenkPasifButon;
                btnModTuzlu.Appearance.ForeColor = RenkMetinKoyu;

                btnTarifUret.Appearance.BackColor = RenkKoyuGokMavi;
                pnlKaloriBanner.BackColor = Color.FromArgb(214, 238, 253);
                lblKaloriBanner.Appearance.ForeColor = RenkKoyuGokMavi;

                if (_aktifSayfa == "tarif")
                    pnlIcerikKapsayici.BackColor = RenkZeminTatli;
            }
        }

        private void KaynakDegistir(bool katalog)
        {
            _katalogKaynakModu = katalog;

            btnKaynakKiler.Appearance.BackColor = !katalog ? RenkBuzMaviAcik : RenkPasifButon;
            btnKaynakKiler.Appearance.ForeColor = !katalog ? RenkKraliyetLacivert : RenkMetinKoyu;

            btnKaynakKatalog.Appearance.BackColor = katalog ? RenkBuzMaviAcik : RenkPasifButon;
            btnKaynakKatalog.Appearance.ForeColor = katalog ? RenkKraliyetLacivert : RenkMetinKoyu;

            TarifKategoriListesiniDoldur();
            HizliMalzemeleriYenile();
        }

        private void TarifKategoriListesiniDoldur()
        {
            if (_katalogKategorileri.Count == 0)
                _katalogKategorileri = _kilerManager.KatalogKategorileriniGetir();

            cmbTarifKategori.Properties.Items.Clear();
            cmbTarifKategori.Properties.Items.Add("Tüm Kategoriler");

            if (_katalogKaynakModu)
            {
                foreach (var kat in _katalogKategorileri)
                    cmbTarifKategori.Properties.Items.Add(kat);

                cmbTarifKategori.SelectedIndex = _katalogKategorileri.Count > 0 ? 1 : 0;
            }
            else
            {
                var kilerKatlar = _kilerListesi
                    .Select(k => k.Kategori)
                    .Where(k => !string.IsNullOrWhiteSpace(k))
                    .Distinct()
                    .OrderBy(k => k)
                    .ToList();

                foreach (var kat in kilerKatlar)
                    cmbTarifKategori.Properties.Items.Add(kat);

                cmbTarifKategori.SelectedIndex = 0;
            }
        }

        // =========================================================================
        // MALZEME SEÇİM VE ETİKET (CHIP) YÖNETİMİ
        // =========================================================================
        private void HizliMalzemeleriYenile()
        {
            flowHizliMalzemeler.SuspendLayout();
            flowHizliMalzemeler.Controls.Clear();

            string seciliKat = cmbTarifKategori.Text;
            string aranan = txtTarifMalzemeAra.Text.Trim();

            var gosterilecekOgeler = new List<(string SafAd, string EtiketMetni)>();

            if (!_katalogKaynakModu)
            {
                if (_kilerListesi.Count == 0)
                {
                    try { _kilerListesi = _kilerManager.KullaniciKileriniGetir(); } catch { }
                }

                var filtreliKiler = _kilerListesi.AsEnumerable();
                if (!string.IsNullOrWhiteSpace(seciliKat) && seciliKat != "Tüm Kategoriler")
                    filtreliKiler = filtreliKiler.Where(k => k.Kategori.Equals(seciliKat, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(aranan))
                    filtreliKiler = filtreliKiler.Where(k => k.UrunAdi.Contains(aranan, StringComparison.OrdinalIgnoreCase));

                foreach (var k in filtreliKiler)
                {
                    gosterilecekOgeler.Add((k.UrunAdi, $"{k.UrunAdi} ({k.Miktar:0.##} {k.Birim})"));
                }
            }
            else
            {
                var katalogUrunler = _kilerManager.KatalogUrunleriniGetir(seciliKat, aranan);
                foreach (var u in katalogUrunler)
                {
                    gosterilecekOgeler.Add((u.Ad, u.Ad));
                }
            }

            foreach (var oge in gosterilecekOgeler)
            {
                bool seciliMi = _seciliMalzemeler.Contains(oge.SafAd, StringComparer.OrdinalIgnoreCase);
                string metin = seciliMi ? oge.EtiketMetni : $"+ {oge.EtiketMetni}";
                var btnChip = ButonOlustur(
                    metin,
                    TextRenderer.MeasureText(metin, new Font("Segoe UI", 9F, FontStyle.Bold)).Width + 22,
                    31,
                    seciliMi ? (_tatliModu ? RenkOkyanusMavi : RenkKraliyetLacivert) : RenkPasifButon,
                    seciliMi ? Color.White : RenkMetinKoyu,
                    9F);
                btnChip.Margin = new Padding(0, 0, 7, 7);
                btnChip.Click += (s, e) => MalzemeSecimDegistir(oge.SafAd);
                flowHizliMalzemeler.Controls.Add(btnChip);
            }

            flowHizliMalzemeler.ResumeLayout();
        }

        private void MalzemeSecimDegistir(string malzeme)
        {
            var mevcut = _seciliMalzemeler.FirstOrDefault(x => x.Equals(malzeme, StringComparison.OrdinalIgnoreCase));
            if (mevcut != null)
                _seciliMalzemeler.Remove(mevcut);
            else
                _seciliMalzemeler.Add(malzeme);

            SeciliMalzemeEtiketleriniCiz();
            HizliMalzemeleriYenile();
        }

        private void SeciliMalzemeEtiketleriniCiz()
        {
            flowSeciliMalzemeler.SuspendLayout();
            flowSeciliMalzemeler.Controls.Clear();

            foreach (var item in _seciliMalzemeler.ToList())
            {
                var btnSecili = ButonOlustur(
                    $"{item}  x",
                    TextRenderer.MeasureText($"{item}  x", new Font("Segoe UI", 8.8F, FontStyle.Bold)).Width + 20,
                    26,
                    _tatliModu ? RenkGokMaviAcik : RenkBuzMaviAcik,
                    _tatliModu ? RenkKoyuGokMavi : RenkKraliyetLacivert,
                    8.8F);
                btnSecili.Margin = new Padding(0, 0, 6, 4);
                btnSecili.Click += (s, e) => MalzemeSecimDegistir(item);
                flowSeciliMalzemeler.Controls.Add(btnSecili);
            }

            flowSeciliMalzemeler.ResumeLayout();
        }

        // =========================================================================
        // TARİF ÜRETİMİ, TARİF KALORİ & FİYAT HESABI VE KAYDETME
        // =========================================================================
        private async void BtnTarifUret_Click(object? sender, EventArgs e)
        {
            if (!AktifOturum.TarifUretmeHakkiVarMi)
            {
                XtraMessageBox.Show("Günlük tarif üretim limitiniz doldu. Sınırsız üretim için giriş yapın veya Premium Üye olun.",
                    "Kota Doldu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var tumMalzemeler = new List<string>(_seciliMalzemeler);
            if (!string.IsNullOrWhiteSpace(txtEkstraMalzeme.Text))
            {
                var ekstralar = txtEkstraMalzeme.Text
                    .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim())
                    .Where(x => !string.IsNullOrWhiteSpace(x));
                tumMalzemeler.AddRange(ekstralar);
            }

            if (!tumMalzemeler.Any())
            {
                XtraMessageBox.Show("Lütfen sol panelden en az bir malzeme seçin veya elle yazın.",
                    "Malzeme Gerekli", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnTarifUret.Enabled = false;
            btnTarifUret.Text = "Tarif Hazırlanıyor...";

            try
            {
                int porsiyon = Convert.ToInt32(nudPorsiyon.Value);
                string diyet = cmbDiyet.Text;

                var gonderilecekler = new List<string>(tumMalzemeler);
                if (!string.IsNullOrWhiteSpace(diyet) && diyet != "Standart")
                    gonderilecekler.Insert(0, $"DİYET VE BESLENME MODU: {diyet}");
                if (_tatliModu)
                    gonderilecekler.Insert(0, "İSTENEN REÇETE TÜRÜ: TATLI / PASTACILIK");

                var tarif = await _aiService.EldekiMalzemelerdenTarifUretAsync(
                    gonderilecekler,
                    new List<string>(),
                    porsiyon);

                if (tarif != null)
                {
                    AktifOturum.TarifHakkiKullan();
                    UyelikDurumunuGuncelle();

                    _sonTarifAdi = MetinTemizle(tarif.TarifAdi);
                    _sonTarifSureDk = tarif.HazirlanmaSuresiDk;
                    _sonTarifAdimlari = tarif.HazirlanisAdimlari.Select(MetinTemizle).ToList();
                    _sefSohbetGecmisi.Clear();

                    // TARİFİN 1 PORSİYON KALORİSİNİ VE TOPLAM FİYATINI HESAPLA
                    _sonTarifAnalizi = _analizManager.TarifMaliyetVeKaloriHesapla(
                        _sonTarifAdi,
                        porsiyon,
                        _sonTarifSureDk,
                        _sonTarifAdimlari,
                        tumMalzemeler);

                    lblTarifBaslik.Text = _sonTarifAdi;
                    lblTarifAltBilgi.Text = $"{porsiyon} Kişilik  |  Süre: {tarif.HazirlanmaSuresiDk} Dk  |  Tür: {(_tatliModu ? "Tatlı & Pastacılık" : "Tuzlu Yemek")} ({diyet})";

                    lblKaloriBanner.Text =
                        $"1 Porsiyon Kalori: {_sonTarifAnalizi.BirPorsiyonKalori:N0} kcal  |  " +
                        $"Toplam Kalori: {_sonTarifAnalizi.ToplamKalori:N0} kcal  |  " +
                        $"1 Porsiyon Maliyet: {_sonTarifAnalizi.BirPorsiyonFiyat:N2} ₺  |  " +
                        $"Toplam Fiyat: {_sonTarifAnalizi.ToplamFiyat:N2} ₺";

                    var sb = new StringBuilder();
                    sb.AppendLine("KULLANILAN MALZEMELER:");
                    sb.AppendLine(string.Join(", ", tumMalzemeler));
                    sb.AppendLine();
                    sb.AppendLine("HAZIRLANIŞ ADIMLARI:");
                    for (int i = 0; i < _sonTarifAdimlari.Count; i++)
                    {
                        sb.AppendLine($"{i + 1}. {_sonTarifAdimlari[i]}");
                        sb.AppendLine();
                    }

                    _sonTarifIcerigi = sb.ToString();
                    rtbTarifSonuc.Text = _sonTarifIcerigi;
                    rtbSefSohbet.Text = $"Aktif Tarif: {_sonTarifAdi} — Sorularınızı aşağıdan sorabilirsiniz.";
                }
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Tarif oluşturulurken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnTarifUret.Enabled = true;
                btnTarifUret.Text = "Yapay Zeka ile Tarif Üret";
            }
        }

        private void BtnDeftereKaydet_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_sonTarifAdi) || !_sonTarifAdimlari.Any())
            {
                XtraMessageBox.Show("Kaydetmek için önce bir tarif oluşturun.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                _analizManager.AiTarifiniVeritabaninaKaydet(
                    _sonTarifAdi,
                    Convert.ToInt32(nudPorsiyon.Value),
                    _sonTarifSureDk,
                    _sonTarifAdimlari);

                XtraMessageBox.Show($"'{_sonTarifAdi}' başarıyla Reçete Defterinize kaydedildi.",
                    "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnSefeSor_Click(object? sender, EventArgs e)
        {
            if (!AktifOturum.SefeSoruSorabilirMi)
            {
                XtraMessageBox.Show("Şefe soru sormak için giriş yapmalı veya Premium Üye olmalısınız.",
                    "Üyelik Gerekli", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(_sonTarifAdi))
            {
                XtraMessageBox.Show("Önce bir tarif oluşturun.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string soru = txtSefSoru.Text.Trim();
            if (string.IsNullOrWhiteSpace(soru)) return;

            txtSefSoru.Text = string.Empty;
            btnSefeSor.Enabled = false;
            rtbSefSohbet.Text += $"\r\nSiz: {soru}\r\nYanıt hazırlanıyor...";

            try
            {
                string yanit = await _aiService.TarifHakkindaSoruSorAsync(
                    _sonTarifAdi,
                    _sonTarifIcerigi,
                    _seciliMalzemeler,
                    _sefSohbetGecmisi,
                    soru);

                AktifOturum.SoruHakkiKullan();
                string temizYanit = MetinTemizle(yanit);
                _sefSohbetGecmisi.Add(("Kullanıcı", soru));
                _sefSohbetGecmisi.Add(("Şef", temizYanit));
                rtbSefSohbet.Text = rtbSefSohbet.Text.Replace("Yanıt hazırlanıyor...", $"Şef: {temizYanit}");
            }
            catch (Exception ex)
            {
                rtbSefSohbet.Text = rtbSefSohbet.Text.Replace("Yanıt hazırlanıyor...", "Yanıt alınamadı.");
                XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnSefeSor.Enabled = true;
            }
        }

        // =========================================================================
        // REÇETE DEFTERİM YÜKLEME & TARİF KALORİ/FİYAT GÖSTERİMİ
        // =========================================================================
        private void KayitliTarifleriYukle()
        {
            try
            {
                _kayitliTarifler = _analizManager.KayitliTarifleriGetir();
                lstDefterTarifler.Items.Clear();
                foreach (var t in _kayitliTarifler)
                {
                    lstDefterTarifler.Items.Add($"{MetinTemizle(t.Ad)} ({t.PorsiyonSayisi} Kişilik | {t.HazirlanmaSuresiDk} Dk)");
                }
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DefterTarifiGoster()
        {
            int idx = lstDefterTarifler.SelectedIndex;
            if (idx < 0 || idx >= _kayitliTarifler.Count) return;

            var tarif = _kayitliTarifler[idx];
            string temizBaslik = MetinTemizle(tarif.Ad);
            List<string> adimlar = HamAdimlariCozumle(tarif.HazirlanisAdimlari);

            _sonTarifAdi = temizBaslik;
            _sonTarifSureDk = tarif.HazirlanmaSuresiDk;
            _sonTarifAdimlari = adimlar;

            _sonTarifAnalizi = _analizManager.TarifMaliyetVeKaloriHesapla(
                temizBaslik,
                tarif.PorsiyonSayisi,
                tarif.HazirlanmaSuresiDk,
                adimlar,
                null,
                tarif.Id);

            lblDefterSeciliBaslik.Text = $"{temizBaslik}  ({tarif.PorsiyonSayisi} Kişilik | {tarif.HazirlanmaSuresiDk} Dk)";
            lblDefterKaloriFiyatBanner.Text =
                $"1 Porsiyon Kalori: {_sonTarifAnalizi.BirPorsiyonKalori:N0} kcal  |  " +
                $"Toplam Kalori: {_sonTarifAnalizi.ToplamKalori:N0} kcal  |  " +
                $"1 Porsiyon Fiyat: {_sonTarifAnalizi.BirPorsiyonFiyat:N2} ₺  |  " +
                $"Toplam Fiyat: {_sonTarifAnalizi.ToplamFiyat:N2} ₺";

            var sb = new StringBuilder();
            for (int i = 0; i < adimlar.Count; i++)
            {
                sb.AppendLine($"{i + 1}. {adimlar[i]}");
                sb.AppendLine();
            }

            _sonTarifIcerigi = sb.ToString();
            rtbDefterDetay.Text = _sonTarifIcerigi;
        }

        private static List<string> HamAdimlariCozumle(string? hamVeri)
        {
            var sonuc = new List<string>();
            if (string.IsNullOrWhiteSpace(hamVeri))
                return sonuc;

            string duzenli = MetinTemizle(hamVeri.Trim());

            try
            {
                var liste = JsonSerializer.Deserialize<List<string>>(duzenli);
                if (liste != null && liste.Count > 0)
                {
                    return liste.Select(MetinTemizle).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
                }
            }
            catch { }

            string kirpilmis = duzenli.Trim('[', ']', '"', ' ');
            var parcalar = kirpilmis.Split(new[] { "\",\"", "\", \"" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parcalar)
            {
                string temiz = MetinTemizle(p.Trim('"', ' '));
                if (!string.IsNullOrWhiteSpace(temiz))
                    sonuc.Add(temiz);
            }

            return sonuc;
        }

        private static string MetinTemizle(string? metin)
        {
            if (string.IsNullOrWhiteSpace(metin))
                return string.Empty;

            string s = metin
                .Replace("\\u00131", "ı").Replace("\u00131", "ı")
                .Replace("\\u00130", "İ").Replace("\u00130", "İ")
                .Replace("\\u0015F", "ş").Replace("\u0015F", "ş")
                .Replace("\\u0015E", "Ş").Replace("\u0015E", "Ş")
                .Replace("\\u0011F", "ğ").Replace("\u0011F", "ğ")
                .Replace("\\u0011E", "Ğ").Replace("\u0011E", "Ğ");

            s = Regex.Replace(s, @"\\u([0-9A-Fa-f]{4})", m =>
            {
                if (int.TryParse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                    return ((char)code).ToString();
                return m.Value;
            });

            return s.Replace("\\n", Environment.NewLine).Replace("\\\"", "\"").Trim();
        }

        // =========================================================================
        // KATALOG & KİLERİM YÖNETİMİ
        // =========================================================================
        private void FrmAiMutfakAsistani_Load(object? sender, EventArgs e)
        {
            _katalogKategorileri = _kilerManager.KatalogKategorileriniGetir();
            KilerKategorileriniDoldur();
            TarifKategoriListesiniDoldur();
            KileriYenile();
            HizliMalzemeleriYenile();
            GenelBakisGuncelle();
        }

        private void KilerKategorileriniDoldur()
        {
            if (_katalogKategorileri.Count == 0)
                _katalogKategorileri = _kilerManager.KatalogKategorileriniGetir();

            cmbKilerKatalogKategori.Properties.Items.Clear();
            cmbKilerKatalogKategori.Properties.Items.Add("Tüm Kategoriler");
            foreach (var kat in _katalogKategorileri)
                cmbKilerKatalogKategori.Properties.Items.Add(kat);

            cmbKilerKatalogKategori.SelectedIndex = _katalogKategorileri.Count > 0 ? 1 : 0;
            KilerKatalogListesiniYenile();
        }

        private void KilerKatalogListesiniYenile()
        {
            string seciliKat = cmbKilerKatalogKategori.Text;
            string aranan = txtKilerKatalogAra.Text.Trim();

            _kilerKatalogUrunleri = _kilerManager.KatalogUrunleriniGetir(seciliKat, aranan);
            lstKilerKatalogUrunler.Items.Clear();

            foreach (var u in _kilerKatalogUrunleri)
            {
                var kilerdeki = _kilerListesi.FirstOrDefault(k => k.UrunAdi.Equals(u.Ad, StringComparison.OrdinalIgnoreCase));
                string etiket = kilerdeki != null
                    ? $"{u.Ad}   [Kilerinizde: {kilerdeki.Miktar:0.##} {kilerdeki.Birim}]"
                    : u.Ad;
                lstKilerKatalogUrunler.Items.Add(etiket);
            }
        }

        private void GenelBakisGuncelle()
        {
            try
            {
                _kilerListesi = _kilerManager.KullaniciKileriniGetir();
                _kayitliTarifler = _analizManager.KayitliTarifleriGetir();

                int sktYaklasan = _kilerListesi.Count(k =>
                    k.SonKullanmaTarihi.HasValue &&
                    (k.SonKullanmaTarihi.Value.Date - DateTime.Today).Days <= 5);

                lblOzetKilerSayi.Text = $"{_kilerListesi.Count} Ürün";
                lblOzetTarifSayi.Text = $"{_kayitliTarifler.Count} Tarif";
                lblOzetSktSayi.Text = $"{sktYaklasan} Ürün";
                lblOzetUyelik.Text = AktifOturum.RozetMetni;
            }
            catch { }
        }

        private void KileriYenile()
        {
            try
            {
                _kilerListesi = _kilerManager.KullaniciKileriniGetir();
                dgvKiler.DataSource = null;
                dgvKiler.DataSource = _kilerListesi.Select(k => new
                {
                    k.Id,
                    UrunAdi = k.UrunAdi,
                    Kategori = k.Kategori,
                    AdetMiktar = $"{k.Miktar:0.##} {k.Birim}",
                    SonKullanmaTarihi = k.SonKullanmaTarihi?.ToString("dd.MM.yyyy") ?? "Belirtilmedi",
                    Durum = !k.SonKullanmaTarihi.HasValue ? "Normal"
                        : k.SonKullanmaTarihi.Value.Date < DateTime.Today ? "SKT Geçmiş"
                        : (k.SonKullanmaTarihi.Value.Date - DateTime.Today).Days <= 5 ? "Yaklaşıyor"
                        : "Taze"
                }).ToList();

                if (dgvKiler.Columns["Id"] != null) dgvKiler.Columns["Id"].Visible = false;
                if (dgvKiler.Columns["UrunAdi"] != null) dgvKiler.Columns["UrunAdi"].HeaderText = "Ürün Adı";
                if (dgvKiler.Columns["Kategori"] != null) dgvKiler.Columns["Kategori"].HeaderText = "Kategori";
                if (dgvKiler.Columns["AdetMiktar"] != null) dgvKiler.Columns["AdetMiktar"].HeaderText = "Elimdeki Adet / Miktar";
                if (dgvKiler.Columns["SonKullanmaTarihi"] != null) dgvKiler.Columns["SonKullanmaTarihi"].HeaderText = "Son Kullanma Tarihi";
                if (dgvKiler.Columns["Durum"] != null) dgvKiler.Columns["Durum"].HeaderText = "Durum";

                lblKilerOzet.Text = $"Kilerinizde toplam {_kilerListesi.Count} çeşit ürün kayıtlı.";
                KilerKatalogListesiniYenile();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Kiler listesi yüklenirken hata oluştu: {ex.Message}",
                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvKiler_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvKiler.CurrentRow == null || dgvKiler.CurrentRow.Index < 0 || dgvKiler.CurrentRow.Index >= _kilerListesi.Count)
                return;

            var secili = _kilerListesi[dgvKiler.CurrentRow.Index];
            txtKilerUrunAdi.Text = secili.UrunAdi;
            nudKilerMiktar.Value = secili.Miktar > 0 ? secili.Miktar : 1;
            cmbKilerBirim.Text = secili.Birim;
            dtKilerSkt.EditValue = secili.SonKullanmaTarihi;
        }

        private void BtnKilerEkle_Click(object? sender, EventArgs e)
        {
            try
            {
                DateTime? skt = dtKilerSkt.EditValue is DateTime dt ? dt.Date : null;
                _kilerManager.UrunEkle(
                    txtKilerUrunAdi.Text,
                    cmbKilerKatalogKategori.Text,
                    nudKilerMiktar.Value,
                    cmbKilerBirim.Text,
                    skt);

                txtKilerUrunAdi.Text = string.Empty;
                dtKilerSkt.EditValue = null;
                KileriYenile();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnKilerGuncelle_Click(object? sender, EventArgs e)
        {
            if (dgvKiler.CurrentRow == null || dgvKiler.CurrentRow.Index < 0 || dgvKiler.CurrentRow.Index >= _kilerListesi.Count)
            {
                XtraMessageBox.Show("Lütfen sağdaki tablodan güncellemek istediğiniz ürünü seçin.",
                    "Seçim Gerekli", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                var secili = _kilerListesi[dgvKiler.CurrentRow.Index];
                DateTime? yeniSkt = dtKilerSkt.EditValue is DateTime dt ? dt.Date : null;
                _kilerManager.UrunGuncelle(secili.Id, nudKilerMiktar.Value, cmbKilerBirim.Text, yeniSkt);
                KileriYenile();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnKilerSil_Click(object? sender, EventArgs e)
        {
            if (dgvKiler.CurrentRow == null || dgvKiler.CurrentRow.Index < 0 || dgvKiler.CurrentRow.Index >= _kilerListesi.Count)
            {
                XtraMessageBox.Show("Lütfen sağdaki tablodan silmek istediğiniz ürünü seçin.",
                    "Seçim Gerekli", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var secili = _kilerListesi[dgvKiler.CurrentRow.Index];
            var onay = XtraMessageBox.Show($"'{secili.UrunAdi}' ürününü kişisel kilerinizden silmek istiyor musunuz?",
                "Ürün Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (onay != DialogResult.Yes)
                return;

            try
            {
                _kilerManager.UrunSil(secili.Id);
                KileriYenile();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =========================================================================
        // ÜYELİK YÖNETİMİ & PROFESYONEL ARAÇLAR
        // =========================================================================
        private void UyelikDurumunuGuncelle()
        {
            lblSolKullaniciAdi.Text = AktifOturum.GosterimAdi.ToLowerInvariant();
            lblSolUyelikDurumu.Text = AktifOturum.RozetMetni;

            btnUyelikRozet.Text = AktifOturum.RozetMetni;
            btnUyelikRozet.Appearance.BackColor = RenkBuzMaviAcik;
            btnUyelikRozet.Appearance.ForeColor = RenkKraliyetLacivert;

            btnPremiumDurum.Text = AktifOturum.PremiumMu ? "Premium Aktif" : "Premium Üye Ol";
            btnPremiumDurum.Appearance.BackColor = AktifOturum.PremiumMu ? RenkSafirMavi : RenkKraliyetLacivert;
        }

        private bool PremiumYetkiKontrolEt(string ozellikAdi)
        {
            if (AktifOturum.PremiumMu)
                return true;

            var sonuc = XtraMessageBox.Show(
                $"'{ozellikAdi}' özelliği yalnızca Premium Üyelere özeldir.\n\n" +
                "Hemen Premium Üye olarak tüm profesyonel araçların kilidini açmak ister misiniz?",
                "Premium Üyelik Gerekli",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (sonuc == DialogResult.Yes)
                PremiumPenceresiAc();

            return AktifOturum.PremiumMu;
        }

        private void PremiumPenceresiAc()
        {
            using var frm = new FrmPremiumYukselt();
            frm.ShowDialog(this);

            if (frm.GirisEkraninaYonlendir)
            {
                AktifOturum.CikisYap();
                Close();
                return;
            }

            if (frm.YukseltmeBasarili)
                UyelikDurumunuGuncelle();
        }

        private void MaliyetAnalizAc()
        {
            if (!PremiumYetkiKontrolEt("Tarif Bazlı Maliyet ve Kalori Analizi"))
                return;

            var malzemeler = _seciliMalzemeler.Any()
                ? new List<string>(_seciliMalzemeler)
                : _kilerListesi.Select(k => k.UrunAdi).ToList();

            using var frm = new FrmPremiumMaliyetAnaliz(malzemeler, Convert.ToInt32(nudPorsiyon.Value), _sonTarifAnalizi);
            frm.ShowDialog(this);
        }

        private void MenuTakvimAc()
        {
            if (!PremiumYetkiKontrolEt("Haftalık Menü Takvimi"))
                return;

            var malzemeler = _seciliMalzemeler.Any()
                ? new List<string>(_seciliMalzemeler)
                : _kilerListesi.Select(k => k.UrunAdi).ToList();

            using var frm = new FrmPremiumMenuTakvim(
                _sonTarifAdi,
                malzemeler,
                _sonTarifAdimlari,
                Convert.ToInt32(nudPorsiyon.Value),
                _sonTarifSureDk);
            frm.ShowDialog(this);
        }

        private void AktifTarifiPdfOlarakIndir()
        {
            if (!PremiumYetkiKontrolEt("PDF Reçete Kartı"))
                return;

            if (string.IsNullOrWhiteSpace(_sonTarifAdi) || !_sonTarifAdimlari.Any())
            {
                XtraMessageBox.Show("PDF oluşturmak için önce bir tarif üretin veya Reçete Defterinizden bir tarif seçin.",
                    "Tarif Seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Filter = "PDF Dosyası (*.pdf)|*.pdf",
                FileName = $"{_sonTarifAdi.Replace(' ', '_')}_Recete_Karti.pdf"
            };

            if (sfd.ShowDialog() != DialogResult.OK)
                return;

            int porsiyon = Convert.ToInt32(nudPorsiyon.Value);
            var malzemeler = _seciliMalzemeler.Any()
                ? new List<string>(_seciliMalzemeler)
                : _kilerListesi.Select(k => k.UrunAdi).ToList();

            var maliyet = _analizManager.MalzemeListesiAnalizEt(malzemeler, porsiyon);
            using var rapor = new XtraReportReceteKarti(
                _sonTarifAdi,
                AktifOturum.GosterimAdi,
                porsiyon,
                _sonTarifSureDk,
                malzemeler,
                _sonTarifAdimlari,
                maliyet);

            rapor.ExportToPdf(sfd.FileName);
            if (File.Exists(sfd.FileName))
                Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
        }

        // =========================================================================
        // YARDIMCI ARAYÜZ OLUŞTURUCULAR
        // =========================================================================
        private LabelControl MenuGrupBasligiOlustur(string baslik)
        {
            var lbl = new LabelControl
            {
                Text = baslik,
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(220, 28),
                Margin = new Padding(8, 12, 0, 2),
                UseMnemonic = false
            };
            lbl.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lbl.Appearance.ForeColor = Color.FromArgb(125, 211, 252);
            lbl.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;
            return lbl;
        }

        private SimpleButton MenuButonuOlustur(string anahtar, string metin)
        {
            var btn = new SimpleButton
            {
                Text = "   " + metin,
                Size = new Size(222, 38),
                Margin = new Padding(0, 2, 0, 2),
                Cursor = Cursors.Hand,
                AllowFocus = false
            };
            btn.LookAndFeel.UseDefaultLookAndFeel = false;
            btn.LookAndFeel.Style = LookAndFeelStyle.UltraFlat;
            btn.Appearance.BackColor = RenkGeceLacivert;
            btn.Appearance.ForeColor = Color.FromArgb(203, 213, 225);
            btn.Appearance.Font = new Font("Segoe UI", 9.8F, FontStyle.Bold);
            btn.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
            btn.Appearance.Options.UseTextOptions = true;
            btn.Click += (s, e) => SayfaAc(anahtar);

            _menuButonlari[anahtar] = btn;
            return btn;
        }

        private static Panel IstatistikKartiOlustur(string baslik, string deger, string altAciklama, Color kartRengi, out LabelControl lblDegerOut)
        {
            var pnl = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = kartRengi,
                Padding = new Padding(18, 14, 18, 14),
                Margin = new Padding(0, 0, 12, 0)
            };

            var lblUst = new LabelControl
            {
                Text = baslik,
                Dock = DockStyle.Top,
                Height = 20,
                UseMnemonic = false
            };
            lblUst.Appearance.Font = new Font("Segoe UI", 8.2F, FontStyle.Bold);
            lblUst.Appearance.ForeColor = Color.FromArgb(186, 230, 253);

            lblDegerOut = new LabelControl
            {
                Text = deger,
                Dock = DockStyle.Top,
                Height = 36,
                UseMnemonic = false
            };
            lblDegerOut.Appearance.Font = new Font("Segoe UI", 16.5F, FontStyle.Bold);
            lblDegerOut.Appearance.ForeColor = Color.White;

            var lblAlt = new LabelControl
            {
                Text = altAciklama,
                Dock = DockStyle.Bottom,
                Height = 20,
                UseMnemonic = false
            };
            lblAlt.Appearance.Font = new Font("Segoe UI", 8.8F);
            lblAlt.Appearance.ForeColor = Color.FromArgb(219, 234, 254);

            pnl.Controls.Add(lblAlt);
            pnl.Controls.Add(lblDegerOut);
            pnl.Controls.Add(lblUst);
            return pnl;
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