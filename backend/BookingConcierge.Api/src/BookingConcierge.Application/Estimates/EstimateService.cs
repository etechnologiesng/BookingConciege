using BookingConcierge.Domain;
using BookingConcierge.Application.Common;
using BookingConcierge.Application.Monitoring;

namespace BookingConcierge.Application.Estimates;

public sealed class EstimateService : IEstimateService
{
    public Estimate Calculate(Company company, Conversation conversation, Guid serviceId, Dictionary<string, string>? answers,
        string customerName, string customerEmail)
    {
        if (conversation.Booking is not null)
            throw new BookingException("Start a new conversation for another booking.", "already_booked", 409);

        var safeAnswers = answers ?? new Dictionary<string, string>();
        var input = new CalculateEstimateInput(serviceId, safeAnswers, customerName, customerEmail);
        var validation = new CalculateEstimateInputValidator(company).Validate(input);
        if (!validation.IsValid)
            throw BookingException.Validation(validation.Errors
                .Select(error => new KeyValuePair<string, string[]>(error.PropertyName, [error.ErrorMessage]))
                .GroupBy(error => error.Key)
                .ToDictionary(group => group.Key, group => group.SelectMany(error => error.Value).ToArray()));

        using var activity = BookingTelemetry.ActivitySource.StartActivity("booking.tool.calculate_estimate");
        activity?.SetTag("langfuse.observation.type", "tool");
        activity?.SetTag("booking.service.id", serviceId.ToString());
        activity?.SetTag("booking.question_count", safeAnswers.Count);
        var estimate = EstimateCalculator.Calculate(company, input);
        BookingTelemetry.EstimateCalculations.Add(1);
        activity?.SetTag("booking.estimate.total", (double)estimate.Total);
        conversation.Estimate = estimate;
        conversation.Proposal = null;
        conversation.Activity.Add(new("calculateEstimate", $"{estimate.ServiceName}: ${estimate.Total:0.00} USD from {company.Name}'s price list."));
        return estimate;
    }
}
