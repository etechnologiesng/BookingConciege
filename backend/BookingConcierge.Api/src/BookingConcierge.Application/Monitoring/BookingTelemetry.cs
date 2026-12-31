using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace BookingConcierge.Application.Monitoring;

public static class BookingTelemetry
{
    public const string InstrumentationName = "BookingConcierge";
    public static readonly ActivitySource ActivitySource = new(InstrumentationName, "1.0.0");
    public static readonly Meter Meter = new(InstrumentationName, "1.0.0");

    public static readonly Counter<long> AgentReplies = Meter.CreateCounter<long>("booking.agent.replies");
    public static readonly Counter<long> AgentFailures = Meter.CreateCounter<long>("booking.agent.failures");
    public static readonly Histogram<double> AgentDuration = Meter.CreateHistogram<double>("booking.agent.duration", "ms");
    public static readonly Counter<long> EstimateCalculations = Meter.CreateCounter<long>("booking.estimates.calculated");
    public static readonly Counter<long> BookingConfirmations = Meter.CreateCounter<long>("booking.confirmations");
    public static readonly Counter<long> EvaluationScores = Meter.CreateCounter<long>("booking.evaluation.scores");
}
