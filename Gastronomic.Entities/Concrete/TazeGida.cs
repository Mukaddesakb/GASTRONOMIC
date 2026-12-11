using Gastronomic.Entities.Abstract;

namespace Gastronomic.Entities.Concrete
{
    // Kalıtım (Inheritance): Malzeme sınıfından türetilmiştir.
    public class TazeGida : Malzeme
    {
        // Pişme veya hazırlık sırasındaki su kaybı / fire oranı (%)
        public decimal FireOrani { get; set; }

        // Polimorfizm (Polymorphism): Fire oranını dikkate alarak pişmiş birim maliyetini yükseltir.
        public override decimal PismisMaliyetHesapla(decimal gramaj)
        {
            if (gramaj <= 0) return 0;

            decimal netGramaj = gramaj * (1 - (FireOrani / 100m));
            if (netGramaj <= 0) return 0;

            decimal hamMaliyet = gramaj * BirimFiyat;
            return hamMaliyet / (netGramaj / gramaj);
        }
    }
}