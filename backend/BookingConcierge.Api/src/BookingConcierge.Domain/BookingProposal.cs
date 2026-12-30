namespace BookingConcierge.Domain;

public sealed record BookingProposal(Guid Id, string Slot, Estimate Estimate);
