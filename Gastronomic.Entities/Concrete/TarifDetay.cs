using Gastronomic.Entities.Abstract;

namespace Gastronomic.Entities.Concrete
{
    // Tarif ile Malzeme arasındaki Çoktan-Çoğa (Many-to-Many) ilişki tablosudur.
    public class TarifDetay
    {
        public int Id { get; set; }

        public int TarifId { get; set; }
        public virtual Tarif? Tarif { get; set; }

        public int MalzemeId { get; set; }
        public virtual Malzeme? Malzeme { get; set; }

        // Gramaj veya Mililitre cinsinden reçetede kullanılan miktar
        public decimal KullanilanMiktar { get; set; }
    }
}