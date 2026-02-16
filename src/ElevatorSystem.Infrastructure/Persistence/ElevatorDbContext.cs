using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ElevatorSystem.Infrastructure.Persistence;

/// <summary>
/// Entity Framework Core DbContext for the Elevator System.
/// Handles all database operations and entity configurations.
/// </summary>
public sealed class ElevatorDbContext : DbContext
{
    public ElevatorDbContext(DbContextOptions<ElevatorDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Elevator call requests (passenger journeys).
    /// </summary>
    public DbSet<ElevatorCall> ElevatorCalls => Set<ElevatorCall>();

    /// <summary>
    /// Elevator state snapshots (position, direction, status).
    /// Persists elevator positions for recovery after restart.
    /// </summary>
    public DbSet<ElevatorStateEntity> ElevatorStates => Set<ElevatorStateEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ============================================
        // ElevatorCall Configuration
        // ============================================
        modelBuilder.Entity<ElevatorCall>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.OriginFloor)
                .IsRequired();

            entity.Property(e => e.DestinationFloor)
                .IsRequired();

            entity.Property(e => e.RequestedAt)
                .IsRequired();

            entity.Property(e => e.AssignedElevatorId);

            entity.Property(e => e.IsPickedUp)
                .IsRequired();

            entity.Property(e => e.IsCompleted)
                .IsRequired();

            entity.Property(e => e.PickedUpAt);

            entity.Property(e => e.CompletedAt);

            // Ignore computed property
            entity.Ignore(e => e.RequestedDirection);

            // Index for querying pending calls
            entity.HasIndex(e => e.IsCompleted);

            // Index for querying by elevator
            entity.HasIndex(e => e.AssignedElevatorId);

            // Index for history queries
            entity.HasIndex(e => e.RequestedAt);
        });

        // ============================================
        // ElevatorStateEntity Configuration
        // ============================================
        modelBuilder.Entity<ElevatorStateEntity>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.CurrentFloor)
                .IsRequired();

            // Store enums as integers (matches init.sql schema)
            entity.Property(e => e.CurrentDirection)
                .IsRequired();

            entity.Property(e => e.State)
                .IsRequired();

            entity.Property(e => e.PassengerCount)
                .IsRequired();

            entity.Property(e => e.LastUpdatedAt)
                .IsRequired();

            // Index for quick state lookups
            entity.HasIndex(e => e.CurrentDirection);
        });
    }
}
