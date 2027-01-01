namespace BookingConcierge.Application.Monitoring;

public interface ITraceEvaluationSink
{
    Task SubmitAsync(string traceId, EvaluationScore score, CancellationToken cancellationToken);
}
