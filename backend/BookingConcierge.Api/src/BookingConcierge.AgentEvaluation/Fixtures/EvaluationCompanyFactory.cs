using BookingConcierge.Domain;

namespace BookingConcierge.AgentEvaluation.Fixtures;

public static class EvaluationCompanyFactory
{
    public static Company Create()
    {
        var service = new Service(
            Guid.CreateVersion7(),
            "Standard Home Cleaning",
            "Routine cleaning of main living areas and bedrooms.",
            100m,
            120,
            [
                new ServiceQuestion("bedrooms", "How many bedrooms?", "number", true, 1, 8, 15m, []),
                new ServiceQuestion("condition", "How would you describe the home's condition?", "select", true, null, null, 0,
                    [new ServiceOption("routine", "Routine upkeep", 0), new ServiceOption("deep", "Deep cleaning", 50m)])
            ],
            []);
        var hours = Enum.GetValues<DayOfWeek>()
            .Select(day => day is DayOfWeek.Saturday or DayOfWeek.Sunday
                ? new BusinessHours(day, null, null)
                : new BusinessHours(day, "09:00", "17:00"))
            .ToArray();
        return new Company(Guid.CreateVersion7(), "Northwind Home Care", "A clean home, made simple.",
            "Residential cleaning company for the north Toronto area.", "North Toronto", "America/Toronto",
            hours, [new CompanyPolicy("cancellation", "Cancellation", "Please cancel or reschedule at least 24 hours before your appointment.")], [service]);
    }
}
