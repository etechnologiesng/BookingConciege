using BookingConcierge.Domain;
using BookingConcierge.Infrastructure;
using BookingConcierge.Infrastructure.Agents;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;

namespace BookingConcierge.AgentEvaluation.Evaluation;

public sealed class AgentEvaluationRunner(
    BookingAgent agentFactory,
    ChatConfiguration evaluatorChatConfiguration,
    Func<Company> companyFactory)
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
            AIAgent agent = agentFactory.CreateAgent(company, conversation);
            var response = await agent.RunAsync(testCase.Query, cancellationToken: cancellationToken);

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
            var qualityResults = await agent.EvaluateAsync(
                [response], [testCase.Query], new RelevanceEvaluator(), evaluatorChatConfiguration,
                evalName: testCase.Name + "_relevance", cancellationToken: cancellationToken);

            Console.WriteLine($"{testCase.Name}: {localResults.Passed}/{localResults.Total} local checks; {qualityResults.Passed}/{qualityResults.Total} relevance checks.");
            Console.WriteLine($"  Reply: {response.Text}");
            failed |= !localResults.AllPassed || !qualityResults.AllPassed;
        }

        return failed ? 1 : 0;
    }
}
