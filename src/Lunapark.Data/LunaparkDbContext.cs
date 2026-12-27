using Lunapark.Core.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Lunapark.Data;

public class LunaparkDbContext : DbContext
{
    public LunaparkDbContext(DbContextOptions<LunaparkDbContext> secenekler) : base(secenekler) { }

    public DbSet<Kart> Kartlar => Set<Kart>();
    public DbSet<Oyuncak> Oyuncaklar => Set<Oyuncak>();
    public DbSet<Islem> Islemler => Set<Islem>();
    public DbSet<Personel> Personeller => Set<Personel>();
    public DbSet<Vardiya> Vardiyalar => Set<Vardiya>();

    protected override void ConfigureConventions(ModelConfigurationBuilder ayar)
    {
        // Enum'lar tabloda sayı yerine okunabilir metin olarak durur.
        ayar.Properties<KartDurumu>().HaveConversion<string>();
        ayar.Properties<OyuncakDurumu>().HaveConversion<string>();
        ayar.Properties<IslemTuru>().HaveConversion<string>();
        ayar.Properties<PersonelRolu>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Kart>(k =>
        {
            k.Ignore(x => x.Tur);
            k.HasIndex(x => x.KartNo).IsUnique();
            k.Property(x => x.SahipAdi).HasMaxLength(100);

            // Aynı kart iki yerde aynı anda kullanılırsa ikinci kayıt reddedilir.
            k.Property(x => x.Bakiye).IsConcurrencyToken();
            k.Property(x => x.Durum).IsConcurrencyToken();

            // Üç kart sınıfı tek tabloda tutulur, türü KartTuru sütunu belirler.
            k.HasDiscriminator<string>("KartTuru")
                .HasValue<StandartKart>(nameof(KartTuru.Standart))
                .HasValue<OgrenciKart>(nameof(KartTuru.Ogrenci))
                .HasValue<VipKart>(nameof(KartTuru.Vip));

            k.HasMany(x => x.Islemler).WithOne()
                .HasForeignKey(i => i.KartId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Islem>(i =>
        {
            i.HasOne(x => x.Vardiya).WithMany()
                .HasForeignKey(x => x.VardiyaId).OnDelete(DeleteBehavior.Restrict);
            i.HasOne(x => x.Oyuncak).WithMany()
                .HasForeignKey(x => x.OyuncakId).OnDelete(DeleteBehavior.Restrict);
            i.HasIndex(x => x.Tarih);
        });

        model.Entity<Oyuncak>().HasIndex(x => x.Ad).IsUnique();
        model.Entity<Personel>().HasIndex(x => x.KullaniciAdi).IsUnique();

        model.Entity<Vardiya>(v =>
        {
            v.HasOne(x => x.Personel).WithMany()
                .HasForeignKey(x => x.PersonelId).OnDelete(DeleteBehavior.Restrict);

            // Bir personelin aynı anda tek açık vardiyası olabilir.
            v.HasIndex(x => x.PersonelId).IsUnique().HasFilter("KapanisZamani IS NULL");
        });
    }
}
