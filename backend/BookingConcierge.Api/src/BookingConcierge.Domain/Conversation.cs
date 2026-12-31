namespace BookingConcierge.Domain;

public sealed class Conversation
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CompanyId { get; set; }
    public string OwnerTokenHash { get; set; } = string.Empty;
    public List<Message> Messages { get; set; } = [];
    public List<ToolActivity> Activity { get; set; } = [];
    public Estimate? Estimate { get; set; }
    public BookingProposal? Proposal { get; set; }
    public Booking? Booking { get; set; }
}
