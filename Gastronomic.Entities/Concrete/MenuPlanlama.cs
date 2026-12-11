using Gastronomic.Entities.Enums;

namespace Gastronomic.Entities.Concrete
{
    public class MenuPlanlama
    {
        public int Id { get; set; }
        public DateTime Tarih { get; set; }

        public int TarifId { get; set; }
        public virtual Tarif? Tarif { get; set; }

        public int HedefPorsiyon { get; set; }
        public OgunTipi OgunTipi { get; set; }
    }
}