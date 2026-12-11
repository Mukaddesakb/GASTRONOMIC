using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Gastronomic.DataAccess.Context;
using Gastronomic.Entities.Abstract;
using Gastronomic.Entities.Concrete;
using Gastronomic.Entities.Enums;

namespace Gastronomic.Business.Concrete
{
    public class MalzemeMaliyetAnalizDto
    {
        public int MalzemeId { get; set; }
        public string MalzemeAdi { get; set; } = string.Empty;
        public string Kategori { get; set; } = string.Empty;
        public string OopSinifi { get; set; } = string.Empty;
        public decimal KullanilanGramaj { get; set; }
        public decimal BirimFiyat { get; set; }
        public decimal FireOraniYuzde { get; set; }
        public decimal HamMaliyet { get; set; }
        public decimal PismisMaliyet { get; set; }
        public decimal FireFarki => PismisMaliyet - HamMaliyet;
        public decimal ToplamKalori { get; set; }
        public string Alerjenler { get; set; } = "Yok";
        public string SktDurumu { get; set; } = "Normal";
    }

    public class PremiumAnalizManager
    {
        public List<Malzeme> TumMalzemeleriGetir()
        {
            using var context = new GastronomicDbContext();
            return context.Malzemeler.OrderBy(m => m.Kategori).ThenBy(m => m.Ad).ToList();
        }

        // Son Kullanma Tarihi 7 gün içinde dolacak taze/paketli ürünleri getirir
        public List<Malzeme> SktYaklasanMalzemeleriGetir(int gunSiniri = 7)
        {
            DateTime sinirTarih = DateTime.Today.AddDays(gunSiniri);
            using var context = new GastronomicDbContext();
            return context.Malzemeler
                .Where(m => m.SonKullanmaTarihi.HasValue && m.SonKullanmaTarihi.Value <= sinirTarih && m.StokMiktari > 0)
                .OrderBy(m => m.SonKullanmaTarihi)
                .ToList();
        }

        // Seçili malzemelerden stoğu kritik seviyede olanları alışveriş listesi olarak döner
        public List<Malzeme> EksikStokMalzemeleriGetir(IEnumerable<string> seciliMalzemeAdlari)
        {
            var adSeti = new HashSet<string>(seciliMalzemeAdlari, StringComparer.OrdinalIgnoreCase);
            using var context = new GastronomicDbContext();
            return context.Malzemeler
                .Where(m => adSeti.Contains(m.Ad) && m.StokMiktari <= 250)
                .OrderBy(m => m.StokMiktari)
                .ToList();
        }

