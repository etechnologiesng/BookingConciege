using System.Text.Json;
using BookingConcierge.Application.Bookings;
using BookingConcierge.Application.Estimates;
using BookingConcierge.Application.Monitoring;
using BookingConcierge.Infrastructure;
using BookingConcierge.Infrastructure.Agents;
using BookingConcierge.Infrastructure.Monitoring;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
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
var langfuseProjectId = Environment.GetEnvironmentVariable("LANGFUSE_PROJECT_ID")
    ?? Environment.GetEnvironmentVariable("LANGFUSE_PUBLIC_KEY");
var langfuseSecretKey = Environment.GetEnvironmentVariable("LANGFUSE_SECRET_KEY");
var configuredLangfuseBaseUrl = Environment.GetEnvironmentVariable("LANGFUSE_BASE_URL");
var langfuseBaseUrl = string.IsNullOrWhiteSpace(configuredLangfuseBaseUrl)
    ? "https://us.cloud.langfuse.com"
    : configuredLangfuseBaseUrl.TrimEnd('/');
var langfuseConfigured = !string.IsNullOrWhiteSpace(langfuseProjectId) && !string.IsNullOrWhiteSpace(langfuseSecretKey);
var configuration = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["OpenAI:ApiKey"] = apiKey,
        ["OpenAI:Model"] = model,
        ["Telemetry:Langfuse:BaseUrl"] = langfuseBaseUrl,
        ["Telemetry:Langfuse:ProjectId"] = langfuseProjectId,
        ["Telemetry:Langfuse:SecretKey"] = langfuseSecretKey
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
string? datasetId = null;
if (langfuseConfigured)
{
    using var datasetClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    datasetId = await new LangfuseDatasetPublisher(datasetClient, langfuseBaseUrl, langfuseProjectId!, langfuseSecretKey!)
        .SyncAsync(cases, CancellationToken.None);
    Console.WriteLine($"Synced {cases.Length} regression cases to Langfuse dataset '{LangfuseDatasetPublisher.DatasetName}'.");
}
else
{
    Console.WriteLine("Langfuse credentials are not configured; running local evaluations without publishing a dataset experiment.");
}

using var langfuseHttpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
using var loggerFactory = LoggerFactory.Create(_ => { });
ITraceEvaluationSink scoreSink = langfuseConfigured
    ? new LangfuseEvaluationSink(langfuseHttpClient, configuration,
        loggerFactory.CreateLogger<LangfuseEvaluationSink>())
    : new NoopEvaluationSink();
var runId = Environment.GetEnvironmentVariable("GITHUB_RUN_ID") ?? Guid.NewGuid().ToString("N");
var runAttempt = Environment.GetEnvironmentVariable("GITHUB_RUN_ATTEMPT") ?? "1";
var experimentId = $"booking-concierge-{runId}-{runAttempt}";
using var tracerProvider = langfuseConfigured
    ? Sdk.CreateTracerProviderBuilder()
        .SetResourceBuilder(ResourceBuilder.CreateDefault()
            .AddService("booking-concierge-agent-evaluation", serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown")
            .AddAttributes([new KeyValuePair<string, object>("langfuse.environment", "experiment")]))
        .AddSource(EvaluationTelemetry.InstrumentationName, BookingTelemetry.InstrumentationName)
        .AddHttpClientInstrumentation()
        .AddProcessor(new EvaluationBaggageSpanProcessor())
        .AddOtlpExporter(exporter =>
        {
            exporter.Endpoint = new Uri($"{langfuseBaseUrl}/api/public/otel/v1/traces");
            exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
            exporter.Headers = $"Authorization=Bearer {langfuseSecretKey},langfuse-project-id={langfuseProjectId},x-langfuse-ingestion-version=4";
        })
        .Build()
    : null;
var runner = new AgentEvaluationRunner(agentFactory, evaluatorChatConfiguration, EvaluationCompanyFactory.Create,
    datasetId, experimentId, scoreSink, tracerProvider);
return await runner.RunAsync(cases);
