using BookingConcierge.Domain;
using BookingConcierge.Application.Common;
using BookingConcierge.Application.Monitoring;
using BookingConcierge.Application.Persistence;

namespace BookingConcierge.Application.Bookings;

public sealed class BookingService(IBookingStore store) : IBookingService
{
    public string[] GetAvailableSlots(Company company, Conversation conversation)
    {
        var estimate = conversation.Estimate ?? throw new BookingException(
            "Calculate an estimate before checking appointment times.", "estimate_required");
        var service = FindService(company, estimate.ServiceId);
        var slots = AppointmentScheduler.Available(company, service, store.GetBookings(company.Id), DateTimeOffset.UtcNow);
        conversation.Activity.Add(new("getAvailableSlots", $"Checked {company.Name}'s schedule: {slots.Length} available times."));
        return slots;
    }

    public BookingProposal RequestConfirmation(Company company, Conversation conversation, string slot)
    {
        if (conversation.Booking is not null)
            throw new BookingException("This conversation is already booked.", "already_booked", 409);
        var estimate = conversation.Estimate ?? throw new BookingException("Calculate an estimate first.", "estimate_required");
        var service = FindService(company, estimate.ServiceId);
        if (!AppointmentScheduler.Available(company, service, store.GetBookings(company.Id), DateTimeOffset.UtcNow)
                .Contains(slot, StringComparer.Ordinal))
            throw new BookingException("Slot is unavailable. Check availability again.", "slot_unavailable", 409);

        var proposal = new BookingProposal(Guid.CreateVersion7(), slot, estimate);
        conversation.Proposal = proposal;
        conversation.Activity.Add(new("requestBookingConfirmation", "Prepared a review card. Waiting for customer approval."));
        return proposal;
    }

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
            throw new BookingException("This conversation already has a booking.", "already_booked", 409);
        }

        var proposal = conversation.Proposal;
        if (proposal is null || proposal.Id != proposalId)
            throw new BookingException("This proposal is no longer current. Ask the agent for a new one.", "proposal_expired", 409);
        var service = FindService(company, proposal.Estimate.ServiceId);
        if (!AppointmentScheduler.Available(company, service, store.GetBookings(company.Id), DateTimeOffset.UtcNow)
                .Contains(proposal.Slot, StringComparer.Ordinal))
            throw new BookingException("That time is no longer available. Ask the agent for another slot.", "slot_unavailable", 409);

        var booking = new Booking(Guid.CreateVersion7(), company.Id, conversation.Id, proposal.Slot, proposal.Estimate);
        conversation.Booking = booking;
        conversation.Messages.Add(new("assistant", "Your demo booking is confirmed. No real service has been scheduled."));
        conversation.Activity.Add(new("createBooking", "Customer approved; demo reservation saved."));
        if (!store.Confirm(booking, conversation))
            throw new BookingException("That booking conflicts with an existing reservation. Choose another slot.", "booking_conflict", 409);
        BookingTelemetry.BookingConfirmations.Add(1);
        return conversation;
    }

    private static Service FindService(Company company, Guid serviceId) =>
        company.Services.FirstOrDefault(item => item.Id == serviceId)
        ?? throw new BookingException("The service is no longer available.", "service_unavailable", 409);
}
