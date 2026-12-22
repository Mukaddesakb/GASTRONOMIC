using System;
using Gastronomic.Entities.Enums;

namespace Gastronomic.Entities.Concrete
{
    public static class AktifOturum
    {
        public const int MisafirGunlukTarifLimiti = 3;
        public const int MisafirTarifBasinaSoruLimiti = 2;

        public const int StandartGunlukTarifLimiti = 15;
        public const int StandartTarifBasinaSoruLimiti = 5;
        public const int StandartMaksimumReceteKaydi = 10;

        private static int _kullanilanTarifSayisi = 0;
        private static int _aktifTarifKullanilanSoruSayisi = 0;
        private static DateTime _kotaTarihi = DateTime.Today;

        public static Kullanici? MevcutKullanici { get; private set; }

        public static UyelikTipi UyelikTipi => MevcutKullanici?.UyelikTipi ?? UyelikTipi.Misafir;
        public static bool MisafirMi => UyelikTipi == UyelikTipi.Misafir;
        public static bool StandartUyeMi => UyelikTipi == UyelikTipi.Standart;
        public static bool PremiumMu => UyelikTipi == UyelikTipi.Premium;

        public static string GosterimAdi => MevcutKullanici?.AdSoyad ?? "Misafir Kullanıcı";

        public static string RozetMetni => UyelikTipi switch
        {
            UyelikTipi.Premium => "PREMIUM ÜYE",
            UyelikTipi.Standart => $"STANDART ÜYE ({KalanTarifHakki}/{StandartGunlukTarifLimiti})",
            _ => $"MİSAFİR ({KalanTarifHakki}/{MisafirGunlukTarifLimiti})"
        };

        public static int KalanTarifHakki
        {
            get
            {
                GunKontrolEt();
                if (PremiumMu) return int.MaxValue;
                int limit = StandartUyeMi ? StandartGunlukTarifLimiti : MisafirGunlukTarifLimiti;
                return Math.Max(0, limit - _kullanilanTarifSayisi);
            }
        }

        public static int MisafirKalanTarifHakki => KalanTarifHakki;

        public static int KalanSoruHakki
        {
            get
            {
                if (PremiumMu) return int.MaxValue;
                int limit = StandartUyeMi ? StandartTarifBasinaSoruLimiti : MisafirTarifBasinaSoruLimiti;
                return Math.Max(0, limit - _aktifTarifKullanilanSoruSayisi);
            }
        }

        public static bool TarifUretmeHakkiVarMi => PremiumMu || KalanTarifHakki > 0;
        public static bool SefeSoruSorabilirMi => PremiumMu || KalanSoruHakki > 0;

        public static void TarifHakkiKullan()
        {
            GunKontrolEt();
            if (!PremiumMu)
                _kullanilanTarifSayisi++;
            _aktifTarifKullanilanSoruSayisi = 0;
        }

        public static void MisafirTarifHakkiKullan() => TarifHakkiKullan();

        public static void SoruHakkiKullan()
        {
            if (!PremiumMu)
                _aktifTarifKullanilanSoruSayisi++;
        }

        public static void GirisYap(Kullanici kullanici)
        {
            MevcutKullanici = kullanici;
            _kullanilanTarifSayisi = 0;
            _aktifTarifKullanilanSoruSayisi = 0;
        }

        public static void MisafirGirisYap()
        {
            MevcutKullanici = new Kullanici
            {
                Id = 0,
                AdSoyad = "Misafir Kullanıcı",
                KullaniciAdi = "misafir",
                UyelikTipi = UyelikTipi.Misafir
            };
            _kullanilanTarifSayisi = 0;
            _aktifTarifKullanilanSoruSayisi = 0;
        }

        public static void CikisYap()
        {
            MevcutKullanici = null;
            _kullanilanTarifSayisi = 0;
            _aktifTarifKullanilanSoruSayisi = 0;
        }

        private static void GunKontrolEt()
        {
            if (_kotaTarihi != DateTime.Today)
            {
                _kotaTarihi = DateTime.Today;
                _kullanilanTarifSayisi = 0;
                _aktifTarifKullanilanSoruSayisi = 0;
            }
        }
    }
}