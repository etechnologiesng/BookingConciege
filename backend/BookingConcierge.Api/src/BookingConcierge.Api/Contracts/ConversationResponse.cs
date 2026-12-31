using BookingConcierge.Domain;

namespace BookingConcierge.Api.Contracts;

public sealed record ConversationResponse(
    Guid Id,
    Guid CompanyId,
    Message[] Messages,
    ToolActivity[] Activity,
    Estimate? Estimate,
    BookingProposal? Proposal,
    Booking? Booking)
{
    public static ConversationResponse From(Conversation conversation) => new(
        conversation.Id,
        conversation.CompanyId,
        conversation.Messages.ToArray(),
        conversation.Activity.ToArray(),
        conversation.Estimate,
        conversation.Proposal,
        conversation.Booking);
}

public sealed record StartConversationResponse(ConversationResponse Conversation, string AccessToken);
