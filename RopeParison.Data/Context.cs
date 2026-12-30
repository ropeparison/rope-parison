using Microsoft.EntityFrameworkCore;
using RopeParison.Data.Model;

namespace RopeParison.Data
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {

        }

        public DbSet<Rope> Ropes { get; set; }
        public DbSet<Brand> Brands { get; set; }

        public DbSet<RopeEditSuggestion> RopeEditSuggestions { get; set; }

        public DbSet<RopeHistoryEntry> RopeHistory { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var rope = modelBuilder.Entity<Rope>();
            rope.Property(r => r.Name).IsRequired().HasMaxLength(150);
            rope.Property(r => r.Area).HasComputedColumnSql("PI() * POWER([Diameter] / 2.0, 2)", stored: false);
            rope.Property(r => r.CoreArea).HasComputedColumnSql("PI() * POWER([Diameter] / 2.0, 2) * (1.0 - [SheathPercentage] / 100.0)", stored: false);
            rope.Property(r => r.CoreDiameter).HasComputedColumnSql("[Diameter] * SQRT(1.0 - [SheathPercentage] / 100.0)", stored: false);
            rope.Property(r => r.Density).HasComputedColumnSql("[MassPerUnitLength] / NULLIF(PI() * POWER([Diameter] / 2.0, 2) * 1000.0, 0)", stored: false);
            rope.Property(r => r.SheathArea).HasComputedColumnSql("PI() * POWER([Diameter] / 2.0, 2) * [SheathPercentage] / 100.0", stored: false);
            rope.Property(r => r.SheathThickness).HasComputedColumnSql("([Diameter] - [Diameter] * SQRT(1.0 - [SheathPercentage] / 100.0)) / 2.0", stored: false);
            rope.ToTable("Ropes", t => t.HasCheckConstraint("CK_Ropes_Measurements",
                "[Diameter] > 0 AND [MassPerUnitLength] > 0 AND ([SheathPercentage] IS NULL OR ([SheathPercentage] > 0 AND [SheathPercentage] < 100))"));
            rope.Property(r => r.RowVersion).IsRowVersion();
            rope.Property<string>("NormalizedName").HasMaxLength(150)
                .HasComputedColumnSql("LTRIM(RTRIM([Name])) COLLATE Latin1_General_100_CI_AS", stored: true);
            rope.HasIndex("NormalizedName").IsUnique().HasDatabaseName("UX_Ropes_NormalizedName").HasFilter(null);
            rope.ToTable("Ropes", t => t.HasCheckConstraint("CK_Ropes_Name_NotBlank", "LEN(LTRIM(RTRIM([Name]))) > 0"));
            modelBuilder.Entity<RopeEditSuggestion>().HasIndex(r => new { r.RopeId, r.SubmissionId });

            var history = modelBuilder.Entity<RopeHistoryEntry>();
            history.Property(h => h.OccurredAtUtc).HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
            history.Property(h => h.Action).HasConversion<string>().HasMaxLength(30);
            history.Property(h => h.RopeName).HasMaxLength(150);
        }
    }
}
