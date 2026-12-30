namespace BookingConcierge.Domain;

public sealed record Company(
    Guid Id,
    string Name,
    string Tagline,
    string Description,
    string Area,
    string TimeZone,
    BusinessHours[] WorkingHours,
    CompanyPolicy[] Policies,
    Service[] Services);
