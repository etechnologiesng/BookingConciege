using BookingConcierge.Domain;

namespace BookingConcierge.Application;

public static class AppointmentScheduler
{
    public static string[] Available(Company company, IEnumerable<string> bookedSlots, DateTimeOffset now)
    {
        var local = TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(company.TimeZone));
        var booked = bookedSlots.ToHashSet(StringComparer.Ordinal);
        return Enumerable.Range(1, 14)
            .Select(offset => DateOnly.FromDateTime(local.DateTime).AddDays(offset))
            .Where(day => day.DayOfWeek != DayOfWeek.Sunday)
            .SelectMany(day => new[] { $"{day:yyyy-MM-dd}T09:00", $"{day:yyyy-MM-dd}T14:00" })
            .Where(slot => !booked.Contains(slot))
            .ToArray();
    }
}
