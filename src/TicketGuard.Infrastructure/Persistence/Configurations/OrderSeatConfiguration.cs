using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using TicketGuard.Domain.Orders;

namespace TicketGuard.Infrastructure.Persistence.Configurations
{
    public class OrderSeatConfiguration : IEntityTypeConfiguration<OrderSeat>
    {
        public void Configure(EntityTypeBuilder<OrderSeat> builder)
        {
            builder.Property(p => p.Price).HasPrecision(10, 2);
            builder.HasIndex(os => new { os.OrderId, os.EventSeatId }).IsUnique();

            builder.HasOne(os => os.EventSeat)
            .WithMany()
            .HasForeignKey(os => os.EventSeatId)
            .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
