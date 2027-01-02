using System.Diagnostics;
using System.Text.Json;
using BookingConcierge.AgentEvaluation.Infrastructure;
using BookingConcierge.Application;
using BookingConcierge.Application.Monitoring;
using BookingConcierge.Domain;
using BookingConcierge.Infrastructure.Agents;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;
using OpenTelemetry.Trace;

namespace BookingConcierge.AgentEvaluation.Evaluation;

public sealed class AgentEvaluationRunner(
    BookingAgent agentFactory,
    ChatConfiguration evaluatorChatConfiguration,
    Func<Company> companyFactory,
    string? datasetId,
    string experimentId,
    ITraceEvaluationSink scoreSink,
    TracerProvider? tracerProvider)
{
    public async Task<int> RunAsync(IReadOnlyCollection<EvaluationCase> cases, CancellationToken cancellationToken = default)
    {
        if (cases.Count == 0) throw new InvalidOperationException("The evaluation dataset has no cases.");

        var failed = false;
        foreach (var testCase in cases)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var company = companyFactory();
            var conversation = new Conversation { CompanyId = company.Id };
            AIAgent agent = agentFactory.CreateAgent(company, conversation, testCase.Query);
            var expectedOutput = JsonSerializer.Serialize(new { behavior = testCase.ExpectedOutput });
            var itemId = $"booking-concierge-{testCase.Name}";
            string? traceId;
            string responseText;
            AgentResponse response;
            var responseContractPassed = true;

            using (var itemRoot = EvaluationTelemetry.ActivitySource.StartActivity(
                       "agent-evaluation-item", ActivityKind.Internal, default(ActivityContext)))
            {
                traceId = itemRoot?.TraceId.ToHexString();
                if (itemRoot is not null)
                {
                    itemRoot.SetTag("langfuse.observation.input", JsonSerializer.Serialize(new { query = testCase.Query }));
                    itemRoot.SetTag("langfuse.experiment.item.expected_output", expectedOutput);
                    itemRoot.SetTag("langfuse.experiment.item.id", itemId);
                    itemRoot.SetTag("langfuse.experiment.item.root_observation_id", itemRoot.SpanId.ToHexString());
                    itemRoot.SetTag("langfuse.experiment.item.metadata.case_name", testCase.Name);
                    itemRoot.SetTag("langfuse.experiment.item.metadata.expected_tool_calls", JsonSerializer.Serialize(testCase.ExpectedToolCalls));
                    itemRoot.AddBaggage("langfuse.experiment.id", experimentId);
                    itemRoot.AddBaggage("langfuse.experiment.name", $"booking-concierge-ci-{experimentId}");
                    itemRoot.AddBaggage("langfuse.experiment.dataset.id", datasetId ?? "booking-concierge-local-regression");
                    itemRoot.AddBaggage("langfuse.environment", "experiment");
                    itemRoot.SetTag("langfuse.experiment.id", experimentId);
                    itemRoot.SetTag("langfuse.experiment.name", $"booking-concierge-ci-{experimentId}");
                    itemRoot.SetTag("langfuse.experiment.dataset.id", datasetId ?? "booking-concierge-local-regression");
                    itemRoot.SetTag("langfuse.environment", "experiment");
                    itemRoot.AddBaggage("langfuse.experiment.item.id", itemId);
                    itemRoot.AddBaggage("langfuse.experiment.item.root_observation_id", itemRoot.SpanId.ToHexString());
                }

                using var agentActivity = BookingTelemetry.ActivitySource.StartActivity("booking.agent.reply", ActivityKind.Internal);
                agentActivity?.SetTag("langfuse.observation.type", "agent");
                agentActivity?.SetTag("langfuse.trace.name", "booking-agent-evaluation");
                agentActivity?.SetTag("booking.evaluation.case", testCase.Name);
                response = await agent.RunAsync(testCase.Query, cancellationToken: cancellationToken);
                responseText = response.Text ?? string.Empty;
                var questionCount = responseText.Count(character => character == '?');
                var mustContainPassed = (testCase.ResponseMustContain ?? [])
                    .All(term => responseText.Contains(term, StringComparison.OrdinalIgnoreCase));
                var mustNotContainPassed = (testCase.ResponseMustNotContain ?? [])
                    .All(term => !responseText.Contains(term, StringComparison.OrdinalIgnoreCase));
                var questionCountPassed = testCase.MaximumQuestionMarks is null || questionCount <= testCase.MaximumQuestionMarks;
                var estimateCreated = conversation.Estimate is not null;
                var estimateStatePassed = testCase.ExpectedEstimateCreated is null ||
                    estimateCreated == testCase.ExpectedEstimateCreated;
                responseContractPassed = mustContainPassed && mustNotContainPassed && questionCountPassed && estimateStatePassed;

                itemRoot?.SetTag("langfuse.observation.output", JsonSerializer.Serialize(new { text = responseText }));
                itemRoot?.SetTag("booking.evaluation.response_contract_passed", responseContractPassed);
                itemRoot?.SetTag("booking.evaluation.estimate_created", estimateCreated);
                if (!responseContractPassed)
                    itemRoot?.SetStatus(ActivityStatusCode.Error, "Response contract check failed.");
            }

            var localChecks = new List<EvalCheck> { EvalChecks.NonEmpty() };
            if (testCase.ExpectedToolCalls.Length == 0)
            {
                localChecks.Add(FunctionEvaluator.Create("no_tools_called", (EvalItem item) =>
                    item.Conversation.SelectMany(message => message.Contents ?? [])
                        .All(content => content is not FunctionCallContent)));
            }
            else
            {
                localChecks.AddRange(testCase.ExpectedToolCalls.Select(toolName => EvalChecks.ToolCalledCheck(toolName)));
            }

            var localResults = await agent.EvaluateAsync(
                [response], [testCase.Query], new LocalEvaluator([.. localChecks]),
                evalName: testCase.Name, cancellationToken: cancellationToken);
            var relevancePassed = true;
            var relevanceSummary = "not evaluated for this clarification case";
            EvaluationScore? relevanceScore = null;
            if (testCase.EvaluateRelevance)
            {
                var qualityResults = await agent.EvaluateAsync(
                    [response], [testCase.Query], new RelevanceEvaluator(), evaluatorChatConfiguration,
                    evalName: testCase.Name + "_relevance", cancellationToken: cancellationToken);
                relevancePassed = qualityResults.AllPassed;
                relevanceSummary = $"{qualityResults.Passed}/{qualityResults.Total}";
                relevanceScore = new EvaluationScore("agent_evaluation_relevance", qualityResults.AllPassed,
                    "Microsoft.Extensions.AI.Evaluation relevance check.");
            }

            Console.WriteLine($"{testCase.Name}: {localResults.Passed}/{localResults.Total} local checks; " +
                              $"{relevanceSummary} relevance checks; " +
                              $"response contract {(responseContractPassed ? "passed" : "failed")}; " +
                              $"estimate {(conversation.Estimate is null ? "not created" : "created")}.");
            Console.WriteLine($"  Reply: {responseText}");
            foreach (var toolFailure in response.Messages
                         .SelectMany(message => message.Contents ?? [])
                         .OfType<FunctionResultContent>()
                         .Where(result => result.Exception is not null))
                Console.WriteLine($"  Tool failure: {toolFailure.Exception!.Message}");

            if (!string.IsNullOrWhiteSpace(traceId))
            {
                tracerProvider?.ForceFlush();
                await scoreSink.SubmitAsync(traceId,
                    new EvaluationScore("agent_evaluation_local_checks", localResults.AllPassed, "Deterministic tool and non-empty checks."),
                    cancellationToken);
                await scoreSink.SubmitAsync(traceId,
                    new EvaluationScore("agent_evaluation_response_contract", responseContractPassed,
                        "Required/forbidden response terms and question-count constraints."),
                    cancellationToken);
                if (relevanceScore is not null)
                    await scoreSink.SubmitAsync(traceId, relevanceScore, cancellationToken);
            }

            failed |= !localResults.AllPassed || !relevancePassed || !responseContractPassed;
        }

        tracerProvider?.ForceFlush();
        return failed ? 1 : 0;
    }
}
