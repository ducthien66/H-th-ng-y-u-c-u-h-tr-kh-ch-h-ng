using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Support.Infrastructure.Entities;

namespace Support.Infrastructure.Persistence;

public sealed class SupportDbContext(DbContextOptions<SupportDbContext> options) : DbContext(options)
{
    public DbSet<SupportTicket> Tickets => Set<SupportTicket>();
    public DbSet<TicketHistory> TicketHistories => Set<TicketHistory>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        if (Database.IsSqlite())
        {
            configurationBuilder.Properties<DateTimeOffset>()
                .HaveConversion<UtcIsoDateTimeOffsetConverter>();
            configurationBuilder.Properties<DateTimeOffset?>()
                .HaveConversion<NullableUtcIsoDateTimeOffsetConverter>();
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SupportTicket>(entity =>
        {
            entity.ToTable("Tickets");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId).IsRequired().HasMaxLength(100);
            entity.Property(x => x.SenderName).IsRequired().HasMaxLength(150);
            entity.Property(x => x.Title).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Content).IsRequired().HasMaxLength(4000);
            entity.Property(x => x.Category).HasMaxLength(100);
            entity.Property(x => x.AssignedGroup).HasMaxLength(150);
            entity.Property(x => x.Assignee).HasMaxLength(150);
            entity.Property(x => x.Priority).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);

            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.CreatedAt);

            entity.HasMany(x => x.Histories)
                .WithOne(x => x.Ticket)
                .HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TicketHistory>(entity =>
        {
            entity.ToTable("TicketHistories");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.OldStatus).HasConversion<string?>().HasMaxLength(32);
            entity.Property(x => x.NewStatus).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.OldAssignedGroup).HasMaxLength(150);
            entity.Property(x => x.NewAssignedGroup).HasMaxLength(150);
            entity.Property(x => x.OldAssignee).HasMaxLength(150);
            entity.Property(x => x.NewAssignee).HasMaxLength(150);
            entity.Property(x => x.ChangedBy).IsRequired().HasMaxLength(150);
            entity.Property(x => x.Note).HasMaxLength(1000);

            entity.HasIndex(x => x.TicketId);
            entity.HasIndex(x => x.ChangedAt);
        });
    }

    private sealed class UtcIsoDateTimeOffsetConverter()
        : ValueConverter<DateTimeOffset, string>(
            v => v.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            v => DateTimeOffset.Parse(v, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

    private sealed class NullableUtcIsoDateTimeOffsetConverter()
        : ValueConverter<DateTimeOffset?, string?>(
            v => v.HasValue ? v.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) : null,
            v => v != null ? DateTimeOffset.Parse(v, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind) : null);
}
