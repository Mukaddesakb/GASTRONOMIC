using Gastronomic.Entities.Concrete;
using Gastronomic.Entities.Abstract;

namespace Gastronomic.Entities.Concrete
{
    public class Baharat : Malzeme
    {
        // Polimorfizm: Baharatta fire ihmal edilir, direkt gramaj maliyeti hesaplanır.
        public override decimal PismisMaliyetHesapla(decimal gramaj)
        {
            return gramaj * BirimFiyat;
        }
    }
}