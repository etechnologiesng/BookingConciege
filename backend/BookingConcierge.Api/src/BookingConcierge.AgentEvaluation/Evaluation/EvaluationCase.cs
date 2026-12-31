namespace BookingConcierge.AgentEvaluation.Evaluation;

public sealed record EvaluationCase(string Name, string Query, string[] ExpectedToolCalls);
