using System;
using System.Collections.Generic;
using System.Linq;
using Gastronomic.DataAccess.Context;
using Gastronomic.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace Gastronomic.Business.Concrete
{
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
                return _misafirKileri.OrderBy(x => x.UrunAdi).ToList();
            }

            int kullaniciId = AktifOturum.MevcutKullanici.Id;
            using var context = new GastronomicDbContext();
            TabloHazirla(context);

            return context.KullaniciKilerleri
                .Where(k => k.KullaniciId == kullaniciId)
                .OrderBy(k => k.UrunAdi)
                .ToList();
        }

        public void UrunEkle(string urunAdi, string kategori, decimal miktar, string birim, DateTime? skt)
        {
            if (string.IsNullOrWhiteSpace(urunAdi))
                throw new ArgumentException("Ürün adı boş bırakılamaz.");

            if (miktar <= 0)
                throw new ArgumentException("Miktar sıfırdan büyük olmalıdır.");

            string temizAd = urunAdi.Trim();
            string temizKategori = string.IsNullOrWhiteSpace(kategori) ? "Tuzlu Mutfak" : kategori.Trim();
            string temizBirim = string.IsNullOrWhiteSpace(birim) ? "Gram" : birim.Trim();

            if (AktifOturum.MisafirMi || AktifOturum.MevcutKullanici == null)
            {
                var mevcutMisafir = _misafirKileri.FirstOrDefault(x =>
                    x.UrunAdi.Equals(temizAd, StringComparison.OrdinalIgnoreCase));

                if (mevcutMisafir != null)
                {
                    mevcutMisafir.Miktar += miktar;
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

        public void UrunGuncelle(int id, decimal yeniMiktar, DateTime? yeniSkt)
        {
            if (yeniMiktar <= 0)
                throw new ArgumentException("Miktar sıfırdan büyük olmalıdır. Ürünü çıkarmak için Sil butonunu kullanın.");

            if (AktifOturum.MisafirMi || AktifOturum.MevcutKullanici == null)
            {
                var item = _misafirKileri.FirstOrDefault(x => x.Id == id);
                if (item != null)
                {
                    item.Miktar = yeniMiktar;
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

        public void OrnekKilerYukle()
        {
            UrunEkle("Tavuk Göğsü", "Tuzlu Mutfak", 600, "Gram", DateTime.Today.AddDays(3));
            UrunEkle("Zeytinyağı", "Tuzlu Mutfak", 500, "Mililitre", DateTime.Today.AddMonths(6));
            UrunEkle("Sarımsak", "Sebze & Meyve", 100, "Gram", DateTime.Today.AddDays(10));
            UrunEkle("Krema", "Et & Süt Ürünleri", 200, "Mililitre", DateTime.Today.AddDays(4));
            UrunEkle("Karabiber", "Baharat & Aroma", 50, "Gram", null);
            UrunEkle("Bitter Çikolata", "Tatlı & Pastacılık", 250, "Gram", DateTime.Today.AddMonths(3));
            UrunEkle("Tereyağı", "Tatlı & Pastacılık", 300, "Gram", DateTime.Today.AddDays(15));
            UrunEkle("Toz Şeker", "Tatlı & Pastacılık", 1000, "Gram", null);
        }

        public List<string> KatalogUrunAdlariniGetir()
        {
            using var context = new GastronomicDbContext();
            return context.Malzemeler
                .Select(m => m.Ad)
                .Distinct()
                .OrderBy(ad => ad)
                .ToList();
        }
    }
}