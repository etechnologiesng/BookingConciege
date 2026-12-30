namespace BookingConcierge.Application;

public interface ITraceEvaluationSink
{
    Task SubmitAsync(string traceId, EvaluationScore score, CancellationToken cancellationToken);
}
