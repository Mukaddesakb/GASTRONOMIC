
using Gastronomy.Entities.Abstract;
using Gastronomy.Entities.Concrete;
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

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                // MySQL veritabanı bağlantı dizesi
                // Bilgisayarındaki MySQL şifresi neyse Pwd=1234; kısmını ona göre değiştirebilirsin
                string connectionString = "Server=localhost;Database=GastronomicDb;Uid=root;Pwd=Mukaddes65.;";
                optionsBuilder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Malzeme kalıtım hiyerarşisi (TPH)
            modelBuilder.Entity<Malzeme>()
                .HasDiscriminator<string>("MalzemeTuru")
                .HasValue<TazeGida>("TazeGida")
                .HasValue<PaketliGida>("PaketliGida")
                .HasValue<Baharat>("Baharat");

            // Tarif - TarifDetay ilişkisi
            modelBuilder.Entity<TarifDetay>()
                .HasOne(td => td.Tarif)
                .WithMany(t => t.TarifDetaylari)
                .HasForeignKey(td => td.TarifId)
                .OnDelete(DeleteBehavior.Cascade);

            // Malzeme - TarifDetay ilişkisi
            modelBuilder.Entity<TarifDetay>()
                .HasOne(td => td.Malzeme)
                .WithMany()
                .HasForeignKey(td => td.MalzemeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Decimal hassasiyet ayarları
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