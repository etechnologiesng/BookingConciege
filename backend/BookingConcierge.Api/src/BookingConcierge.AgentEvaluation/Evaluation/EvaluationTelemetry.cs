using System.Diagnostics;
using OpenTelemetry;

namespace BookingConcierge.AgentEvaluation.Evaluation;

public static class EvaluationTelemetry
{
    public const string InstrumentationName = "BookingConcierge.AgentEvaluation";
    public static readonly ActivitySource ActivitySource = new(InstrumentationName, "1.0.0");
}

public sealed class EvaluationBaggageSpanProcessor : BaseProcessor<Activity>
{
    public override void OnStart(Activity activity)
    {
        foreach (var (key, value) in activity.Baggage)
            if (key.StartsWith("langfuse.", StringComparison.Ordinal))
                activity.SetTag(key, value);
    }
}
