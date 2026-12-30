namespace BookingConcierge.Domain;

public sealed record Service(
    Guid Id,
    string Name,
    string Description,
    decimal BasePrice,
    ServiceQuestion[] Questions,
    ServiceFaq[] Faqs);
