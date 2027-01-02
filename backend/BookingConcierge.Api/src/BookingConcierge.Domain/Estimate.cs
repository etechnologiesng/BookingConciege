namespace BookingConcierge.Domain;

public sealed record Estimate(
    Guid ServiceId,
    string ServiceName,
    Dictionary<string, string> Answers,
    LineItem[] Items,
    decimal Total,
    string? CustomerName = null,
    string? CustomerEmail = null);
