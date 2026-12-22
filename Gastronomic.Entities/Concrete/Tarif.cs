using Gastronomic.Entities.Interfaces;

namespace Gastronomic.Entities.Concrete
{
    public class Tarif : IKaloriHesaplanabilir
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int PorsiyonSayisi { get; set; } = 1;
        public int HazirlanmaSuresiDk { get; set; }
        public string VisualPath { get; set; } = string.Empty;
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public string GorselPath
        {
            get => VisualPath;
            set => VisualPath = value;
        }
        // Yapay zeka veya şef tarafından girilen adım adım tarif rehberi (MySQL JSON sütunu için)
        public string HazirlanisAdimlari { get; set; } = string.Empty;

        // İlişkiler: Bir tarifin birden fazla malzemesi (detayı) olur
        public virtual ICollection<TarifDetay> TarifDetaylari { get; set; } = new List<TarifDetay>();

        // IKaloriHesaplanabilir arayüzü uygulaması
        public decimal ToplamKaloriHesapla()
        {
            if (TarifDetaylari == null || !TarifDetaylari.Any())
                return 0;

            return TarifDetaylari.Sum(td => td.KullanilanMiktar * (td.Malzeme?.KaloriPerGram ?? 0));
        }
    }
}