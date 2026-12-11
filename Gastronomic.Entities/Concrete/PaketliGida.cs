using Gastronomic.Entities.Abstract;

namespace Gastronomic.Entities.Concrete
{
    public class PaketliGida : Malzeme
    {
        // Ambalaj içi zayiat veya paket açılış kayıp oranı (%)
        public decimal AmbalajZayiatOrani { get; set; } = 2.0m;

        // Polimorfizm: Ambalaj zayiat oranını maliyete ekler.
        public override decimal PismisMaliyetHesapla(decimal gramaj)
        {
            decimal hamMaliyet = gramaj * BirimFiyat;
            return hamMaliyet * (1 + (AmbalajZayiatOrani / 100m));
        }
    }
}