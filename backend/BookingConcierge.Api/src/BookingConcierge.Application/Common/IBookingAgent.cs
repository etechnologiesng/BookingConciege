using BookingConcierge.Domain;

namespace BookingConcierge.Application.Common;

public interface IBookingAgent
{
    Task<string> Reply(Company company, Conversation conversation, string message, CancellationToken cancellationToken);
}
