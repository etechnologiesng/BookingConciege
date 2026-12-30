namespace BookingConcierge.Application;

public sealed record CalculateEstimateInput(Guid ServiceId, Dictionary<string, string> Answers);
