using Gastronomy.Entities.Concrete;
using Gastronomy.Entities.Abstract;

namespace Gastronomy.Entities.Concrete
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