using System.Text.Json;
using BookingConcierge.Application.Bookings;
using BookingConcierge.Application.Estimates;
using BookingConcierge.Infrastructure;
using BookingConcierge.Infrastructure.Agents;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.Configuration;
using OpenAI;
using BookingConcierge.AgentEvaluation.Evaluation;
using BookingConcierge.AgentEvaluation.Fixtures;
using BookingConcierge.AgentEvaluation.Infrastructure;

var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("Set OPENAI_API_KEY before running the agent evaluation suite.");
    return 2;
}

var model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-4o-mini";
var judgeModel = Environment.GetEnvironmentVariable("OPENAI_EVALUATION_MODEL") ?? "gpt-4o";
var configuration = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["OpenAI:ApiKey"] = apiKey,
        ["OpenAI:Model"] = model
    })
    .Build();
var store = new EvaluationBookingStore();
var bookingService = new BookingService(store);
var estimateService = new EstimateService();
var agentFactory = new BookingAgent(configuration, estimateService, bookingService, new NoopEvaluationSink());
var evaluatorChatConfiguration = new ChatConfiguration(new OpenAIClient(apiKey).GetChatClient(judgeModel).AsIChatClient());
var casesPath = Path.Combine(AppContext.BaseDirectory, "EvaluationCases.json");
var cases = JsonSerializer.Deserialize<EvaluationCase[]>(await File.ReadAllTextAsync(casesPath),
    new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];
var runner = new AgentEvaluationRunner(agentFactory, evaluatorChatConfiguration, EvaluationCompanyFactory.Create);
return await runner.RunAsync(cases);
