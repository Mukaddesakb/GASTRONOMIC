using System;
using System.Linq;
using Gastronomic.DataAccess.Context;
using Gastronomic.Entities.Concrete;
using Gastronomic.Entities.Enums;

namespace Gastronomic.Business.Concrete
{
    public class KullaniciManager
    {
        public Kullanici GirisYap(string kullaniciAdiVeyaEposta, string sifre)
        {
            if (string.IsNullOrWhiteSpace(kullaniciAdiVeyaEposta) || string.IsNullOrWhiteSpace(sifre))
                throw new Exception("Kullanıcı adı/e-posta ve şifre alanları boş bırakılamaz.");

            string giris = kullaniciAdiVeyaEposta.Trim().ToLower();

            using var context = new GastronomicDbContext();
            var kullanici = context.Kullanicilar.FirstOrDefault(k =>
                (k.KullaniciAdi.ToLower() == giris || k.Eposta.ToLower() == giris) && k.Sifre == sifre);

            if (kullanici == null)
                throw new Exception("Kullanıcı adı veya şifre hatalı.");

            AktifOturum.GirisYap(kullanici);
            return kullanici;
        }

        public Kullanici KayitOl(string adSoyad, string kullaniciAdi, string eposta, string sifre)
        {
            if (string.IsNullOrWhiteSpace(adSoyad) ||
                string.IsNullOrWhiteSpace(kullaniciAdi) ||
                string.IsNullOrWhiteSpace(eposta) ||
                string.IsNullOrWhiteSpace(sifre))
            {
                throw new Exception("Lütfen kayıt formundaki tüm alanları doldurun.");
            }

            if (sifre.Length < 4)
                throw new Exception("Şifreniz en az 4 karakter olmalıdır.");

            using var context = new GastronomicDbContext();

            bool mevcutMu = context.Kullanicilar.Any(k =>
                k.KullaniciAdi.ToLower() == kullaniciAdi.Trim().ToLower() ||
                k.Eposta.ToLower() == eposta.Trim().ToLower());

            if (mevcutMu)
                throw new Exception("Bu kullanıcı adı veya e-posta adresi zaten kayıtlı.");

            var yeniKullanici = new Kullanici
            {
                AdSoyad = adSoyad.Trim(),
                KullaniciAdi = kullaniciAdi.Trim(),
                Eposta = eposta.Trim(),
                Sifre = sifre,
                UyelikTipi = UyelikTipi.Standart,
                KayitTarihi = DateTime.Now
            };

            context.Kullanicilar.Add(yeniKullanici);
            context.SaveChanges();

            AktifOturum.GirisYap(yeniKullanici);
            return yeniKullanici;
        }

        public Kullanici PremiumUyelikAktifEt(int kullaniciId)
        {
            if (kullaniciId <= 0)
                throw new Exception("Premium üye olabilmek için önce giriş yapmalı veya kayıt olmalısınız.");

            using var context = new GastronomicDbContext();
            var kullanici = context.Kullanicilar.FirstOrDefault(k => k.Id == kullaniciId);
            if (kullanici == null)
                throw new Exception("Kullanıcı kaydı bulunamadı.");

            kullanici.UyelikTipi = UyelikTipi.Premium;
            context.SaveChanges();

            AktifOturum.GirisYap(kullanici);
            return kullanici;
        }
    }
}