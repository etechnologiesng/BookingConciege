using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BookingConcierge.AgentEvaluation.Evaluation;

public sealed class LangfuseDatasetPublisher(HttpClient client, string baseUrl, string projectId, string secretKey)
{
    public const string DatasetName = "booking-concierge-regression";

    public async Task<string> SyncAsync(IReadOnlyCollection<EvaluationCase> cases, CancellationToken cancellationToken)
    {
        client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
        client.DefaultRequestHeaders.Add("langfuse-project-id", projectId);

        using var datasetResponse = await client.GetAsync($"api/public/v2/datasets/{Uri.EscapeDataString(DatasetName)}", cancellationToken);
        string datasetId;
        if (datasetResponse.IsSuccessStatusCode)
        {
            datasetId = await ReadIdAsync(datasetResponse, cancellationToken);
        }
        else if (datasetResponse.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            using var createResponse = await client.PostAsJsonAsync("api/public/v2/datasets", new
            {
                name = DatasetName,
                description = "Synthetic regression cases for the Booking Concierge agent. Source cases are maintained in the repository.",
                metadata = new { source = "repository", owner = "booking-concierge" }
            }, cancellationToken);
            if (createResponse.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                using var retryResponse = await client.GetAsync($"api/public/v2/datasets/{Uri.EscapeDataString(DatasetName)}", cancellationToken);
                await EnsureSuccessAsync(retryResponse, cancellationToken);
                datasetId = await ReadIdAsync(retryResponse, cancellationToken);
            }
            else
            {
                await EnsureSuccessAsync(createResponse, cancellationToken);
                datasetId = await ReadIdAsync(createResponse, cancellationToken);
            }
        }
        else
        {
            await EnsureSuccessAsync(datasetResponse, cancellationToken);
            throw new InvalidOperationException("Langfuse dataset lookup returned an unexpected response.");
        }

        foreach (var testCase in cases)
        {
            var itemId = $"booking-concierge-{testCase.Name}";
            using var itemResponse = await client.PostAsJsonAsync("api/public/dataset-items", new
            {
                datasetName = DatasetName,
                id = itemId,
                input = new { query = testCase.Query },
                expectedOutput = new { behavior = testCase.ExpectedOutput },
                metadata = new
                {
                    expectedToolCalls = testCase.ExpectedToolCalls,
                    responseMustContain = testCase.ResponseMustContain ?? [],
                    responseMustNotContain = testCase.ResponseMustNotContain ?? [],
                    maximumQuestionMarks = testCase.MaximumQuestionMarks
                }
            }, cancellationToken);
            await EnsureSuccessAsync(itemResponse, cancellationToken);
        }

        return datasetId;
    }

    private static async Task<string> ReadIdAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var root = document.RootElement;
        if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
            root = data;
        if (root.TryGetProperty("id", out var id) && id.GetString() is { Length: > 0 } value)
            return value;
        throw new InvalidOperationException("Langfuse returned a dataset response without an id.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        var detail = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new InvalidOperationException($"Langfuse dataset request failed with HTTP {(int)response.StatusCode}: {detail}");
    }
}
