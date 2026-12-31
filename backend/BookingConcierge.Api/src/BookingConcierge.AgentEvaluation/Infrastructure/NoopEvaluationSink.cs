using BookingConcierge.Application.Common;

namespace BookingConcierge.AgentEvaluation.Infrastructure;

public sealed class NoopEvaluationSink : ITraceEvaluationSink
{
    public Task SubmitAsync(string traceId, EvaluationScore score, CancellationToken cancellationToken) => Task.CompletedTask;
}
