using Microsoft.EntityFrameworkCore;
using TicketGuard.Domain;
using TicketGuard.Domain.Events;
using TicketGuard.Domain.Orders;
using TicketGuard.Domain.Tickets;
using TicketGuard.Domain.Venues;

namespace TicketGuard.Infrastructure.Persistence;

public class TicketGuardDbContext(DbContextOptions<TicketGuardDbContext> options, TimeProvider timeProvider) : DbContext(options)
{
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<EventSectionPrice> EventSectionPrices => Set<EventSectionPrice>();
    public DbSet<EventSeat> EventSeats => Set<EventSeat>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderSeat> OrderSeats => Set<OrderSeat>();
    public DbSet<Ticket> Tickets => Set<Ticket>();

    public override int SaveChanges()
    {
        AddTimestamps();
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        AddTimestamps();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void AddTimestamps()
    {
        var now = timeProvider.GetUtcNow();

        foreach (var auditableEntity in ChangeTracker.Entries<IAuditable>())
        {
            if (auditableEntity.State == EntityState.Added)
            {
                auditableEntity.Entity.CreatedAt = now;
                auditableEntity.Entity.UpdatedAt = now;
            }

            if (auditableEntity.State == EntityState.Modified)
            {
                auditableEntity.Property(nameof(IAuditable.CreatedAt)).IsModified = false;
                auditableEntity.Entity.UpdatedAt = now;
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Picks up every IEntityTypeConfiguration class in this project (the Configurations folder).
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TicketGuardDbContext).Assembly);
    }
}
