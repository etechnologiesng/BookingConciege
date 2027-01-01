using BookingConcierge.Application;
using BookingConcierge.Application.Bookings;
using BookingConcierge.Application.Common;
using BookingConcierge.Domain;

namespace BookingConcierge.Application.Tests;

public sealed class AppointmentSchedulerTests
{
    [Fact]
    public void Available_OnlyReturnsStartsThatFitServiceDurationBeforeClosing()
    {
        var company = CreateCompany("UTC", [new(DayOfWeek.Tuesday, "09:00", "12:00")]);
        var service = CreateService(durationMinutes: 120);
        var now = new DateTimeOffset(2027, 1, 4, 8, 0, 0, TimeSpan.Zero); // Monday

        var slots = AppointmentScheduler.Available(company, service, [], now);

        Assert.Equal(
            ["2027-01-05T09:00", "2027-01-05T10:00", "2027-01-12T09:00", "2027-01-12T10:00"],
            slots);
    }

    [Fact]
    public void Available_ExcludesBookedSlotsAndClosedDays()
    {
        var service = CreateService(durationMinutes: 60);
        var company = CreateCompany("UTC", [new(DayOfWeek.Wednesday, "10:00", "13:00")]) with { Services = [service] };
        var now = new DateTimeOffset(2027, 1, 4, 8, 0, 0, TimeSpan.Zero); // Monday
        var estimate = new Estimate(service.Id, service.Name, new(), [], 100);
        var booking = new Booking(Guid.CreateVersion7(), company.Id, Guid.CreateVersion7(), "2027-01-06T11:00", estimate);

        var slots = AppointmentScheduler.Available(company, service, [booking], now);

        Assert.Equal(
            ["2027-01-06T10:00", "2027-01-06T12:00", "2027-01-13T10:00", "2027-01-13T11:00", "2027-01-13T12:00"],
            slots);
        Assert.DoesNotContain(slots, slot => slot.StartsWith("2027-01-05", StringComparison.Ordinal));
    }

    [Fact]
    public void Available_ExcludesOverlappingAppointmentsButAllowsAdjacentOnes()
    {
        var bookedService = CreateService(durationMinutes: 120);
        var requestedService = CreateService(durationMinutes: 120);
        var company = CreateCompany("UTC", [new(DayOfWeek.Tuesday, "08:00", "16:00")]) with { Services = [bookedService, requestedService] };
        var now = new DateTimeOffset(2027, 1, 4, 8, 0, 0, TimeSpan.Zero);
        var estimate = new Estimate(bookedService.Id, bookedService.Name, new(), [], 100);
        var booking = new Booking(Guid.CreateVersion7(), company.Id, Guid.CreateVersion7(), "2027-01-05T10:00", estimate);

        var slots = AppointmentScheduler.Available(company, requestedService, [booking], now);

        Assert.Contains("2027-01-05T08:00", slots);
        Assert.DoesNotContain("2027-01-05T09:00", slots);
        Assert.DoesNotContain("2027-01-05T10:00", slots);
        Assert.DoesNotContain("2027-01-05T11:00", slots);
        Assert.Contains("2027-01-05T12:00", slots);
    }

    [Fact]
    public void Available_UsesCompanyLocalDateAndBusinessHours()
    {
        var company = CreateCompany("America/Toronto", [new(DayOfWeek.Monday, "09:00", "11:00")]);
        var service = CreateService(durationMinutes: 60);
        var now = new DateTimeOffset(2027, 1, 4, 4, 0, 0, TimeSpan.Zero); // Sunday 23:00 in Toronto

        var slots = AppointmentScheduler.Available(company, service, [], now);

        Assert.Equal(
            ["2027-01-04T09:00", "2027-01-04T10:00", "2027-01-11T09:00", "2027-01-11T10:00"],
            slots);
    }

    [Fact]
    public void Available_IncludesFutureSlotsTodayAndSkipsStartsThatHavePassed()
    {
        var company = CreateCompany("UTC", [new(DayOfWeek.Monday, "09:00", "12:00")]);
        var service = CreateService(durationMinutes: 60);
        var now = new DateTimeOffset(2027, 1, 4, 9, 30, 0, TimeSpan.Zero);

        var slots = AppointmentScheduler.Available(company, service, [], now);

        Assert.Equal("2027-01-04T10:00", slots[0]);
        Assert.Equal("2027-01-04T11:00", slots[1]);
        Assert.Contains("2027-01-11T09:00", slots);
    }

    [Fact]
    public void Available_RejectsServicesWithoutPositiveDuration()
    {
        var company = CreateCompany("UTC", [new(DayOfWeek.Monday, "09:00", "17:00")]);
        var service = CreateService(durationMinutes: 0);

        var exception = Assert.Throws<BookingException>(() =>
            AppointmentScheduler.Available(company, service, [], DateTimeOffset.UtcNow));

        Assert.Contains("positive appointment duration", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static Company CreateCompany(string timeZone, BusinessHours[] hours) =>
        new(Guid.CreateVersion7(), "Test Company", "Tagline", "Test service company", "Test area", timeZone,
            hours, [], []);

    private static Service CreateService(int durationMinutes) =>
        new(Guid.CreateVersion7(), "Test service", "Service description", 100, durationMinutes, [], []);
}
