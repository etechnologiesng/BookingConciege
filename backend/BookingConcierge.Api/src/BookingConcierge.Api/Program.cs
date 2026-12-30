using System.Diagnostics;
using BookingConcierge.Application;
using BookingConcierge.Domain;
using BookingConcierge.Infrastructure;
using FluentValidation;
using FluentValidation.Results;
using System.ClientModel;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
var databasePath = builder.Configuration["Demo:DatabasePath"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "demo.db");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite($"Data Source={databasePath}"));
builder.Services.AddScoped<IBookingStore, EfBookingStore>();
builder.Services.AddScoped<BookingWorkflow>();
builder.Services.AddSingleton<BookingRequestGate>();
builder.Services.AddScoped<IBookingAgent, BookingAgent>();
builder.Services.AddHttpClient<ITraceEvaluationSink, LangfuseEvaluationSink>(client =>
    client.Timeout = TimeSpan.FromSeconds(2));
builder.Services.AddScoped<IValidator<SendMessageRequest>, SendMessageRequestValidator>();
builder.Services.AddScoped<IValidator<ConfirmBookingRequest>, ConfirmBookingRequestValidator>();
var langfuseSecretKey = builder.Configuration["Telemetry:Langfuse:SecretKey"];
var langfuseProjectId = builder.Configuration["Telemetry:Langfuse:ProjectId"];
var langfuseBaseUrl = (builder.Configuration["Telemetry:Langfuse:BaseUrl"] ?? "https://cloud.langfuse.com").TrimEnd('/');
var langfuseConfigured = !string.IsNullOrWhiteSpace(langfuseSecretKey) && !string.IsNullOrWhiteSpace(langfuseProjectId);
var langfuseTraceEndpoint = $"{langfuseBaseUrl}/api/public/otel/v1/traces";
var metricsOtlpEndpoint = builder.Configuration["Telemetry:Metrics:OtlpEndpoint"];
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(
        builder.Configuration["Telemetry:ServiceName"] ?? "booking-concierge-api",
        serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown")
        .AddAttributes([new KeyValuePair<string, object>("langfuse.environment", builder.Environment.EnvironmentName)]))
    .WithTracing(tracing =>
    {
        tracing.AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSource(BookingTelemetry.InstrumentationName)
            .AddProcessor(new LangfuseBaggageSpanProcessor());
        if (langfuseConfigured)
        {
            tracing.AddOtlpExporter(exporter =>
            {
                exporter.Endpoint = new Uri(langfuseTraceEndpoint);
                exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
                exporter.Headers = $"Authorization=Bearer {langfuseSecretKey},langfuse-project-id={langfuseProjectId},x-langfuse-ingestion-version=4";
            });
        }
    })
    .WithMetrics(metrics =>
    {
        metrics.AddHttpClientInstrumentation()
            .AddMeter(BookingTelemetry.InstrumentationName, "Microsoft.AspNetCore.Hosting", "Microsoft.AspNetCore.Server.Kestrel");
        if (Uri.TryCreate(metricsOtlpEndpoint, UriKind.Absolute, out var endpoint))
        {
            metrics.AddOtlpExporter(exporter =>
            {
                exporter.Endpoint = endpoint;
                exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
            });
        }
    });
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("demo", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    DatabaseInitializer.Initialize(scope.ServiceProvider.GetRequiredService<AppDbContext>());
app.UseExceptionHandler();
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    try { await next(context); }
    catch (DemoException ex)
    {
        app.Logger.LogWarning("Demo request rejected: {Reason}", ex.Message);
        await Results.Problem(ex.Message, statusCode: ex.Status).ExecuteAsync(context);
    }
    catch (ClientResultException ex)
    {
        app.Logger.LogError("OpenAI request failed with status {Status}", ex.Status);
        await Results.Problem("OpenAI request failed. Check the API key, model access and quota, then retry.", statusCode: 502).ExecuteAsync(context);
    }
    catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
    {
        app.Logger.LogWarning("Agent request timed out.");
        await Results.Problem("The agent took too long. Please try again.", statusCode: 504).ExecuteAsync(context);
    }
});
app.UseRateLimiter();
app.MapGet("/api/health", (IConfiguration config) => new
{
    status = "ok",
    aiConfigured = !string.IsNullOrWhiteSpace(config["OpenAI:ApiKey"]),
    langfuseConfigured
});
app.MapGet("/api/companies", (IBookingStore store) => store.GetCompanies());
var api = app.MapGroup("/api/companies/{companyId}/conversations").RequireRateLimiting("demo");
api.MapPost("/", (Guid companyId, IBookingStore store) =>
{
    var company = store.GetCompany(companyId);
    var conversation = new Conversation { CompanyId = company.Id };
    conversation.Messages.Add(new("assistant", $"Hi! I'm {company.Name}'s booking concierge. I can estimate one of our services or help you find a time. What can I help with?"));
    store.Save(conversation);
    return Results.Ok(conversation);
});
api.MapGet("/{id}", (Guid companyId, Guid id, IBookingStore store) =>
{
    store.GetCompany(companyId);
    return store.Load(companyId, id);
});
api.MapPost("/{id}/messages", async (Guid companyId, Guid id, SendMessageRequest request, IValidator<SendMessageRequest> validator,
    IBookingStore store, BookingRequestGate gate,
    IBookingAgent agent, HttpContext context) =>
{
    var company = store.GetCompany(companyId);
    var validation = await validator.ValidateAsync(request, context.RequestAborted);
    if (!validation.IsValid) return ValidationProblem(validation);
    // The small demo serializes writes; SQLite also enforces unique tenant/slot reservations.
    if (!await gate.Semaphore.WaitAsync(0, context.RequestAborted))
        throw new DemoException("Another demo request is running. Please try again shortly.", 409);
    try
    {
        var conversation = store.Load(companyId, id);
        if (conversation.Messages.Count >= 60) throw new DemoException("Start a new chat to continue this demo.");
        conversation.Activity = [];
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        var text = await agent.Reply(company, conversation, request.Text.Trim(), timeout.Token);
        conversation.Messages.Add(new("user", request.Text.Trim()));
        conversation.Messages.Add(new("assistant", text));
        store.Save(conversation);
        return Results.Ok(conversation);
    }
    finally { gate.Semaphore.Release(); }
});
api.MapPost("/{id}/confirm", async (Guid companyId, Guid id, ConfirmBookingRequest request,
    IValidator<ConfirmBookingRequest> validator, BookingRequestGate gate, BookingWorkflow workflow, HttpContext context) =>
{
    var validation = await validator.ValidateAsync(request, context.RequestAborted);
    if (!validation.IsValid) return ValidationProblem(validation);
    if (!await gate.Semaphore.WaitAsync(0, context.RequestAborted))
        throw new DemoException("Another demo request is running. Please try again shortly.", 409);
    try { return Results.Ok(workflow.Confirm(companyId, id, request.ProposalId)); }
    finally { gate.Semaphore.Release(); }
});
app.Run();

static IResult ValidationProblem(ValidationResult validation) =>
    Results.ValidationProblem(validation.ToDictionary());

public sealed class LangfuseBaggageSpanProcessor : BaseProcessor<Activity>
{
    public override void OnStart(Activity activity)
    {
        foreach (var (key, value) in activity.Baggage)
            if (key.StartsWith("langfuse.", StringComparison.Ordinal))
                activity.SetTag(key, value);
    }
}

public partial class Program;
