using BookingConcierge.Application;
using BookingConcierge.Application.Common;
using BookingConcierge.Application.Estimates;
using BookingConcierge.Domain;

namespace BookingConcierge.Application.Tests;

public sealed class EstimateServiceTests
{
    [Fact]
    public void Calculate_ValidatesAndStoresItemizedEstimateAndClearsOldProposal()
    {
        var service = CreateService();
        var company = CreateCompany(service);
        var conversation = new Conversation { CompanyId = company.Id };
        conversation.Proposal = new BookingProposal(Guid.CreateVersion7(), "slot", null!);

        var estimate = new EstimateService().Calculate(company, conversation, service.Id,
            new Dictionary<string, string> { ["bedrooms"] = "2", ["condition"] = "deep" }, CustomerName, CustomerEmail);

        Assert.Equal(175m, estimate.Total);
        Assert.Equal(3, estimate.Items.Length);
        Assert.Equal("Base service", estimate.Items[0].Label);
        Assert.Equal(50m, estimate.Items[1].Amount);
        Assert.Equal(25m, estimate.Items[2].Amount);
        Assert.Same(estimate, conversation.Estimate);
        Assert.Null(conversation.Proposal);
        Assert.Equal("calculateEstimate", Assert.Single(conversation.Activity).Name);
    }

    [Fact]
    public void Calculate_RejectsMissingRequiredAndUnknownAnswers()
    {
        var service = CreateService();
        var company = CreateCompany(service);

        var exception = Assert.Throws<BookingException>(() =>
            new EstimateService().Calculate(company, new Conversation(), service.Id,
                new Dictionary<string, string> { ["other"] = "value" }, CustomerName, CustomerEmail));

        Assert.Equal("validation_failed", exception.Code);
        Assert.Contains("Answers[bedrooms]", exception.Errors!.Keys);
        Assert.Contains("Answers[other]", exception.Errors.Keys);
    }

    [Fact]
    public void Calculate_RejectsOutOfRangeNumbersAndUnsupportedSelectValues()
    {
        var service = CreateService();
        var company = CreateCompany(service);
        var answers = new Dictionary<string, string> { ["bedrooms"] = "8", ["condition"] = "unknown" };

        var exception = Assert.Throws<BookingException>(() =>
            new EstimateService().Calculate(company, new Conversation(), service.Id, answers, CustomerName, CustomerEmail));

        Assert.Equal("validation_failed", exception.Code);
        Assert.Contains("Answers[bedrooms]", exception.Errors!.Keys);
        Assert.Contains("Answers[condition]", exception.Errors.Keys);
    }

    [Fact]
    public void Calculate_RejectsServiceFromAnotherCompanyAndBookedConversation()
    {
        var service = CreateService();
        var company = CreateCompany(service);
        var otherCompany = CreateCompany(CreateService());
        var estimateService = new EstimateService();

        var unknownService = Assert.Throws<BookingException>(() =>
            estimateService.Calculate(company, new Conversation(), otherCompany.Services[0].Id, new(), CustomerName, CustomerEmail));
        Assert.Equal("validation_failed", unknownService.Code);

        var booked = new Conversation { Booking = new Booking(Guid.CreateVersion7(), company.Id,
            Guid.CreateVersion7(), "slot", new Estimate(service.Id, service.Name, new(), [], 100m)) };
        var alreadyBooked = Assert.Throws<BookingException>(() =>
            estimateService.Calculate(company, booked, service.Id, new(), CustomerName, CustomerEmail));
        Assert.Equal("already_booked", alreadyBooked.Code);
    }

    private static Company CreateCompany(Service service) =>
        new(Guid.CreateVersion7(), "Test Company", "Tagline", "Description", "Area", "UTC", [], [], [service]);

    private const string CustomerName = "Alex Customer";
    private const string CustomerEmail = "alex@example.com";

    private static Service CreateService() => new(Guid.CreateVersion7(), "Cleaning", "Home cleaning", 100m, 60,
        [new("bedrooms", "Bedrooms", "number", true, 1m, 5m, 25m, []),
         new("condition", "Condition", "select", true, null, null, 0m,
             [new("standard", "Standard", 0m), new("deep", "Deep", 25m)])], []);
}
