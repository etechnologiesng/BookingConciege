namespace BookingConcierge.Domain;

public sealed record Booking(Guid Id, Guid CompanyId, Guid ConversationId, string Slot, Estimate Estimate);
