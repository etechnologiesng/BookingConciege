namespace BookingConcierge.AgentEvaluation.Evaluation;

public sealed record EvaluationCase(
    string Name,
    string Query,
    string[] ExpectedToolCalls,
    string ExpectedOutput,
    string[]? ResponseMustContain = null,
    string[]? ResponseMustNotContain = null,
    int? MaximumQuestionMarks = null,
    bool? ExpectedEstimateCreated = null,
    bool EvaluateRelevance = true);
