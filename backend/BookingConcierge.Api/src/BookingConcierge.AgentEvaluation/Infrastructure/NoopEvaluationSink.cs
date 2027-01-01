using BookingConcierge.Application.Monitoring;

namespace BookingConcierge.AgentEvaluation.Infrastructure;

public sealed class NoopEvaluationSink : ITraceEvaluationSink
{
    public Task SubmitAsync(string traceId, EvaluationScore score, CancellationToken cancellationToken) => Task.CompletedTask;
}
