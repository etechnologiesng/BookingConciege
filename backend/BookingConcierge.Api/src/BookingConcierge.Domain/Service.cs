namespace BookingConcierge.Domain;

public sealed record Service(
    Guid Id,
    string Name,
    string Description,
    decimal BasePrice,
    int DurationMinutes,
    ServiceQuestion[] Questions,
    ServiceFaq[] Faqs);
