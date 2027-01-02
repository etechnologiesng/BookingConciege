using BookingConcierge.Domain;

namespace BookingConcierge.Application.Estimates;

public interface IEstimateService
{
    Estimate Calculate(Company company, Conversation conversation, Guid serviceId, Dictionary<string, string>? answers,
        string customerName, string customerEmail);
}
