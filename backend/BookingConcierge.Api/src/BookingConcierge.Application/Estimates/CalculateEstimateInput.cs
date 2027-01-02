namespace BookingConcierge.Application.Estimates;

public sealed record CalculateEstimateInput(
    Guid ServiceId,
    Dictionary<string, string> Answers,
    string CustomerName,
    string CustomerEmail);
