namespace BookingConcierge.Api.Contracts;

public sealed record SendMessageRequest(string Text);
public sealed record ConfirmBookingRequest(Guid ProposalId);
