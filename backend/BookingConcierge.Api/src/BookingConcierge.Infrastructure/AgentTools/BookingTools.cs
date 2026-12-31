using System.ComponentModel;

using BookingConcierge.Domain;
using BookingConcierge.Application.Bookings;
using BookingConcierge.Application.Estimates;
using BookingConcierge.Application.Monitoring;

namespace BookingConcierge.Infrastructure.AgentTools;

public sealed class BookingTools(Company company, Conversation conversation, IEstimateService estimates, IBookingService bookings)
{
    [Description("Calculate an itemized USD estimate from this company's price list. Ask the customer for every required question configured for the selected service, then pass answers keyed by each question id. Choose a service id from the company catalog.")]
    public Estimate CalculateEstimate(Guid serviceId, Dictionary<string, string>? answers)
    {
        return estimates.Calculate(company, conversation, serviceId, answers);
    }

    [Description("After calculating an estimate, get appointment start times that fit the estimated service duration within the company's business hours over the next 14 days. Only offer returned times.")]
    public string[] GetAvailableSlots()
    {
        using var activity = BookingTelemetry.ActivitySource.StartActivity("booking.tool.get_available_slots");
        activity?.SetTag("langfuse.observation.type", "tool");
        var slots = bookings.GetAvailableSlots(company, conversation);
        activity?.SetTag("booking.slots.available_count", slots.Length);
        return slots;
    }

    [Description("Prepare a booking confirmation card for the latest estimate and the customer's chosen slot. This DOES NOT book anything. The customer must click Confirm demo booking. slot must exactly match an available local time in yyyy-MM-ddTHH:mm format.")]
    public BookingProposal RequestBookingConfirmation(string slot)
    {
        using var activity = BookingTelemetry.ActivitySource.StartActivity("booking.tool.request_booking_confirmation");
        activity?.SetTag("langfuse.observation.type", "tool");
        var proposal = bookings.RequestConfirmation(company, conversation, slot);
        activity?.SetTag("booking.proposal.id", proposal.Id.ToString());
        return proposal;
    }
}
