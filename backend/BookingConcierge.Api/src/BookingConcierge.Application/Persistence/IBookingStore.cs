using BookingConcierge.Domain;

namespace BookingConcierge.Application.Persistence;

public interface IBookingStore
{
    Company[] GetCompanies();
    Company GetCompany(Guid companyId);
    Conversation Load(Guid companyId, Guid conversationId);
    void Save(Conversation conversation);
    Booking[] GetBookings(Guid companyId);
    bool Confirm(Booking booking, Conversation conversation);
}
