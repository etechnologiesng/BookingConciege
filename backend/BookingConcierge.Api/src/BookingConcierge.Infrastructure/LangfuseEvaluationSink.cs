using System.Net.Http.Headers;
using System.Net.Http.Json;
using BookingConcierge.Application;
using BookingConcierge.Application.Common;
using BookingConcierge.Application.Monitoring;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookingConcierge.Infrastructure;

public sealed class LangfuseEvaluationSink(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<LangfuseEvaluationSink> logger) : ITraceEvaluationSink
{
    public async Task SubmitAsync(string traceId, EvaluationScore score, CancellationToken cancellationToken)
    {
        var secretKey = configuration["Telemetry:Langfuse:SecretKey"];
        var projectId = configuration["Telemetry:Langfuse:ProjectId"];
        if (string.IsNullOrWhiteSpace(secretKey) || string.IsNullOrWhiteSpace(projectId)) return;

        var baseUrl = (configuration["Telemetry:Langfuse:BaseUrl"] ?? "https://cloud.langfuse.com").TrimEnd('/');
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/public/scores");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
        request.Headers.Add("langfuse-project-id", projectId);
        request.Content = JsonContent.Create(new[]
        {
            new
            {
                id = Guid.CreateVersion7().ToString(),
                traceId,
                name = score.Name,
                value = score.Value ? 1 : 0,
                dataType = "BOOLEAN",
                comment = score.Comment
            }
        });

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            using var response = await httpClient.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
                logger.LogWarning("Langfuse score submission failed with status {StatusCode}.", (int)response.StatusCode);
            else
                BookingTelemetry.EvaluationScores.Add(1, new KeyValuePair<string, object?>("score.name", score.Name));
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Langfuse score submission timed out or was cancelled.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("Langfuse score submission failed: {Reason}.", exception.Message);
        }
    }
}
