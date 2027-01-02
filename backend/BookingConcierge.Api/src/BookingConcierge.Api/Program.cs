using System.Diagnostics;
using BookingConcierge.Application;
using BookingConcierge.Domain;
using BookingConcierge.Infrastructure;
using BookingConcierge.Infrastructure.Agents;
using BookingConcierge.Infrastructure.Monitoring;
using BookingConcierge.Infrastructure.Persistence;
using BookingConcierge.Api.Errors;
using BookingConcierge.Api.Infrastructure;
using BookingConcierge.Api.Security;
using BookingConcierge.Api.Contracts;
using BookingConcierge.Application.Bookings;
using BookingConcierge.Application.Agents;
using BookingConcierge.Application.Common;
using BookingConcierge.Application.Estimates;
using BookingConcierge.Application.Monitoring;
using BookingConcierge.Application.Persistence;
using BookingConcierge.Api.Validation;
using FluentValidation;
using FluentValidation.Results;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, logger) =>
{
    var internalSeqUrl = context.Configuration["Seq:ServerUrl"] ?? "http://localhost:5341";
    var publicSeqUrl = context.Configuration["Seq:PublicServerUrl"];
    logger.MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "booking-concierge-api")
        .Enrich.WithProperty("Environment", context.HostingEnvironment.EnvironmentName)
        .WriteTo.Console()
        .WriteTo.Seq(internalSeqUrl, apiKey: context.Configuration["Seq:ApiKey"]);

    if (!string.IsNullOrWhiteSpace(publicSeqUrl) &&
        !string.Equals(publicSeqUrl.TrimEnd('/'), internalSeqUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
        logger.WriteTo.Seq(publicSeqUrl);
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
var databasePath = builder.Configuration["Demo:DatabasePath"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "demo.db");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite($"Data Source={databasePath}"));
builder.Services.AddScoped<IBookingStore, EfBookingStore>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IEstimateService, EstimateService>();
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
    options.OnRejected = async (rejection, _) =>
    {
        var context = rejection.HttpContext;
        context.Response.Headers.RetryAfter = "60";
        await Results.Problem(
            statusCode: 429,
            title: "Too many requests",
            detail: "Please wait a minute before trying again.",
            instance: context.Request.Path,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = "rate_limit_exceeded",
                ["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier
            }).ExecuteAsync(context);
    };
    options.AddPolicy("demo", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
var app = builder.Build();
app.UseSerilogRequestLogging();
using (var scope = app.Services.CreateScope())
    DatabaseInitializer.Initialize(scope.ServiceProvider.GetRequiredService<AppDbContext>());
app.UseExceptionHandler();
app.UseStatusCodePages(async statusContext =>
{
    var context = statusContext.HttpContext;
    var status = context.Response.StatusCode;
    await Results.Problem(
        statusCode: status,
        title: status == 404 ? "Not found" : "Request failed",
        detail: status == 404 ? "The requested API resource was not found." : "The request could not be completed.",
        instance: context.Request.Path,
        extensions: new Dictionary<string, object?>
        {
            ["code"] = status == 404 ? "resource_not_found" : "http_error",
            ["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier
        }).ExecuteAsync(context);
});
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    await next(context);
});
app.UseRateLimiter();
app.MapGet("/api/health", (IConfiguration config) => new
{
    status = "ok",
    aiConfigured = !string.IsNullOrWhiteSpace(config["OpenAI:ApiKey"]),
    langfuseConfigured
});
app.MapGet("/api/companies", (IBookingStore store) => store.GetCompanies());
app.MapDashboardEndpoints();
var api = app.MapGroup("/api/companies/{companyId}/conversations").RequireRateLimiting("demo");
api.MapPost("/", (Guid companyId, IBookingStore store) =>
{
    var company = store.GetCompany(companyId);
    var accessToken = ConversationAccessToken.Create();
    var conversation = new Conversation
    {
        CompanyId = company.Id,
        OwnerTokenHash = ConversationAccessToken.Hash(accessToken)
    };
    conversation.Messages.Add(new("assistant", $"Hi! I'm {company.Name}'s booking concierge. I can estimate one of our services or help you find a time. What can I help with?"));
    store.Save(conversation);
    return Results.Ok(new StartConversationResponse(ConversationResponse.From(conversation), accessToken));
});
api.MapGet("/{id}", (Guid companyId, Guid id, IBookingStore store, HttpContext context) =>
{
    store.GetCompany(companyId);
    var conversation = store.Load(companyId, id);
    EnsureConversationOwner(conversation, context);
    return Results.Ok(ConversationResponse.From(conversation));
});
api.MapGet("/{id}/estimate.pdf", (Guid companyId, Guid id, IBookingStore store, HttpContext context) =>
{
    store.GetCompany(companyId);
    var conversation = store.Load(companyId, id);
    EnsureConversationOwner(conversation, context);
    var estimate = conversation.Estimate ?? throw new BookingException("Calculate an estimate first.", "estimate_required", 404);
    var company = store.GetCompany(companyId);
    return Results.File(EstimatePdf.Create(company.Name, estimate), "application/pdf", "estimate.pdf");
});
api.MapPost("/{id}/messages", async (Guid companyId, Guid id, SendMessageRequest request, IValidator<SendMessageRequest> validator,
    IBookingStore store, BookingRequestGate gate, IBookingAgent agent, HttpContext context) =>
{
    var company = store.GetCompany(companyId);
    var validation = await validator.ValidateAsync(request, context.RequestAborted);
    if (!validation.IsValid) return ValidationProblem(validation);
    // The small demo serializes writes; SQLite also enforces unique tenant/slot reservations.
    if (!await gate.Semaphore.WaitAsync(0, context.RequestAborted))
        throw new BookingException("Another demo request is running. Please try again shortly.", "request_in_progress", 409);
    try
    {
        var conversation = store.Load(companyId, id);
        EnsureConversationOwner(conversation, context);
        if (conversation.Messages.Count >= 60) throw new BookingException("Start a new chat to continue this demo.", "conversation_limit_reached", 409);
        conversation.Activity = [];
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        var text = await agent.Reply(company, conversation, request.Text.Trim(), timeout.Token);
        conversation.Messages.Add(new("user", request.Text.Trim()));
        conversation.Messages.Add(new("assistant", text));
        store.Save(conversation);
        return Results.Ok(ConversationResponse.From(conversation));
    }
    finally { gate.Semaphore.Release(); }
});
api.MapPost("/{id}/confirm", async (Guid companyId, Guid id, ConfirmBookingRequest request,
    IValidator<ConfirmBookingRequest> validator, IBookingStore store, BookingRequestGate gate,
    IBookingService bookings, HttpContext context) =>
{
    var validation = await validator.ValidateAsync(request, context.RequestAborted);
    if (!validation.IsValid) return ValidationProblem(validation);
    if (!await gate.Semaphore.WaitAsync(0, context.RequestAborted))
        throw new BookingException("Another demo request is running. Please try again shortly.", "request_in_progress", 409);
    try
    {
        var conversation = store.Load(companyId, id);
        EnsureConversationOwner(conversation, context);
        var confirmed = bookings.Confirm(companyId, id, request.ProposalId);
        return Results.Ok(ConversationResponse.From(confirmed));
    }
    finally { gate.Semaphore.Release(); }
});
app.Run();

static IResult ValidationProblem(ValidationResult validation) =>
    Results.ValidationProblem(validation.ToDictionary(), statusCode: 400,
        extensions: new Dictionary<string, object?>
        {
            ["code"] = "validation_failed",
            ["traceId"] = Activity.Current?.Id
        });

static void EnsureConversationOwner(Conversation conversation, HttpContext context)
{
    var token = context.Request.Headers["X-Conversation-Token"].ToString();
    if (!ConversationAccessToken.Matches(token, conversation.OwnerTokenHash))
        throw new BookingException("A valid conversation access token is required.", "conversation_access_denied", 401);
}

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
