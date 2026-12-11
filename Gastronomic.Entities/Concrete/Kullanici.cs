using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Gastronomic.Entities.Enums;

namespace Gastronomic.Entities.Concrete
{
    [Table("kullanicilar")]
    public class Kullanici
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("ad_soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Column("kullanici_adi")]
        public string KullaniciAdi { get; set; } = string.Empty;

        [Column("eposta")]
        public string Eposta { get; set; } = string.Empty;

        [Column("sifre")]
        public string Sifre { get; set; } = string.Empty;

        [Column("uyelik_tipi")]
        public UyelikTipi UyelikTipi { get; set; } = UyelikTipi.Standart;

        [Column("kayit_tarihi")]
        public DateTime KayitTarihi { get; set; } = DateTime.Now;
    }
}
