
using Microsoft.EntityFrameworkCore;
using OT.Assessment.Infrastructure.Entities;

namespace OT.Assessment.Infrastructure.Data;

public class AssessmentDbContext : DbContext
{
    public AssessmentDbContext(
        DbContextOptions<AssessmentDbContext> options)
        : base(options)
    {
    }

    public DbSet<Player> Players => Set<Player>();

    public DbSet<CasinoWager> CasinoWagers => Set<CasinoWager>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Player>(entity =>
        {
            entity.ToTable("Players");

            entity.HasKey(x => x.AccountId);

            entity.Property(x => x.Username)
                .HasMaxLength(100)
                .IsRequired();
        });

        modelBuilder.Entity<CasinoWager>(entity =>
        {
            entity.ToTable("CasinoWagers");

            entity.HasKey(x => x.WagerId);

            entity.Property(x => x.GameName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Provider)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Amount)
                .HasPrecision(19, 4);

            entity.Property(x => x.CreatedDateTime)
                .HasColumnType("datetimeoffset(3)");

            entity.HasOne(x => x.Player)
                .WithMany(x => x.Wagers)
                .HasForeignKey(x => x.AccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.AccountId,
                x.CreatedDateTime,
                x.WagerId
            })
            .HasDatabaseName("IX_CasinoWagers_PlayerHistory");
        });
    }
}

