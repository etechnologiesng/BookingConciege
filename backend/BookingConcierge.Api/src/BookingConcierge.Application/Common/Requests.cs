namespace BookingConcierge.Application.Common;

public sealed record SendMessageRequest(string Text);
public sealed record ConfirmBookingRequest(Guid ProposalId);
