using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ReLoop.Api.Data;

public class ReLoopDbContext : IdentityDbContext<IdentityUser>
{
    public ReLoopDbContext(DbContextOptions<ReLoopDbContext> options)
        : base(options)
    {
    }

    public DbSet<Problem> Problems => Set<Problem>();
    public DbSet<ReviewHistory> ReviewHistories => Set<ReviewHistory>();
    public DbSet<SnoozeHistory> SnoozeHistories => Set<SnoozeHistory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Problem>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.UserId)
                  .IsRequired();

            entity.Property(p => p.Name)
                  .IsRequired()
                  .HasMaxLength(DomainConstants.NameMaxLength);

            entity.Property(p => p.Source)
                  .IsRequired()
                  .HasMaxLength(DomainConstants.SourceMaxLength);

            entity.Property(p => p.Url)
                  .HasMaxLength(DomainConstants.UrlMaxLength);

            entity.Property(p => p.Status)
                  .HasConversion<int>();

            entity.Property(p => p.NextReviewDate)
                  .HasColumnType("date");

            entity.HasOne(p => p.User)
                  .WithMany()
                  .HasForeignKey(p => p.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(p => new { p.UserId, p.IsArchived, p.NextReviewDate });
        });

        builder.Entity<ReviewHistory>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Result)
                  .HasConversion<int>();

            entity.Property(r => r.PreviousStatus)
                  .HasConversion<int>();

            entity.Property(r => r.ReviewedAt)
                  .HasColumnType("date");

            entity.Property(r => r.PreviousNextReviewDate)
                  .HasColumnType("date");

            entity.HasOne(r => r.Problem)
                  .WithMany(p => p.ReviewHistories)
                  .HasForeignKey(r => r.ProblemId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SnoozeHistory>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.SnoozedAt)
                  .HasColumnType("date");

            entity.Property(s => s.NewNextReviewDate)
                  .HasColumnType("date");

            entity.HasOne(s => s.Problem)
                  .WithMany(p => p.SnoozeHistories)
                  .HasForeignKey(s => s.ProblemId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
