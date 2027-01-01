using System.Globalization;
using BookingConcierge.Application.Common;
using BookingConcierge.Domain;
using BookingConcierge.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BookingConcierge.Api.Infrastructure;

public static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(this WebApplication app)
    {
        var dashboard = app.MapGroup("/api/companies/{companyId:guid}/dashboard").RequireRateLimiting("demo");
        dashboard.MapGet("/", async (Guid companyId, AppDbContext db, CancellationToken cancellationToken) =>
        {
            if (!await db.Companies.AnyAsync(company => company.Id == companyId, cancellationToken))
                return Results.NotFound();

            var conversations = await db.Conversations.AsNoTracking()
                .Where(conversation => conversation.CompanyId == companyId && conversation.Estimate != null)
                .ToArrayAsync(cancellationToken);
            var bookings = await db.Bookings.AsNoTracking()
                .Where(booking => booking.CompanyId == companyId)
                .OrderBy(booking => booking.Slot)
                .ToArrayAsync(cancellationToken);

            // Conversation answers and messages remain private to their access-token holder.
            return Results.Ok(new
            {
                estimates = conversations.Select(conversation => new
                {
                    id = conversation.Id,
                    serviceName = conversation.Estimate!.ServiceName,
                    total = conversation.Estimate.Total
                }),
                bookings = bookings.Select(booking => new
                {
                    booking.Id,
                    booking.Slot,
                    serviceName = booking.Estimate.ServiceName,
                    total = booking.Estimate.Total
                })
            });
        });

        dashboard.MapPost("/services", async (Guid companyId, NewService input, AppDbContext db,
            BookingRequestGate gate, CancellationToken cancellationToken) =>
        {
            if (!ValidText(input.Name, 120) || !ValidText(input.Description, 1000) ||
                input.BasePrice < 0 || input.BasePrice > 1000000 || input.DurationMinutes is < 1 or > 1440)
                return Invalid("Enter a service name, description, non-negative price, and duration between 1 and 1440 minutes.");

            return await ChangeCompany(companyId, db, gate, cancellationToken, company =>
            {
                var service = new Service(Guid.CreateVersion7(), input.Name!.Trim(), input.Description!.Trim(),
                    input.BasePrice, input.DurationMinutes, [], []);
                return company with { Services = [.. company.Services, service] };
            });
        });

        dashboard.MapPost("/services/{serviceId:guid}/questions", async (Guid companyId, Guid serviceId,
            NewQuestion input, AppDbContext db, BookingRequestGate gate, CancellationToken cancellationToken) =>
        {
            if (!ValidText(input.Prompt, 300) || input.Type is not ("text" or "number") ||
                input.PricePerUnit < 0 || input.PricePerUnit > 1000000 ||
                (input.Type == "number" && (input.Min is null || input.Max is null || input.Min < 0 || input.Max > 1000000 || input.Max < input.Min)) ||
                (input.Type == "text" && input.PricePerUnit != 0))
                return Invalid("Enter a question and valid pricing and bounds. Number questions require a non-negative minimum and maximum.");

            return await ChangeCompany(companyId, db, gate, cancellationToken, company =>
            {
                var service = company.Services.FirstOrDefault(item => item.Id == serviceId)
                    ?? throw new BookingException("Service not found.", "service_not_found", 404);
                var question = new ServiceQuestion(Guid.CreateVersion7().ToString(), input.Prompt!.Trim(),
                    input.Type!, input.Required, input.Type == "number" ? input.Min : null,
                    input.Type == "number" ? input.Max : null, input.PricePerUnit, []);
                return company with
                {
                    Services = company.Services.Select(item => item.Id == serviceId
                        ? service with { Questions = [.. service.Questions, question] } : item).ToArray()
                };
            });
        });

        dashboard.MapPut("/company", async (Guid companyId, CompanySettings input, AppDbContext db,
            BookingRequestGate gate, CancellationToken cancellationToken) =>
        {
            if (!ValidText(input.Name, 120) || !ValidText(input.Tagline, 200) ||
                !ValidText(input.Description, 2000) || !ValidText(input.Area, 200) ||
                input.WorkingHours is null || input.WorkingHours.Length != 7 ||
                input.WorkingHours.Any(hours => hours is null || (int)hours.Day is < 0 or > 6 ||
                    !ValidHours(hours)) ||
                input.WorkingHours.Select(hours => hours.Day).Distinct().Count() != 7 ||
                input.Policies is null || input.Policies.Length > 30 ||
                input.Policies.Any(policy => policy is null || !ValidText(policy.Title, 120) ||
                    !ValidText(policy.Description, 1000)))
                return Invalid("Check the company details, policies, and all seven days of working hours.");

            return await ChangeCompany(companyId, db, gate, cancellationToken, company => company with
            {
                Name = input.Name!.Trim(),
                Tagline = input.Tagline!.Trim(),
                Description = input.Description!.Trim(),
                Area = input.Area!.Trim(),
                WorkingHours = input.WorkingHours,
                Policies = input.Policies.Select(policy => new CompanyPolicy(
                    string.IsNullOrWhiteSpace(policy.Id) ? Guid.CreateVersion7().ToString() : policy.Id,
                    policy.Title.Trim(), policy.Description.Trim())).ToArray()
            });
        });
    }

    private static async Task<IResult> ChangeCompany(Guid companyId, AppDbContext db, BookingRequestGate gate,
        CancellationToken cancellationToken, Func<Company, Company> change)
    {
        if (!await gate.Semaphore.WaitAsync(0, cancellationToken))
            throw new BookingException("Another demo request is running. Please try again shortly.", "request_in_progress", 409);
        try
        {
            var company = await db.Companies.SingleOrDefaultAsync(item => item.Id == companyId, cancellationToken);
            if (company is null) return Results.NotFound();
            var updated = change(company);
            db.Entry(company).CurrentValues.SetValues(updated);
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(updated);
        }
        finally { gate.Semaphore.Release(); }
    }

    private static bool ValidText(string? value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength;

    private static bool ValidHours(BusinessHours hours)
    {
        if (hours.OpensAt is null && hours.ClosesAt is null) return true;
        return TimeOnly.TryParseExact(hours.OpensAt, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var opens)
            && TimeOnly.TryParseExact(hours.ClosesAt, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var closes)
            && opens < closes;
    }

    private static IResult Invalid(string detail) => Results.Problem(statusCode: 400, title: "Invalid dashboard input", detail: detail);

    public sealed record NewService(string? Name, string? Description, decimal BasePrice, int DurationMinutes);
    public sealed record NewQuestion(string? Prompt, string? Type, bool Required, decimal? Min, decimal? Max, decimal PricePerUnit);
    public sealed record CompanySettings(string? Name, string? Tagline, string? Description, string? Area,
        BusinessHours[]? WorkingHours, CompanyPolicy[]? Policies);
}
