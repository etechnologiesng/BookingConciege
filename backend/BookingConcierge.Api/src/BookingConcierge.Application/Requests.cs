namespace BookingConcierge.Application;

public sealed record SendMessageRequest(string Text);
public sealed record ConfirmBookingRequest(Guid ProposalId);
