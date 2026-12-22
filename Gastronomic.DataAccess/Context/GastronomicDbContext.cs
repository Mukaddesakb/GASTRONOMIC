using System;
using System.IO;
using System.Text.Json;
using Gastronomic.Entities.Abstract;
using Gastronomic.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace Gastronomic.DataAccess.Context
{
    public class GastronomicDbContext : DbContext
    {
        public DbSet<Malzeme> Malzemeler { get; set; }
        public DbSet<TazeGida> TazeGidalar { get; set; }
        public DbSet<PaketliGida> PaketliGidalar { get; set; }
        public DbSet<Baharat> Baharatlar { get; set; }
        public DbSet<Tarif> Tarifler { get; set; }
        public DbSet<TarifDetay> TarifDetaylari { get; set; }
        public DbSet<MenuPlanlama> MenuPlanlamalari { get; set; }
        public DbSet<StokHareketleri> StokHareketleri { get; set; }
        public DbSet<Kullanici> Kullanicilar { get; set; }
        public DbSet<KullaniciKilerUrunu> KullaniciKilerleri { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string connectionString = BaglantiDizesiniGetir();
                optionsBuilder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
            }
        }

        private static string BaglantiDizesiniGetir()
        {
            string? envConn = Environment.GetEnvironmentVariable("GASTRONOMIC_DB_CONNECTION");
            if (!string.IsNullOrWhiteSpace(envConn))
                return envConn;

            string? connStr = AppSettingsBaglantiOku(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json"));

            if (string.IsNullOrWhiteSpace(connStr))
            {
                var dizin = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
                for (int i = 0; i < 6 && dizin != null; i++)
                {
                    connStr = AppSettingsBaglantiOku(Path.Combine(dizin.FullName, "appsettings.json"))
                           ?? AppSettingsBaglantiOku(Path.Combine(dizin.FullName, "Gastronomic.UI", "appsettings.json"));

                    if (!string.IsNullOrWhiteSpace(connStr))
                        break;

                    dizin = dizin.Parent;
                }
            }

            if (string.IsNullOrWhiteSpace(connStr))
            {
                throw new InvalidOperationException(
                    "appsettings.json dosyasında 'ConnectionStrings:DefaultConnection' bulunamadı. Lütfen Gastronomic.UI altındaki appsettings.json dosyasını kontrol edin.");
            }

            return connStr;
        }

        private static string? AppSettingsBaglantiOku(string dosyaYolu)
        {
            if (!File.Exists(dosyaYolu))
                return null;

            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(dosyaYolu));
                if (doc.RootElement.TryGetProperty("ConnectionStrings", out var connSection) &&
                    connSection.TryGetProperty("DefaultConnection", out var defaultConn))
                {
                    string? deger = defaultConn.GetString();
                    if (!string.IsNullOrWhiteSpace(deger) && !deger.Contains("YENI_MYSQL_SIFRENIZ"))
                        return deger;
                }
            }
            catch
            {
                // Dosya okunamazsa üst klasörleri kontrol etmeye devam et
            }

            return null;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Malzeme>()
                .HasDiscriminator<string>("MalzemeTuru")
                .HasValue<TazeGida>("TazeGida") 
                .HasValue<PaketliGida>("PaketliGida")
                .HasValue<Baharat>("Baharat");

            modelBuilder.Entity<TarifDetay>()
                .HasOne(td => td.Tarif)
                .WithMany(t => t.TarifDetaylari)
                .HasForeignKey(td => td.TarifId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TarifDetay>()
                .HasOne(td => td.Malzeme)
                .WithMany()
                .HasForeignKey(td => td.MalzemeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Malzeme>().Property(m => m.BirimFiyat).HasPrecision(18, 2);
            modelBuilder.Entity<Malzeme>().Property(m => m.StokMiktari).HasPrecision(18, 2);
            modelBuilder.Entity<Malzeme>().Property(m => m.KaloriPerGram).HasPrecision(18, 2);
            modelBuilder.Entity<TazeGida>().Property(m => m.FireOrani).HasPrecision(18, 2);
            modelBuilder.Entity<PaketliGida>().Property(m => m.AmbalajZayiatOrani).HasPrecision(18, 2);
            modelBuilder.Entity<TarifDetay>().Property(td => td.KullanilanMiktar).HasPrecision(18, 2);
            modelBuilder.Entity<StokHareketleri>().Property(sh => sh.Miktar).HasPrecision(18, 2);
        }
    }
}
