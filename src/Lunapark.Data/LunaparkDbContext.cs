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
    public DbSet<Gise> Giseler => Set<Gise>();
    public DbSet<KilitKaydi> KilitKayitlari => Set<KilitKaydi>();
    public DbSet<Ariza> Arizalar => Set<Ariza>();
    public DbSet<ArizaOnayi> ArizaOnaylari => Set<ArizaOnayi>();

    protected override void ConfigureConventions(ModelConfigurationBuilder ayar)
    {
        // Enum'lar tabloda sayı yerine okunabilir metin olarak durur.
        ayar.Properties<KartDurumu>().HaveConversion<string>();
        ayar.Properties<OyuncakDurumu>().HaveConversion<string>();
        ayar.Properties<IslemTuru>().HaveConversion<string>();
        ayar.Properties<OdemeTuru>().HaveConversion<string>();
        ayar.Properties<PersonelRolu>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Kart>(k =>
        {
            k.HasIndex(x => x.KartNo).IsUnique();

            // Aynı kart iki yerde aynı anda kullanılırsa ikinci kayıt reddedilir.
            k.Property(x => x.Bakiye).IsConcurrencyToken();
            k.Property(x => x.Durum).IsConcurrencyToken();

            k.HasMany(x => x.Islemler).WithOne(i => i.Kart)
                .HasForeignKey(i => i.KartId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Islem>(i =>
        {
            i.HasOne(x => x.Vardiya).WithMany()
                .HasForeignKey(x => x.VardiyaId).OnDelete(DeleteBehavior.Restrict);
            i.HasOne(x => x.Oyuncak).WithMany()
                .HasForeignKey(x => x.OyuncakId).OnDelete(DeleteBehavior.Restrict);
            i.HasOne(x => x.Onaylayan).WithMany()
                .HasForeignKey(x => x.OnaylayanId).OnDelete(DeleteBehavior.Restrict);
            i.HasIndex(x => x.Tarih);
        });

        model.Entity<Gise>().HasIndex(x => x.Ad).IsUnique();
        model.Entity<Oyuncak>().HasIndex(x => x.Ad).IsUnique();
        model.Entity<Personel>().HasIndex(x => x.KullaniciAdi).IsUnique();
        model.Entity<KilitKaydi>().HasOne(x => x.Personel).WithMany()
            .HasForeignKey(x => x.PersonelId).OnDelete(DeleteBehavior.Restrict);

        model.Entity<Ariza>(a =>
        {
            a.HasOne(x => x.Oyuncak).WithMany()
                .HasForeignKey(x => x.OyuncakId).OnDelete(DeleteBehavior.Restrict);
            a.HasOne(x => x.Bildiren).WithMany()
                .HasForeignKey(x => x.BildirenId).OnDelete(DeleteBehavior.Restrict);
            a.HasMany(x => x.Onaylar).WithOne().HasForeignKey(o => o.ArizaId);

            // Bir oyuncağın aynı anda tek süren arızası olabilir.
            a.HasIndex(x => x.OyuncakId).IsUnique().HasFilter("Bitis IS NULL");
        });

        model.Entity<ArizaOnayi>(o =>
        {
            o.HasOne(x => x.Vardiya).WithMany()
                .HasForeignKey(x => x.VardiyaId).OnDelete(DeleteBehavior.Restrict);
            o.HasIndex(x => new { x.ArizaId, x.VardiyaId }).IsUnique();
        });

        model.Entity<Vardiya>(v =>
        {
            v.HasOne(x => x.Personel).WithMany()
                .HasForeignKey(x => x.PersonelId).OnDelete(DeleteBehavior.Restrict);
            v.HasOne(x => x.Gise).WithMany()
                .HasForeignKey(x => x.GiseId).OnDelete(DeleteBehavior.Restrict);

            // Bir personelin ve bir gişenin aynı anda tek açık vardiyası olabilir.
            v.HasIndex(x => x.PersonelId).IsUnique().HasFilter("KapanisZamani IS NULL");
            v.HasIndex(x => x.GiseId).IsUnique().HasFilter("KapanisZamani IS NULL");
        });
    }
}
