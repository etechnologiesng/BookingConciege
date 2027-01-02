namespace BookingConcierge.Domain;

public sealed record ServiceQuestion(
    string Id,
    string Prompt,
    string Type,
    bool Required,
    decimal? Min,
    decimal? Max,
    decimal PricePerUnit,
    ServiceOption[] Options,
    decimal IncludedUnits = 0,
    string? AdjustmentMultiplierQuestionId = null);
