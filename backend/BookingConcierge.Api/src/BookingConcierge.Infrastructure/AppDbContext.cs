using System.Text.Json;
using BookingConcierge.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace BookingConcierge.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var company = modelBuilder.Entity<Company>();
        company.ToTable("Companies");
        company.HasKey(item => item.Id);
        company.Property(item => item.Services)
            .HasConversion(
                services => JsonSerializer.Serialize(services, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<Service[]>(json, (JsonSerializerOptions?)null) ?? Array.Empty<Service>())
            .Metadata.SetValueComparer(new ValueComparer<Service[]>(
                (left, right) => ReferenceEquals(left, right) || (left != null && right != null && left.SequenceEqual(right)),
                value => value == null ? 0 : value.Aggregate(0, (hash, service) => HashCode.Combine(hash, service)),
                value => value == null ? Array.Empty<Service>() : value.ToArray()));
        company.Property(item => item.Policies).HasConversion(
                policies => JsonSerializer.Serialize(policies, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<CompanyPolicy[]>(json, (JsonSerializerOptions?)null) ?? Array.Empty<CompanyPolicy>())
            .Metadata.SetValueComparer(new ValueComparer<CompanyPolicy[]>(
                (left, right) => ReferenceEquals(left, right) || (left != null && right != null && left.SequenceEqual(right)),
                value => value == null ? 0 : value.Aggregate(0, (hash, policy) => HashCode.Combine(hash, policy)),
                value => value == null ? Array.Empty<CompanyPolicy>() : value.ToArray()));
        company.Property(item => item.WorkingHours).HasConversion(
                hours => JsonSerializer.Serialize(hours, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<BusinessHours[]>(json, (JsonSerializerOptions?)null) ?? Array.Empty<BusinessHours>())
            .Metadata.SetValueComparer(new ValueComparer<BusinessHours[]>(
                (left, right) => ReferenceEquals(left, right) || (left != null && right != null && left.SequenceEqual(right)),
                value => value == null ? 0 : value.Aggregate(0, (hash, hours) => HashCode.Combine(hash, hours)),
                value => value == null ? Array.Empty<BusinessHours>() : value.ToArray()));

        var conversation = modelBuilder.Entity<Conversation>();
        conversation.ToTable("Conversations");
        conversation.HasKey(item => new { item.CompanyId, item.Id });
        conversation.Property(item => item.OwnerTokenHash).HasMaxLength(64).IsRequired();
        conversation.Property(item => item.Messages).HasConversion(
            messages => JsonSerializer.Serialize(messages, (JsonSerializerOptions?)null),
            json => JsonSerializer.Deserialize<List<Message>>(json, (JsonSerializerOptions?)null) ?? new List<Message>());
        conversation.Property(item => item.Activity).HasConversion(
            activity => JsonSerializer.Serialize(activity, (JsonSerializerOptions?)null),
            json => JsonSerializer.Deserialize<List<ToolActivity>>(json, (JsonSerializerOptions?)null) ?? new List<ToolActivity>());
        conversation.Property(item => item.Estimate).HasConversion(
            estimate => estimate == null ? null : JsonSerializer.Serialize(estimate, (JsonSerializerOptions?)null),
            json => json == null ? null : JsonSerializer.Deserialize<Estimate>(json, (JsonSerializerOptions?)null));
        conversation.Property(item => item.Proposal).HasConversion(
            proposal => proposal == null ? null : JsonSerializer.Serialize(proposal, (JsonSerializerOptions?)null),
            json => json == null ? null : JsonSerializer.Deserialize<BookingProposal>(json, (JsonSerializerOptions?)null));
        conversation.Property(item => item.Booking).HasConversion(
            booking => booking == null ? null : JsonSerializer.Serialize(booking, (JsonSerializerOptions?)null),
            json => json == null ? null : JsonSerializer.Deserialize<Booking>(json, (JsonSerializerOptions?)null));

        var booking = modelBuilder.Entity<Booking>();
        booking.ToTable("Bookings");
        booking.HasKey(item => item.Id);
        booking.HasIndex(item => new { item.CompanyId, item.Slot }).IsUnique();
        booking.HasIndex(item => new { item.CompanyId, item.ConversationId }).IsUnique();
        booking.Property(item => item.Estimate).HasConversion(
            estimate => JsonSerializer.Serialize(estimate, (JsonSerializerOptions?)null),
            json => JsonSerializer.Deserialize<Estimate>(json, (JsonSerializerOptions?)null)!);
    }
}
