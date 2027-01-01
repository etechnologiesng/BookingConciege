using BookingConcierge.Domain;

namespace BookingConcierge.Application.Agents;

public interface IBookingAgent
{
    Task<string> Reply(Company company, Conversation conversation, string message, CancellationToken cancellationToken);
}
