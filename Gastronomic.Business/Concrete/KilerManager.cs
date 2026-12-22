using System;
using System.Collections.Generic;
using System.Linq;
using Gastronomic.DataAccess.Context;
using Gastronomic.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace Gastronomic.Business.Concrete
{
    public class KatalogOgeDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Kategori { get; set; } = "Genel";
        public string VarsayilanBirim { get; set; } = "Gram";
    }

    public class KilerManager
    {
        private static readonly List<KullaniciKilerUrunu> _misafirKileri = new();
        private static int _misafirSayac = 1;
        private static bool _tabloKontrolEdildi;

        private static void TabloHazirla(GastronomicDbContext context)
        {
            if (_tabloKontrolEdildi) return;

            context.Database.ExecuteSqlRaw(@"
                CREATE TABLE IF NOT EXISTS kullanici_kileri (
                    id INT AUTO_INCREMENT PRIMARY KEY,
                    kullanici_id INT NOT NULL,
                    malzeme_id INT NULL,
                    urun_adi VARCHAR(150) NOT NULL,
                    kategori VARCHAR(100) NOT NULL DEFAULT 'Genel',
                    miktar DECIMAL(18,2) NOT NULL DEFAULT 0,
                    birim VARCHAR(30) NOT NULL DEFAULT 'Gram',
                    son_kullanma_tarihi DATE NULL,
                    eklenme_tarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                );");

            _tabloKontrolEdildi = true;
        }

        public List<KullaniciKilerUrunu> KullaniciKileriniGetir()
        {
            if (AktifOturum.MisafirMi || AktifOturum.MevcutKullanici == null)
            {
                return _misafirKileri.OrderBy(x => x.Kategori).ThenBy(x => x.UrunAdi).ToList();
            }

            int kullaniciId = AktifOturum.MevcutKullanici.Id;
            using var context = new GastronomicDbContext();
            TabloHazirla(context);

            return context.KullaniciKilerleri
                .Where(k => k.KullaniciId == kullaniciId)
                .OrderBy(k => k.Kategori)
                .ThenBy(k => k.UrunAdi)
                .ToList();
        }

        public List<string> KatalogKategorileriniGetir()
        {
            try
            {
                using var context = new GastronomicDbContext();
                var kategoriler = context.Malzemeler
                    .Select(m => m.Kategori)
                    .Where(k => !string.IsNullOrWhiteSpace(k))
                    .Distinct()
                    .OrderBy(k => k)
                    .ToList();

                if (kategoriler.Count > 0)
                    return kategoriler;
            }
            catch { }

            return new List<string>
            {
                "Et, Kümes Hayvanları & Şarküteri",
                "Deniz Ürünleri & Balıklar",
                "Sebzeler",
                "Taze Yeşillikler & Aromatik Otlar",
                "Meyveler & Narenciye",
                "Süt Ürünleri, Peynirler & Yumurta",
                "Bakliyat, Tahıllar, Unlar & Makarnalar",
                "Yağlar, Soslar, Sirkeler & Konserveler",
                "Kuruyemiş, Tohumlar, Tatlı & Pastacılık",
                "Baharatlar & Çeşniler"
            };
        }

        public List<KatalogOgeDto> KatalogUrunleriniGetir(string? kategori = null, string? arama = null)
        {
            try
            {
                using var context = new GastronomicDbContext();
                var sorgu = context.Malzemeler.AsQueryable();

                if (!string.IsNullOrWhiteSpace(kategori) &&
                    !kategori.Equals("Tüm Kategoriler", StringComparison.OrdinalIgnoreCase))
                {
                    sorgu = sorgu.Where(m => m.Kategori == kategori);
                }

                if (!string.IsNullOrWhiteSpace(arama))
                {
                    string aranan = arama.Trim().ToLower();
                    sorgu = sorgu.Where(m => m.Ad.ToLower().Contains(aranan));
                }

                return sorgu
                    .OrderBy(m => m.Ad)
                    .Select(m => new KatalogOgeDto
                    {
                        Id = m.Id,
                        Ad = m.Ad,
                        Kategori = string.IsNullOrWhiteSpace(m.Kategori) ? "Genel" : m.Kategori,
                        VarsayilanBirim = m.BirimTipi.ToString()
                    })
                    .ToList();
            }
            catch
            {
                return new List<KatalogOgeDto>();
            }
        }

        public List<string> KatalogUrunAdlariniGetir()
        {
            return KatalogUrunleriniGetir().Select(x => x.Ad).Distinct().ToList();
        }

        public void UrunEkle(string urunAdi, string kategori, decimal miktar, string birim, DateTime? skt)
        {
            if (string.IsNullOrWhiteSpace(urunAdi))
                throw new ArgumentException("Lütfen bir ürün adı seçin veya elle yazın.");

            if (miktar <= 0)
                throw new ArgumentException("Miktar / adet sıfırdan büyük olmalıdır.");

            string temizAd = urunAdi.Trim();
            string temizKategori = string.IsNullOrWhiteSpace(kategori) || kategori == "Tüm Kategoriler"
                ? "Genel"
                : kategori.Trim();
            string temizBirim = string.IsNullOrWhiteSpace(birim) ? "Adet" : birim.Trim();

            if (AktifOturum.MisafirMi || AktifOturum.MevcutKullanici == null)
            {
                var mevcutMisafir = _misafirKileri.FirstOrDefault(x =>
                    x.UrunAdi.Equals(temizAd, StringComparison.OrdinalIgnoreCase));

                if (mevcutMisafir != null)
                {
                    mevcutMisafir.Miktar += miktar;
                    mevcutMisafir.Birim = temizBirim;
                    if (!string.IsNullOrWhiteSpace(kategori) && kategori != "Tüm Kategoriler")
                        mevcutMisafir.Kategori = temizKategori;
                    mevcutMisafir.SonKullanmaTarihi = skt ?? mevcutMisafir.SonKullanmaTarihi;
                }
                else
                {
                    _misafirKileri.Add(new KullaniciKilerUrunu
                    {
                        Id = _misafirSayac++,
                        KullaniciId = 0,
                        UrunAdi = temizAd,
                        Kategori = temizKategori,
                        Miktar = miktar,
                        Birim = temizBirim,
                        SonKullanmaTarihi = skt,
                        EklenmeTarihi = DateTime.Now
                    });
                }
                return;
            }

            int kullaniciId = AktifOturum.MevcutKullanici.Id;
            using var context = new GastronomicDbContext();
            TabloHazirla(context);

            var katalogMalzeme = context.Malzemeler.FirstOrDefault(m =>
                m.Ad.ToLower() == temizAd.ToLower());

            if (katalogMalzeme != null && (temizKategori == "Genel" || string.IsNullOrWhiteSpace(temizKategori)))
                temizKategori = katalogMalzeme.Kategori;

            var mevcut = context.KullaniciKilerleri.FirstOrDefault(k =>
                k.KullaniciId == kullaniciId && k.UrunAdi.ToLower() == temizAd.ToLower());

            if (mevcut != null)
            {
                mevcut.Miktar += miktar;
                mevcut.Kategori = temizKategori;
                mevcut.Birim = temizBirim;
                if (skt.HasValue) mevcut.SonKullanmaTarihi = skt;
            }
            else
            {
                context.KullaniciKilerleri.Add(new KullaniciKilerUrunu
                {
                    KullaniciId = kullaniciId,
                    MalzemeId = katalogMalzeme?.Id,
                    UrunAdi = temizAd,
                    Kategori = temizKategori,
                    Miktar = miktar,
                    Birim = temizBirim,
                    SonKullanmaTarihi = skt,
                    EklenmeTarihi = DateTime.Now
                });
            }

            context.SaveChanges();
        }

        public void UrunGuncelle(int id, decimal yeniMiktar, string? yeniBirim, DateTime? yeniSkt)
        {
            if (yeniMiktar <= 0)
                throw new ArgumentException("Miktar / adet sıfırdan büyük olmalıdır. Ürünü çıkarmak için Sil butonunu kullanın.");

            if (AktifOturum.MisafirMi || AktifOturum.MevcutKullanici == null)
            {
                var item = _misafirKileri.FirstOrDefault(x => x.Id == id);
                if (item != null)
                {
                    item.Miktar = yeniMiktar;
                    if (!string.IsNullOrWhiteSpace(yeniBirim)) item.Birim = yeniBirim;
                    item.SonKullanmaTarihi = yeniSkt;
                }
                return;
            }

            using var context = new GastronomicDbContext();
            TabloHazirla(context);

            var kayit = context.KullaniciKilerleri.FirstOrDefault(k => k.Id == id);
            if (kayit == null)
                throw new Exception("Güncellenecek kiler ürünü bulunamadı.");

            kayit.Miktar = yeniMiktar;
            if (!string.IsNullOrWhiteSpace(yeniBirim)) kayit.Birim = yeniBirim;
            kayit.SonKullanmaTarihi = yeniSkt;
            context.SaveChanges();
        }

        public void UrunSil(int id)
        {
            if (AktifOturum.MisafirMi || AktifOturum.MevcutKullanici == null)
            {
                _misafirKileri.RemoveAll(x => x.Id == id);
                return;
            }

            using var context = new GastronomicDbContext();
            TabloHazirla(context);

            var kayit = context.KullaniciKilerleri.FirstOrDefault(k => k.Id == id);
            if (kayit != null)
            {
                context.KullaniciKilerleri.Remove(kayit);
                context.SaveChanges();
            }
        }
    }
}