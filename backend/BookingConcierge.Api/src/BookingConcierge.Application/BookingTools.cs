using System.ComponentModel;

using BookingConcierge.Domain;

namespace BookingConcierge.Application;

public sealed class BookingTools(Company company, Conversation conversation, IBookingStore store)
{
    [Description("Calculate an itemized USD estimate from this company's price list. Ask the customer for every required question configured for the selected service, then pass answers keyed by each question id. Choose a service id from the company catalog.")]
    public Estimate CalculateEstimate(Guid serviceId, Dictionary<string, string>? answers)
    {
        var safeAnswers = answers ?? new Dictionary<string, string>();
        using var activity = BookingTelemetry.ActivitySource.StartActivity("booking.tool.calculate_estimate");
        activity?.SetTag("langfuse.observation.type", "tool");
        activity?.SetTag("booking.service.id", serviceId.ToString());
        activity?.SetTag("booking.question_count", safeAnswers.Count);
        if (conversation.Booking is not null) throw new DemoException("Start a new conversation for another booking.");
        var validation = new CalculateEstimateInputValidator(company)
            .Validate(new CalculateEstimateInput(serviceId, safeAnswers));
        if (!validation.IsValid)
            throw new DemoException(string.Join(" ", validation.Errors.Select(error => error.ErrorMessage)));
        var estimate = EstimateCalculator.Calculate(company, new CalculateEstimateInput(serviceId, safeAnswers));
        BookingTelemetry.EstimateCalculations.Add(1);
        activity?.SetTag("booking.estimate.total", (double)estimate.Total);
        conversation.Estimate = estimate;
        conversation.Proposal = null;
        conversation.Activity.Add(new("calculateEstimate", $"{estimate.ServiceName}: ${estimate.Total:0.00} USD from {company.Name}'s price list."));
        return estimate;
    }

    [Description("Get available appointment start times over the next 14 days, in the company's local timezone. Only offer returned times.")]
    public string[] GetAvailableSlots()
    {
        using var activity = BookingTelemetry.ActivitySource.StartActivity("booking.tool.get_available_slots");
        activity?.SetTag("langfuse.observation.type", "tool");
        var slots = AppointmentScheduler.Available(company, store.BookedSlots(company.Id), DateTimeOffset.UtcNow);
        activity?.SetTag("booking.slots.available_count", slots.Length);
        conversation.Activity.Add(new("getAvailableSlots", $"Checked {company.Name}'s schedule: {slots.Length} available times."));
        return slots;
    }

    [Description("Prepare a booking confirmation card for the latest estimate and the customer's chosen slot. This DOES NOT book anything. The customer must click Confirm demo booking. slot must exactly match an available local time in yyyy-MM-ddTHH:mm format.")]
    public BookingProposal RequestBookingConfirmation(string slot)
    {
        using var activity = BookingTelemetry.ActivitySource.StartActivity("booking.tool.request_booking_confirmation");
        activity?.SetTag("langfuse.observation.type", "tool");
        if (conversation.Booking is not null) throw new DemoException("This conversation is already booked.");
        var estimate = conversation.Estimate ?? throw new DemoException("Calculate an estimate first.");
        if (!AppointmentScheduler.Available(company, store.BookedSlots(company.Id), DateTimeOffset.UtcNow)
                .Contains(slot, StringComparer.Ordinal))
            throw new DemoException("Slot is unavailable. Check availability again.");
        var proposal = new BookingProposal(Guid.CreateVersion7(), slot, estimate);
        activity?.SetTag("booking.proposal.id", proposal.Id.ToString());
        conversation.Proposal = proposal;
        conversation.Activity.Add(new("requestBookingConfirmation", "Prepared a review card. Waiting for customer approval."));
        return proposal;
    }
}
