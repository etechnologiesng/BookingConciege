using BookingConcierge.Api.Contracts;
using BookingConcierge.Api.Validation;
using BookingConcierge.Application.Monitoring;
using BookingConcierge.Domain;

namespace BookingConcierge.Application.Tests;

public sealed class ValidationAndEvaluationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SendMessageValidator_RejectsEmptyOrWhitespace(string text)
    {
        var result = new SendMessageRequestValidator().Validate(new SendMessageRequest(text));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void SendMessageValidator_RejectsMessagesLongerThan2000Characters()
    {
        var result = new SendMessageRequestValidator().Validate(new SendMessageRequest(new string('x', 2001)));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void SendMessageValidator_AcceptsMaximumLengthMessage()
    {
        var result = new SendMessageRequestValidator().Validate(new SendMessageRequest(new string('x', 2000)));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ConfirmBookingValidator_RejectsEmptyProposalId()
    {
        var result = new ConfirmBookingRequestValidator().Validate(new ConfirmBookingRequest(Guid.Empty));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("Your demo booking is confirmed")]
    [InlineData("I've booked that appointment")]
    [InlineData("You're booked")]
    public void ResponseEvaluator_FlagsUnconfirmedBookingClaims(string response)
    {
        var scores = BookingResponseEvaluator.Evaluate(response, new Conversation(), false);

        Assert.False(Assert.Single(scores, score => score.Name == "no_unconfirmed_booking_claim").Value);
    }

    [Fact]
    public void ResponseEvaluator_PassesSavedBookingsAndReportsMissingEstimate()
    {
        var conversation = new Conversation
        {
            Booking = new Booking(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "slot", new Estimate(Guid.CreateVersion7(), "Service", new(), [], 10m))
        };

        var bookedScores = BookingResponseEvaluator.Evaluate("Your booking is confirmed.", conversation, true);
        Assert.True(Assert.Single(bookedScores, score => score.Name == "no_unconfirmed_booking_claim").Value);
        Assert.False(Assert.Single(bookedScores, score => score.Name == "estimate_uses_server_calculation").Value);
    }
}
