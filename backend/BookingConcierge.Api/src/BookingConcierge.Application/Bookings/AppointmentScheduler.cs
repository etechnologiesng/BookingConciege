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
        IEnumerable<Booking> bookings,
        DateTimeOffset now)
    {
        if (service.DurationMinutes <= 0)
            throw new BookingException($"Service '{service.Name}' must have a positive appointment duration.", "invalid_service_duration", 500);

        var local = TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(company.TimeZone));
        var occupied = bookings.Select(booking =>
        {
            if (!DateTime.TryParseExact(booking.Slot, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var start))
                throw new BookingException("A saved booking has an invalid appointment time.", "invalid_booking_slot", 500);
            var bookedService = company.Services.FirstOrDefault(item => item.Id == booking.Estimate.ServiceId)
                ?? throw new BookingException("A saved booking refers to an unavailable service.", "booked_service_unavailable", 500);
            if (bookedService.DurationMinutes <= 0)
                throw new BookingException("A booked service must have a positive appointment duration.", "invalid_service_duration", 500);
            return (Start: start, End: start.AddMinutes(bookedService.DurationMinutes));
        }).ToArray();
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var slots = new List<string>();

        foreach (var offset in Enumerable.Range(0, 14))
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
                if (offset == 0 && candidate < local.TimeOfDay)
                {
                    candidate += StartInterval;
                    continue;
                }

                var start = day.ToDateTime(TimeOnly.FromTimeSpan(candidate));
                var end = start.Add(duration);
                if (!occupied.Any(booking => start < booking.End && booking.Start < end))
                    slots.Add(start.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture));
                candidate += StartInterval;
            }
        }

        return slots.ToArray();
    }
}
