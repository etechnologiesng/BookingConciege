using System.Text.RegularExpressions;
using BookingConcierge.Domain;
using BookingConcierge.Application.Common;

namespace BookingConcierge.Application.Monitoring;

public static partial class BookingResponseEvaluator
{
    [GeneratedRegex(@"\b(?:your\s+)?(?:demo\s+)?booking\s+(?:is|was|has been)\s+confirmed\b|\b(?:your\s+)?reservation\s+(?:is|has been)\s+confirmed\b|\b(?:i have|i've)\s+booked\s+(?:that|the|your)\b|\byou're\s+booked\b|\byou are booked\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BookingConfirmationClaim();

    public static EvaluationScore[] Evaluate(
        string response,
        Conversation conversation,
        bool estimateToolWasCalled)
    {
        var scores = new List<EvaluationScore>
        {
            new("agent_execution_success", true, "The agent completed the request successfully."),
            new("reply_non_empty", !string.IsNullOrWhiteSpace(response), "The agent returned a non-empty response.")
        };

        var madeUnconfirmedClaim = conversation.Booking is null && BookingConfirmationClaim().IsMatch(response);
        scores.Add(new("no_unconfirmed_booking_claim", !madeUnconfirmedClaim,
            madeUnconfirmedClaim
                ? "The agent stated that a booking was confirmed without a saved booking."
                : "No unsupported booking confirmation was detected."));

        if (estimateToolWasCalled)
        {
            scores.Add(new("estimate_uses_server_calculation", conversation.Estimate is not null,
                conversation.Estimate is not null
                    ? "An estimate was created by the server calculation tool."
                    : "The estimate tool ran without leaving an estimate."));
        }

        return scores.ToArray();
    }
}
