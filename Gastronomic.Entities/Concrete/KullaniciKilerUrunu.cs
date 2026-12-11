using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gastronomic.Entities.Concrete
{
    [Table("kullanici_kileri")]
    public class KullaniciKilerUrunu
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("kullanici_id")]
        public int KullaniciId { get; set; }

        [Column("malzeme_id")]
        public int? MalzemeId { get; set; }

        [Column("urun_adi")]
        public string UrunAdi { get; set; } = string.Empty;

        [Column("kategori")]
        public string Kategori { get; set; } = "Genel";

        [Column("miktar")]
        public decimal Miktar { get; set; }

        [Column("birim")]
        public string Birim { get; set; } = "Gram";

        [Column("son_kullanma_tarihi")]
        public DateTime? SonKullanmaTarihi { get; set; }

        [Column("eklenme_tarihi")]
        public DateTime EklenmeTarihi { get; set; } = DateTime.Now;
    }
}
