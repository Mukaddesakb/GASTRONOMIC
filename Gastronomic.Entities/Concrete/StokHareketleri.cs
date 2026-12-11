using Gastronomic.Entities.Abstract;

namespace Gastronomic.Entities.Concrete
{
    public class StokHareketleri
    {
        public int Id { get; set; }

        public int MalzemeId { get; set; }
        public virtual Malzeme? Malzeme { get; set; }

        public string IslemTipi { get; set; } = "Giris"; // Giris, Cikis, Fire
        public decimal Miktar { get; set; }
        public DateTime Tarih { get; set; } = DateTime.Now;
    }
}