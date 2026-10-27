using Gastronomy.Entities.Enums;
using Gastronomy.Entities.Interfaces;

namespace Gastronomy.Entities.Abstract
{
    public abstract class Malzeme : IAlerjenIcerir, IKaloriHesaplanabilir
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;

        // Kapsülleme (Encapsulation): Negatif birim fiyat girilmesi engellenir
        private decimal _birimFiyat;
        public decimal BirimFiyat
        {
            get => _birimFiyat;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Birim fiyat negatif olamaz.");
                _birimFiyat = value;
            }
        }

        // Kapsülleme: Negatif stok girişi engellenir
        private decimal _stokMiktari;
        public decimal StokMiktari
        {
            get => _stokMiktari;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Stok miktari negatif olamaz.");
                _stokMiktari = value;
            }
        }

        public BirimTipi BirimTipi { get; set; }
        public MalzemeTipi MalzemeTipi { get; set; }

        // Kapsülleme: Negatif kalori engellenir
        private decimal _kaloriPerGram;
        public decimal KaloriPerGram
        {
            get => _kaloriPerGram;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Kalori degeri negatif olamaz.");
                _kaloriPerGram = value;
            }
        }

        public string AlerjenBilgisi { get; set; } = string.Empty;

        // Kapsülleme: Geçmiş tarihli Son Kullanma Tarihi engellenir
        private DateTime? _sonKullanmaTarihi;
        public DateTime? SonKullanmaTarihi
        {
            get => _sonKullanmaTarihi;
            set
            {
                if (value.HasValue && value.Value.Date < DateTime.Now.Date)
                    throw new InvalidOperationException("Gecmis tarihli son kullanma tarihi girilemez.");
                _sonKullanmaTarihi = value;
            }
        }

        // Polimorfik Soyut Metot: Her türetilen sınıf (TazeGida, PaketliGida, Baharat)
        // pişmiş maliyeti kendi fire mantığına göre hesaplayacak.
        public abstract decimal PismisMaliyetHesapla(decimal gramaj);

        // Interface metotlarının varsayılan uygulamaları
        public virtual List<string> AlerjenListesiGetir()
        {
            if (string.IsNullOrWhiteSpace(AlerjenBilgisi))
                return new List<string>();

            return AlerjenBilgisi.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                 .Select(a => a.Trim())
                                 .ToList();
        }

        public virtual bool AlerjenVarMi(string alerjenAdi)
        {
            var liste = AlerjenListesiGetir();
            return liste.Any(a => a.Equals(alerjenAdi, StringComparison.OrdinalIgnoreCase));
        }

        public virtual decimal ToplamKaloriHesapla()
        {
            return StokMiktari * KaloriPerGram;
        }
    }
}