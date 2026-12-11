using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gastronomic.Entities.Concrete
{
    [Table("kullanici_dolabi")]
    public class KullaniciDolabiOgesi
    {
        [Key]
        public int Id { get; set; }
        public string KullaniciAdi { get; set; } = string.Empty;
        public string MalzemeAdi { get; set; } = string.Empty;
        public string Kategori { get; set; } = "Genel";
        public bool BaharatMi { get; set; }
        public bool ElleEklendiMi { get; set; }
        public DateTime EklenmeTarihi { get; set; } = DateTime.Now;
    }
}
