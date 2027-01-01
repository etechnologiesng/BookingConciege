using BookingConcierge.Application.Persistence;
using BookingConcierge.Domain;

namespace BookingConcierge.AgentEvaluation.Infrastructure;

public sealed class EvaluationBookingStore : IBookingStore
{
    public Company[] GetCompanies() => [];

    public Company GetCompany(Guid companyId) =>
        throw new InvalidOperationException("Company lookup is not part of these evaluation cases.");

    public Conversation Load(Guid companyId, Guid conversationId) =>
        new() { CompanyId = companyId, Id = conversationId };

    public void Save(Conversation conversation) { }
    public Booking[] GetBookings(Guid companyId) => [];
    public bool Confirm(Booking booking, Conversation conversation) => true;
}
