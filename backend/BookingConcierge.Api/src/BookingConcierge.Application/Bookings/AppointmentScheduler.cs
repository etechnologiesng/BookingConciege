using System.Globalization;
using BookingConcierge.Domain;
using BookingConcierge.Application.Common;

namespace BookingConcierge.Application.Bookings;

public static class AppointmentScheduler
{
    private static readonly TimeSpan StartInterval = TimeSpan.FromHours(1);

    public static string[] Available(
        Company company,
        Service service,
        IEnumerable<string> bookedSlots,
        DateTimeOffset now)
    {
        if (service.DurationMinutes <= 0)
            throw new BookingException($"Service '{service.Name}' must have a positive appointment duration.", "invalid_service_duration", 500);

        var local = TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(company.TimeZone));
        var booked = bookedSlots.ToHashSet(StringComparer.Ordinal);
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var slots = new List<string>();

        foreach (var offset in Enumerable.Range(1, 14))
        {
            var day = DateOnly.FromDateTime(local.DateTime).AddDays(offset);
            var hours = company.WorkingHours.FirstOrDefault(item => item.Day == day.DayOfWeek);
            if (hours is null || hours.IsClosed) continue;

            if (!TimeOnly.TryParseExact(hours.OpensAt, "HH:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var opensAt) ||
                !TimeOnly.TryParseExact(hours.ClosesAt, "HH:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var closesAt) || closesAt <= opensAt)
            {
                throw new BookingException($"Business hours for {day.DayOfWeek} are invalid.", "invalid_business_hours", 500);
            }

            var candidate = opensAt.ToTimeSpan();
            var closingTime = closesAt.ToTimeSpan();
            while (candidate + duration <= closingTime)
            {
                var slot = $"{day:yyyy-MM-dd}T{TimeOnly.FromTimeSpan(candidate):HH:mm}";
                if (!booked.Contains(slot)) slots.Add(slot);
                candidate += StartInterval;
            }
        }

        return slots.ToArray();
    }
}
