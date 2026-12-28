using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using TicketGuard.Domain.Orders;

namespace TicketGuard.Infrastructure.Persistence.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.Property(v => v.Phone).HasMaxLength(100);
            builder.Property(v => v.Email).HasMaxLength(200);
            builder.Property(p => p.TotalPrice).HasPrecision(10, 2);
            builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
            // Ticket limit (Z): "how many tickets did this buyer already buy in this event",
            // where the buyer is matched by email OR phone. Two indexes, one for each side of the OR.
            builder.HasIndex(o => new { o.EventId, o.Email });
            builder.HasIndex(o => new { o.EventId, o.Phone });

            builder.HasIndex(o => new { o.EventId, o.HolderId })
            .IsUnique()
            .HasFilter("[HolderId] IS NOT NULL AND [Status] IN ('Pending', 'Processing')");


            builder.HasMany(v => v.Tickets)
                .WithOne(s => s.Order)
                .HasForeignKey(s => s.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(v => v.OrderSeats)
                .WithOne(s => s.Order)
                .HasForeignKey(s => s.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(o => o.Event)
                .WithMany(e => e.Orders)
                .HasForeignKey(o => o.EventId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

}
