using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using TicketGuard.Domain.Orders;
using TicketGuard.Domain.Tickets;

namespace TicketGuard.Infrastructure.Persistence.Configurations
{
    public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
    {
        public void Configure(EntityTypeBuilder<Ticket> builder)
        {
            builder.Property(v => v.Code).HasMaxLength(50);
            builder.Property(p => p.Price).HasPrecision(10, 2);

            builder.HasIndex(t => t.Code).IsUnique();

            builder.HasIndex(t => t.EventSeatId).IsUnique();

            builder.HasOne(t => t.EventSeat)
                .WithMany()
                .HasForeignKey(t => t.EventSeatId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