        // OOP Polimorfizm (PismisMaliyetHesapla) + IAlerjenIcerir + IKaloriHesaplanabilir analizi
        public List<MalzemeMaliyetAnalizDto> MalzemeListesiAnalizEt(
            IEnumerable<string> malzemeAdlari,
            int porsiyonSayisi)
        {
            var adSeti = new HashSet<string>(malzemeAdlari, StringComparer.OrdinalIgnoreCase);
            using var context = new GastronomicDbContext();

            var bulunanlar = adSeti.Count > 0
                ? context.Malzemeler.Where(m => adSeti.Contains(m.Ad)).ToList()
                : context.Malzemeler.Take(12).ToList();

            var sonuc = new List<MalzemeMaliyetAnalizDto>();

            foreach (var malzeme in bulunanlar)
            {
                decimal varsayilanPorsiyonGramaj = malzeme switch
                {
                    Baharat => 5m,
                    PaketliGida => 80m,
                    _ => 150m
                };

                decimal toplamGramaj = varsayilanPorsiyonGramaj * Math.Max(1, porsiyonSayisi);
                decimal hamMaliyet = Math.Round(toplamGramaj * malzeme.BirimFiyat, 2);

                // POLİMORFİZM: TazeGida, PaketliGida ve Baharat kendi fire formülünü çalıştırır
                decimal pismisMaliyet = Math.Round(malzeme.PismisMaliyetHesapla(toplamGramaj), 2);

                // INTERFACE (IKaloriHesaplanabilir): Gramaj bazlı kalori hesabı
                decimal toplamKalori = Math.Round(malzeme.ToplamKaloriHesapla(toplamGramaj), 1);

                // INTERFACE (IAlerjenIcerir): Alerjen listesi çıkarımı
                var alerjenListesi = malzeme.AlerjenListesiGetir();
                string alerjenMetni = alerjenListesi.Count > 0 ? string.Join(", ", alerjenListesi) : "Alerjen Yok";

                string sinifAdi = malzeme switch
                {
                    TazeGida => "TazeGida (Yüksek Fire)",
                    PaketliGida => "PaketliGida (Ambalaj Fire)",
                    Baharat => "Baharat (Sıfır Fire)",
                    _ => "Malzeme"
                };

                decimal fireYuzde = malzeme switch
                {
                    TazeGida tg => tg.FireOrani,
                    PaketliGida pg => pg.AmbalajZayiatOrani,
                    _ => 0m
                };

                string sktDurum = "Uygun";
                if (malzeme.SonKullanmaTarihi.HasValue)
                {
                    int kalanGun = (malzeme.SonKullanmaTarihi.Value.Date - DateTime.Today).Days;
                    if (kalanGun < 0) sktDurum = "SKT Geçmiş!";
                    else if (kalanGun <= 5) sktDurum = $"Kritik ({kalanGun} gün)";
                    else sktDurum = $"{kalanGun} gün";
                }

                sonuc.Add(new MalzemeMaliyetAnalizDto
                {
                    MalzemeId = malzeme.Id,
                    MalzemeAdi = malzeme.Ad,
                    Kategori = string.IsNullOrWhiteSpace(malzeme.Kategori) ? "Genel" : malzeme.Kategori,
                    OopSinifi = sinifAdi,
                    KullanilanGramaj = toplamGramaj,
                    BirimFiyat = malzeme.BirimFiyat,
                    FireOraniYuzde = fireYuzde,
                    HamMaliyet = hamMaliyet,
                    PismisMaliyet = pismisMaliyet,
                    ToplamKalori = toplamKalori,
                    Alerjenler = alerjenMetni,
                    SktDurumu = sktDurum
                });
            }

            return sonuc;
        }

        // AI tarafından üretilen tarifi MySQL 'tarifler' tablosuna kaydeder
        public Tarif AiTarifiniVeritabaninaKaydet(
            string tarifAdi,
            int porsiyonSayisi,
            int hazirlanmaSuresiDk,
            List<string> adimlar)
        {
            using var context = new GastronomicDbContext();

            var mevcut = context.Tarifler.FirstOrDefault(t => t.Ad == tarifAdi);
            if (mevcut != null)
                return mevcut;

            var yeniTarif = new Tarif
            {
                Ad = tarifAdi,
                PorsiyonSayisi = porsiyonSayisi,
                HazirlanmaSuresiDk = hazirlanmaSuresiDk,
                HazirlanisAdimlari = JsonSerializer.Serialize(adimlar)
            };
            context.Tarifler.Add(yeniTarif);
            context.SaveChanges();
            return yeniTarif;
        }

        public List<Tarif> KayitliTarifleriGetir()
        {
            using var context = new GastronomicDbContext();
            return context.Tarifler.OrderByDescending(t => t.Id).ToList();
        }

        public MenuPlanlama MenuPlaninaEkle(DateTime tarih, int tarifId, int hedefPorsiyon, OgunTipi ogunTipi)
        {
            using var context = new GastronomicDbContext();
            var plan = new MenuPlanlama
            {
                Tarih = tarih,
                TarifId = tarifId,
                HedefPorsiyon = hedefPorsiyon,
                OgunTipi = ogunTipi
            };
            context.MenuPlanlamalari.Add(plan);
            context.SaveChanges();
            return plan;
        }

        public List<MenuPlanlama> TumMenuPlanlariniGetir()
        {
            using var context = new GastronomicDbContext();
            var planlar = context.MenuPlanlamalari.OrderBy(m => m.Tarih).ToList();
            var tarifSozluk = context.Tarifler.ToDictionary(t => t.Id, t => t);

            foreach (var p in planlar)
            {
                if (tarifSozluk.TryGetValue(p.TarifId, out var t))
                    p.Tarif = t;
            }
            return planlar;
        }
    }
}
