using System;
using System.Collections.Generic;
using Gastronomic.Entities.Enums;
using Gastronomic.Entities.Interfaces;

namespace Gastronomic.Entities.Abstract
{
    public abstract class Malzeme : IAlerjenIcerir, IKaloriHesaplanabilir
    {
        private decimal _stokMiktari;
        private decimal _kaloriPerGram;
        private DateTime? _sonKullanmaTarihi;

        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Kategori { get; set; } = "Genel";
        public decimal BirimFiyat { get; set; }
        public BirimTipi BirimTipi { get; set; }
        public MalzemeTipi MalzemeTipi { get; set; }
        public string AlerjenBilgisi { get; set; } = "Yok";

        public decimal StokMiktari
        {
            get => _stokMiktari;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Stok miktarı negatif olamaz.");
                _stokMiktari = value;
            }
        }

        public decimal KaloriPerGram
        {
            get => _kaloriPerGram;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Kalori değeri negatif olamaz.");
                _kaloriPerGram = value;
            }
        }

        public DateTime? SonKullanmaTarihi
        {
            get => _sonKullanmaTarihi;
            set => _sonKullanmaTarihi = value;
        }

        public abstract decimal PismisMaliyetHesapla(decimal miktar);

        public List<string> AlerjenListesiGetir()
        {
            if (string.IsNullOrWhiteSpace(AlerjenBilgisi) ||
                AlerjenBilgisi.Equals("Yok", StringComparison.OrdinalIgnoreCase))
                return new List<string>();

            var liste = new List<string>();
            foreach (var item in AlerjenBilgisi.Split(','))
            {
                var temiz = item.Trim();
                if (!string.IsNullOrEmpty(temiz))
                    liste.Add(temiz);
            }
            return liste;
        }

        public bool AlerjenVarMi(string alerjenKodu)
        {
            return AlerjenListesiGetir()
                .Exists(a => a.Equals(alerjenKodu, StringComparison.OrdinalIgnoreCase));
        }

        public decimal ToplamKaloriHesapla()
        {
            return StokMiktari * KaloriPerGram;
        }

        public decimal ToplamKaloriHesapla(decimal miktar)
        {
            if (miktar < 0)
                throw new ArgumentException("Miktar negatif olamaz.");
            return miktar * KaloriPerGram;
        }
    }
}