using BookingConcierge.Api.Contracts;
using BookingConcierge.Api.Infrastructure;
using BookingConcierge.Domain;

namespace BookingConcierge.Application.Tests;

public sealed class EstimatePdfTests
{
    [Fact]
    public void Create_ReturnsPdfContainingServiceItemsAndTotal()
    {
        var estimate = new Estimate(Guid.CreateVersion7(), "Home Cleaning", new(),
            [new("Base service", 100m), new("2 bedrooms", 50m)], 150m);

        var pdf = EstimatePdf.Create("Test Company", estimate);
        var text = System.Text.Encoding.ASCII.GetString(pdf);

        Assert.StartsWith("%PDF-1.4", text);
        Assert.Contains("Test Company", text);
        Assert.Contains("Home Cleaning", text);
        Assert.Contains("2 bedrooms: $50.00 USD", text);
        Assert.Contains("Total: $150.00 USD", text);
        Assert.EndsWith("%%EOF", text);
    }

    [Fact]
    public void ConversationResponse_IncludesPdfUrlOnlyWhenEstimateExists()
    {
        var conversation = new Conversation { CompanyId = Guid.CreateVersion7() };

        Assert.Null(ConversationResponse.From(conversation).EstimatePdfUrl);

        conversation.Estimate = new Estimate(Guid.CreateVersion7(), "Cleaning", new(), [], 100m);
        var response = ConversationResponse.From(conversation);

        Assert.Equal($"/api/companies/{conversation.CompanyId}/conversations/{conversation.Id}/estimate.pdf", response.EstimatePdfUrl);
    }
}
