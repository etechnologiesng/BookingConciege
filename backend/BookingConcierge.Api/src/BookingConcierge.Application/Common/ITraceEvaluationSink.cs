namespace BookingConcierge.Application.Common;

public interface ITraceEvaluationSink
{
    Task SubmitAsync(string traceId, EvaluationScore score, CancellationToken cancellationToken);
}
