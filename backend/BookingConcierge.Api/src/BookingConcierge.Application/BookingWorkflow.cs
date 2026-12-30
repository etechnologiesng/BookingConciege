using BookingConcierge.Domain;

namespace BookingConcierge.Application;

public sealed class BookingWorkflow(IBookingStore store)
{
    public string[] GetAvailableSlots(Company company) =>
        AppointmentScheduler.Available(company, store.BookedSlots(company.Id), DateTimeOffset.UtcNow);

    public Conversation Confirm(Guid companyId, Guid conversationId, Guid proposalId)
    {
        using var activity = BookingTelemetry.ActivitySource.StartActivity("booking.confirm");
        activity?.SetTag("langfuse.observation.type", "chain");
        activity?.SetTag("booking.company.id", companyId.ToString());
        var company = store.GetCompany(companyId);
        var conversation = store.Load(companyId, conversationId);
        if (conversation.Booking is not null)
        {
            if (conversation.Proposal?.Id == proposalId) return conversation;
            throw new DemoException("This conversation already has a booking.", 409);
        }

        var proposal = conversation.Proposal;
        if (proposal is null || proposal.Id != proposalId)
            throw new DemoException("This proposal is no longer current. Ask the agent for a new one.", 409);
        if (!GetAvailableSlots(company).Contains(proposal.Slot, StringComparer.Ordinal))
            throw new DemoException("That time is no longer available. Ask the agent for another slot.", 409);

        var booking = new Booking(Guid.CreateVersion7(), company.Id, conversation.Id, proposal.Slot, proposal.Estimate);
        conversation.Booking = booking;
        conversation.Messages.Add(new("assistant", "Your demo booking is confirmed. No real service has been scheduled."));
        conversation.Activity.Add(new("createBooking", "Customer approved; demo reservation saved."));
        if (!store.Confirm(booking, conversation))
            throw new DemoException("That booking conflicts with an existing reservation. Choose another slot.", 409);
        BookingTelemetry.BookingConfirmations.Add(1);
        return conversation;
    }
}
