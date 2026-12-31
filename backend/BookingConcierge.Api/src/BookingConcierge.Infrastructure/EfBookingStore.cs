using BookingConcierge.Application;
using BookingConcierge.Application.Common;
using BookingConcierge.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BookingConcierge.Infrastructure;

public sealed class EfBookingStore(AppDbContext db) : IBookingStore
{
    public Company[] GetCompanies() => db.Companies.AsNoTracking().OrderBy(company => company.Name).ToArray();

    public Company GetCompany(Guid companyId) =>
        db.Companies.AsNoTracking().FirstOrDefault(company => company.Id == companyId)
        ?? throw new BookingException("Company not found.", "company_not_found", 404);

    public Conversation Load(Guid companyId, Guid conversationId) =>
        db.Conversations.AsNoTracking().FirstOrDefault(conversation =>
            conversation.CompanyId == companyId && conversation.Id == conversationId)
        ?? throw new BookingException("Conversation not found for this company.", "conversation_not_found", 404);

    public void Save(Conversation conversation)
    {
        if (db.Conversations.Any(existing =>
            existing.CompanyId == conversation.CompanyId && existing.Id == conversation.Id))
            db.Conversations.Update(conversation);
        else
            db.Conversations.Add(conversation);
        db.SaveChanges();
    }

    public string[] BookedSlots(Guid companyId) => db.Bookings.AsNoTracking()
        .Where(booking => booking.CompanyId == companyId)
        .Select(booking => booking.Slot)
        .ToArray();

    public bool Confirm(Booking booking, Conversation conversation)
    {
        using var transaction = db.Database.BeginTransaction();
        db.Bookings.Add(booking);
        db.Conversations.Update(conversation);
        try
        {
            db.SaveChanges();
            transaction.Commit();
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            return false;
        }
    }
}
