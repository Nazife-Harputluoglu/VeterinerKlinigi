using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<VeterinerHizmet> VeterinerHizmetleri => Set<VeterinerHizmet>();
    public DbSet<VeterinerUzmanlik> VeterinerUzmanliklari => Set<VeterinerUzmanlik>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Klinik>(varlik =>
        {
            varlik.ToTable(tablo =>
            {
                tablo.HasCheckConstraint("CK_Klinikler_TekKlinik", "Id = 1");
                tablo.HasCheckConstraint("CK_Klinikler_Ad", "length(trim(Ad)) BETWEEN 1 AND 100");
            });
            varlik.HasData(new Klinik { Id = 1, Ad = "Veteriner Kliniği" });
        });

        builder.Entity<KlinikCalismaSaati>(varlik =>
        {
            varlik.ToTable(tablo =>
            {
                tablo.HasCheckConstraint("CK_KlinikCalismaSaatleri_Gun", "Gun BETWEEN 0 AND 6");
                tablo.HasCheckConstraint("CK_KlinikCalismaSaatleri_Aralik",
                    "BaslangicDakika >= 0 AND BaslangicDakika < BitisDakika AND BitisDakika <= 1440");
            });
            varlik.HasIndex(kayit => new { kayit.KlinikId, kayit.Gun, kayit.BaslangicDakika }).IsUnique();
            varlik.HasOne(kayit => kayit.Klinik).WithMany(klinik => klinik.CalismaSaatleri)
                .HasForeignKey(kayit => kayit.KlinikId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Hizmet>(varlik =>
        {
            varlik.ToTable(tablo =>
            {
                tablo.HasCheckConstraint("CK_Hizmetler_Ad", "length(trim(Ad)) BETWEEN 1 AND 100");
                tablo.HasCheckConstraint("CK_Hizmetler_Sure", "SureDakika BETWEEN 1 AND 1440");
                tablo.HasCheckConstraint("CK_Hizmetler_Ucret", "UcretKurus >= 0");
            });
            varlik.HasIndex(kayit => new { kayit.KlinikId, kayit.Ad }).IsUnique();
            varlik.HasOne(kayit => kayit.Klinik).WithMany(klinik => klinik.Hizmetler)
                .HasForeignKey(kayit => kayit.KlinikId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Veteriner>(varlik =>
        {
            varlik.ToTable(tablo =>
                tablo.HasCheckConstraint("CK_Veterinerler_AdSoyad", "length(trim(AdSoyad)) BETWEEN 1 AND 120"));
            varlik.HasIndex(kayit => kayit.KlinikId);
            varlik.HasIndex(kayit => kayit.KullaniciId).IsUnique();
            varlik.HasOne(kayit => kayit.Klinik).WithMany(klinik => klinik.Veterinerler)
                .HasForeignKey(kayit => kayit.KlinikId).OnDelete(DeleteBehavior.Restrict);
            varlik.HasOne(kayit => kayit.Kullanici).WithOne()
                .HasForeignKey<Veteriner>(kayit => kayit.KullaniciId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Uzmanlik>(varlik =>
        {
            varlik.ToTable(tablo =>
                tablo.HasCheckConstraint("CK_Uzmanliklar_Ad", "length(trim(Ad)) BETWEEN 1 AND 100"));
            varlik.HasIndex(kayit => kayit.Ad).IsUnique();
        });

        builder.Entity<VeterinerHizmet>(varlik =>
        {
            varlik.HasKey(kayit => new { kayit.VeterinerId, kayit.HizmetId });
            varlik.HasIndex(kayit => new { kayit.HizmetId, kayit.VeterinerId });
            varlik.HasOne(kayit => kayit.Veteriner).WithMany(veteriner => veteriner.VeterinerHizmetleri)
                .HasForeignKey(kayit => kayit.VeterinerId).OnDelete(DeleteBehavior.Cascade);
            varlik.HasOne(kayit => kayit.Hizmet).WithMany(hizmet => hizmet.VeterinerHizmetleri)
                .HasForeignKey(kayit => kayit.HizmetId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VeterinerUzmanlik>(varlik =>
        {
            varlik.HasKey(kayit => new { kayit.VeterinerId, kayit.UzmanlikId });
            varlik.HasIndex(kayit => kayit.UzmanlikId);
            varlik.HasOne(kayit => kayit.Veteriner).WithMany(veteriner => veteriner.VeterinerUzmanliklari)
                .HasForeignKey(kayit => kayit.VeterinerId).OnDelete(DeleteBehavior.Cascade);
            varlik.HasOne(kayit => kayit.Uzmanlik).WithMany(uzmanlik => uzmanlik.VeterinerUzmanliklari)
                .HasForeignKey(kayit => kayit.UzmanlikId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VeterinerMusaitlik>(varlik =>
        {
            varlik.ToTable(tablo => tablo.HasCheckConstraint("CK_VeterinerMusaitlikleri_Aralik",
                "BaslangicDakika >= 0 AND BaslangicDakika < BitisDakika AND BitisDakika <= 1440"));
            varlik.HasIndex(kayit => new { kayit.VeterinerId, kayit.Tarih, kayit.BaslangicDakika }).IsUnique();
            varlik.HasOne(kayit => kayit.Veteriner).WithMany(veteriner => veteriner.Musaitlikler)
                .HasForeignKey(kayit => kayit.VeterinerId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<EvcilHayvan>(varlik =>
        {
            varlik.ToTable(tablo =>
            {
                tablo.HasCheckConstraint("CK_EvcilHayvanlar_Ad", "length(trim(Ad)) BETWEEN 1 AND 100");
                tablo.HasCheckConstraint("CK_EvcilHayvanlar_Tur", "length(trim(Tur)) BETWEEN 1 AND 100");
                tablo.HasCheckConstraint("CK_EvcilHayvanlar_Irk", "length(trim(Irk)) BETWEEN 1 AND 100");
                tablo.HasCheckConstraint("CK_EvcilHayvanlar_Agirlik", "AgirlikGram > 0");
            });
            varlik.HasIndex(kayit => kayit.SahipKullaniciId);
            varlik.HasOne(kayit => kayit.SahipKullanici).WithMany()
                .HasForeignKey(kayit => kayit.SahipKullaniciId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AsiKaydi>(varlik =>
        {
            varlik.ToTable(tablo =>
            {
                tablo.HasCheckConstraint("CK_AsiKayitlari_Ad", "length(trim(AsiAdi)) BETWEEN 1 AND 100");
                tablo.HasCheckConstraint("CK_AsiKayitlari_DozTarihi", "SonrakiDozTarihi > UygulamaTarihi");
            });
            varlik.HasIndex(kayit => new { kayit.EvcilHayvanId, kayit.UygulamaTarihi });
            varlik.HasIndex(kayit => new { kayit.EvcilHayvanId, kayit.SonrakiDozTarihi });
            varlik.HasOne(kayit => kayit.EvcilHayvan).WithMany(hayvan => hayvan.AsiKayitlari)
                .HasForeignKey(kayit => kayit.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Randevu>(varlik =>
        {
            // UTC tick değerleri SQLite'ta karşılaştırılır ve süre tam sayı olarak doğrulanır.
            varlik.Property(kayit => kayit.BaslangicUtc)
                .HasConversion(zaman => UtcTickDegeri(zaman), tick => new DateTime(tick, DateTimeKind.Utc));
            varlik.Property(kayit => kayit.BitisUtc)
                .HasConversion(zaman => UtcTickDegeri(zaman), tick => new DateTime(tick, DateTimeKind.Utc));
            varlik.ToTable(tablo =>
            {
                tablo.HasCheckConstraint("CK_Randevular_Sure", "SureDakika BETWEEN 1 AND 1440");
                tablo.HasCheckConstraint("CK_Randevular_Ucret", "UcretKurus >= 0");
                tablo.HasCheckConstraint("CK_Randevular_ZamanAraligi",
                    $"BaslangicUtc >= 0 AND BitisUtc <= {DateTime.MaxValue.Ticks} AND BitisUtc = BaslangicUtc + SureDakika * {TimeSpan.TicksPerMinute}");
                tablo.HasCheckConstraint("CK_Randevular_Durum", "Durum BETWEEN 0 AND 3");
                tablo.HasCheckConstraint("CK_Randevular_MuayeneNotu",
                    "MuayeneNotu IS NULL OR (Durum = 3 AND length(trim(MuayeneNotu)) BETWEEN 1 AND 2000)");
            });
            varlik.HasIndex(kayit => new { kayit.VeterinerId, kayit.Durum, kayit.BaslangicUtc });
            varlik.HasIndex(kayit => new { kayit.EvcilHayvanId, kayit.Durum, kayit.BaslangicUtc });
            varlik.HasIndex(kayit => kayit.HizmetId);
            varlik.HasOne(kayit => kayit.EvcilHayvan).WithMany(hayvan => hayvan.Randevular)
                .HasForeignKey(kayit => kayit.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
            varlik.HasOne(kayit => kayit.Veteriner).WithMany(veteriner => veteriner.Randevular)
                .HasForeignKey(kayit => kayit.VeterinerId).OnDelete(DeleteBehavior.Restrict);
            varlik.HasOne(kayit => kayit.Hizmet).WithMany(hizmet => hizmet.Randevular)
                .HasForeignKey(kayit => kayit.HizmetId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static long UtcTickDegeri(DateTime zaman)
    {
        if (zaman.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Randevu zamanı UTC olmalıdır.", nameof(zaman));
        }

        return zaman.Ticks;
    }
}
