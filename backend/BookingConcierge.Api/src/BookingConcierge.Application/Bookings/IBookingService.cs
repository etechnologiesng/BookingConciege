using BookingConcierge.Domain;
using BookingConcierge.Application.Common;

namespace BookingConcierge.Application.Bookings;

public interface IBookingService
{
    string[] GetAvailableSlots(Company company, Conversation conversation);
    BookingProposal RequestConfirmation(Company company, Conversation conversation, string slot);
    Conversation Confirm(Guid companyId, Guid conversationId, Guid proposalId);
}
