using System.Net.Http.Json;
using System.Text.Json;

namespace AstroLab.Tests.Features;

public sealed class OpenApiDocumentTests : IClassFixture<ApiFactory>
{
    private static readonly string[] HttpMethods = ["get", "post", "put", "delete", "patch"];

    private readonly ApiFactory _factory;

    public OpenApiDocumentTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EveryOperation_HasAnOperationIdASuccessResponseAndProblemResponses()
    {
        var operations = await ReadOperationsAsync();

        Assert.NotEmpty(operations);

        var operationIds = new List<string>();

        foreach (var (route, operation) in operations)
        {
            Assert.True(operation.TryGetProperty("operationId", out var operationId), $"{route} has no operationId");

            operationIds.Add(operationId.GetString()!);

            var responses = operation.GetProperty("responses");

            Assert.True(
                responses.EnumerateObject().Any(response => response.Name.StartsWith('2') && response.Value.TryGetProperty("content", out _)),
                $"{route} documents no 2xx response body");

            Assert.True(responses.TryGetProperty("500", out _), $"{route} documents no 500 response");
        }

        Assert.Equal(operationIds.Count, operationIds.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task UploadAndDownload_DocumentTheCreatedResponse()
    {
        var operations = (await ReadOperationsAsync()).ToDictionary(entry => entry.Route, entry => entry.Operation);

        foreach (var route in new[] { "POST /api/fits/upload", "POST /api/archives/download" })
        {
            var responses = operations[route].GetProperty("responses");

            Assert.True(responses.TryGetProperty("201", out _), $"{route} should document 201");

            Assert.False(responses.TryGetProperty("200", out _), $"{route} should not document 200");
        }
    }

    [Fact]
    public async Task SnrEndpointsInDifferentFeatures_DocumentTheirOwnResponseSchemas()
    {
        var operations = (await ReadOperationsAsync()).ToDictionary(entry => entry.Route, entry => entry.Operation);

        Assert.EndsWith("/ImageSnrResponse", ResponseSchemaReference(operations["POST /api/images/{fileId}/photometry/snr"], "200"));

        Assert.EndsWith("/SpectrumSnrResponse", ResponseSchemaReference(operations["GET /api/spectroscopy/{fileId}/snr"], "200"));
    }

    [Fact]
    public async Task ImageAndUploadBodies_AreDocumentedAsBinary()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var streamSchema = document.GetProperty("components").GetProperty("schemas").GetProperty("Stream");

        Assert.Equal("binary", streamSchema.GetProperty("format").GetString());

        var operations = (await ReadOperationsAsync()).ToDictionary(entry => entry.Route, entry => entry.Operation);

        var png = operations["GET /api/images/{fileId}/render"].GetProperty("responses").GetProperty("200").GetProperty("content");

        Assert.True(png.TryGetProperty("image/png", out _));

        var upload = operations["POST /api/fits/upload"].GetProperty("requestBody").GetProperty("content");

        Assert.True(upload.TryGetProperty("application/octet-stream", out _));
    }

    private static string ResponseSchemaReference(JsonElement operation, string statusCode) =>
        operation.GetProperty("responses").GetProperty(statusCode).GetProperty("content")
            .GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString()!;

    private async Task<List<(string Route, JsonElement Operation)>> ReadOperationsAsync()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var operations = new List<(string, JsonElement)>();

        foreach (var path in document.GetProperty("paths").EnumerateObject())
        {
            foreach (var method in path.Value.EnumerateObject().Where(entry => HttpMethods.Contains(entry.Name)))
            {
                operations.Add(($"{method.Name.ToUpperInvariant()} {path.Name}", method.Value));
            }
        }

        return operations;
    }
}
