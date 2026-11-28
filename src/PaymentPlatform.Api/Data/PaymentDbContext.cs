using Microsoft.EntityFrameworkCore;
using PaymentPlatform.Api.Models;

namespace PaymentPlatform.Api.Data;

public sealed class PaymentDbContext(DbContextOptions<PaymentDbContext> options) : DbContext(options)
{
    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();
    public DbSet<RefundRecord> Refunds => Set<RefundRecord>();
    public DbSet<DisputeRecord> Disputes => Set<DisputeRecord>();
    public DbSet<WebhookEventRecord> WebhookEvents => Set<WebhookEventRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PaymentRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.StripePaymentIntentId).IsUnique();
            e.Property(x => x.StripePaymentIntentId).HasMaxLength(100).IsRequired();
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.Property(x => x.Status).HasMaxLength(50).IsRequired();
            e.Property(x => x.CustomerEmail).HasMaxLength(320);
            e.HasMany(x => x.Refunds).WithOne(x => x.Payment)
                .HasForeignKey(x => x.PaymentRecordId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RefundRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.StripeRefundId).IsUnique();
            e.Property(x => x.StripeRefundId).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasMaxLength(50).IsRequired();
        });
        modelBuilder.Entity<DisputeRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.StripeDisputeId).IsUnique();
            e.Property(x => x.StripeDisputeId).HasMaxLength(100).IsRequired();
        });
        modelBuilder.Entity<WebhookEventRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasMaxLength(100);
            e.Property(x => x.EventType).HasMaxLength(150).IsRequired();
        });
    }
}