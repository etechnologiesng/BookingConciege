using BookingConcierge.Domain;

namespace BookingConcierge.Application.Common;

public interface IBookingStore
{
    Company[] GetCompanies();
    Company GetCompany(Guid companyId);
    Conversation Load(Guid companyId, Guid conversationId);
    void Save(Conversation conversation);
    string[] BookedSlots(Guid companyId);
    bool Confirm(Booking booking, Conversation conversation);
}
