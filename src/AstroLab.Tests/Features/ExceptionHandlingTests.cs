using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AstroLab.Api;
using AstroLab.Api.ExceptionHandlers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace AstroLab.Tests.Features;

/// <summary>
/// Covers the two <see cref="Microsoft.AspNetCore.Diagnostics.IExceptionHandler"/> implementations
/// registered in <c>Program.cs</c>. <see cref="RequestValidationExceptionHandler"/> is also
/// exercised end-to-end through the real API host, proving it is actually wired ahead of
/// <see cref="GlobalExceptionHandler"/> and reachable from a genuine validation failure
/// (<see cref="AstroLab.Api.Features.Images.Photometry.AperturePhotometryRequest.Validate"/>).
/// <see cref="GlobalExceptionHandler"/> is tested directly, since the application is deliberately
/// designed so that no reachable HTTP input triggers a genuinely unexpected exception.
/// </summary>
public sealed class ExceptionHandlingTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public ExceptionHandlingTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task InvalidPostBody_IsHandledByRequestValidationExceptionHandler_ReturnsBadRequest()
    {
        var fileId = await UploadAsync();

        var request = new
        {
            CenterX = 0.5,
            CenterY = 0.5,
            ApertureRadius = 0.0,
            AnnulusInnerRadius = 1.0,
            AnnulusOuterRadius = 1.8,
        };

        var response = await _client.PostAsJsonAsync($"/api/images/{fileId}/photometry/aperture", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("invalid_request", body.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvalidPostBody_DoesNotEchoTheSubmittedValue()
    {
        var fileId = await UploadAsync();

        var request = new
        {
            CenterX = 0.5,
            CenterY = 0.5,
            ApertureRadius = -7.25,
            AnnulusInnerRadius = 1.0,
            AnnulusOuterRadius = 1.8,
        };

        var response = await _client.PostAsJsonAsync($"/api/images/{fileId}/photometry/aperture", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("7.25", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostBodyMissingARequiredProperty_ReturnsBadRequest()
    {
        var fileId = await UploadAsync();

        var request = new { CenterY = 0.5, ApertureRadius = 1.0, AnnulusInnerRadius = 2.0, AnnulusOuterRadius = 3.0 };

        var response = await _client.PostAsJsonAsync($"/api/images/{fileId}/photometry/aperture", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("invalid_request", body.GetProperty("title").GetString());
    }

    [Fact]
    public async Task DownloadWithoutAnArchive_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/archives/download", new { DatasetId = "any" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<string> UploadAsync()
    {
        using var content = new ByteArrayContent(SyntheticFits.SmallGradientImage());

        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");

        var response = await _client.PostAsync("/api/fits/upload", content);

        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("fileId").GetString()!;
    }

    [Fact]
    public async Task RequestValidationExceptionHandler_ArgumentException_ReturnsBadRequestWithFixedText()
    {
        var handler = new RequestValidationExceptionHandler();

        var argumentException = new ArgumentOutOfRangeException("apertureRadius", "Aperture radius must be positive, got -7.25.");

        var (handled, context) = await InvokeAsync(handler.TryHandleAsync, argumentException);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);

        var body = await ReadBodyAsync(context);

        Assert.Equal("invalid_request", body.GetProperty("title").GetString());
        Assert.Equal("The value of 'apertureRadius' is invalid.", body.GetProperty("detail").GetString());
        Assert.DoesNotContain("-7.25", body.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RequestValidationExceptionHandler_ArgumentExceptionWithoutParameterName_ReturnsGenericDetail()
    {
        var handler = new RequestValidationExceptionHandler();

        var (handled, context) = await InvokeAsync(handler.TryHandleAsync, new ArgumentException("secret value 42"));

        Assert.True(handled);

        var body = await ReadBodyAsync(context);

        Assert.Equal("The request is invalid.", body.GetProperty("detail").GetString());
        Assert.DoesNotContain("42", body.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RequestValidationExceptionHandler_BadHttpRequestException_ReturnsBadRequestWithFixedText()
    {
        var handler = new RequestValidationExceptionHandler();

        var badHttpRequestException = new BadHttpRequestException("Failed to bind parameter \"double pixelX\" from \"abc\".");

        var (handled, context) = await InvokeAsync(handler.TryHandleAsync, badHttpRequestException);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);

        var body = await ReadBodyAsync(context);

        Assert.Equal("invalid_request", body.GetProperty("title").GetString());
        Assert.Equal("The request could not be read.", body.GetProperty("detail").GetString());
        Assert.DoesNotContain("abc", body.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RequestValidationExceptionHandler_ArgumentExceptionFromCore_IsLeftForTheGlobalHandler()
    {
        var handler = new RequestValidationExceptionHandler();

        var exception = Assert.ThrowsAny<ArgumentException>(
            () => AstroLab.Core.Astrometry.AlignmentTransform.Create(0.0, 0.0, 0.0, scale: 0.0));

        var (handled, _) = await InvokeAsync(handler.TryHandleAsync, exception);

        Assert.False(handled);
    }

    [Fact]
    public async Task RequestValidationExceptionHandler_JsonSerializationOfNonFiniteNumber_IsLeftForTheGlobalHandler()
    {
        var handler = new RequestValidationExceptionHandler();

        var exception = Assert.ThrowsAny<ArgumentException>(() => JsonSerializer.Serialize(new { Value = double.NaN }));

        var (handled, _) = await InvokeAsync(handler.TryHandleAsync, exception);

        Assert.False(handled);
    }

    [Fact]
    public async Task RequestValidationExceptionHandler_ArgumentExceptionFromRequestDto_ReturnsBadRequest()
    {
        var handler = new RequestValidationExceptionHandler();

        var exception = Assert.ThrowsAny<ArgumentException>(
            () => AstroLab.Api.Features.Measurements.StellarColour.StellarColourRequest.Create("", 1.0, 1.0, 2.0, 3.0, 5.0));

        var (handled, context) = await InvokeAsync(handler.TryHandleAsync, exception);

        Assert.True(handled);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task RequestValidationExceptionHandler_NonArgumentException_DoesNotHandleIt()
    {
        var handler = new RequestValidationExceptionHandler();

        var (handled, _) = await InvokeAsync(handler.TryHandleAsync, new InvalidOperationException("not a validation failure"));

        Assert.False(handled);
    }

    [Fact]
    public async Task GlobalExceptionHandler_UnexpectedException_ReturnsGenericProblemDetailsWithoutLeakingExceptionDetails()
    {
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);

        var exception = new InvalidOperationException("connection string password=hunter2");

        var (handled, context) = await InvokeAsync(handler.TryHandleAsync, exception);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);

        var body = await ReadBodyAsync(context);

        Assert.Equal("unexpected_error", body.GetProperty("title").GetString());
        Assert.DoesNotContain("hunter2", body.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("InvalidOperationException", body.ToString(), StringComparison.Ordinal);
    }

    private static async Task<(bool Handled, DefaultHttpContext Context)> InvokeAsync(
        Func<HttpContext, Exception, CancellationToken, ValueTask<bool>> tryHandleAsync,
        Exception exception)
    {
        var requestServices = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            RequestServices = requestServices,
            Response = { Body = new MemoryStream() },
        };

        var handled = await tryHandleAsync(httpContext, exception, CancellationToken.None);

        return (handled, httpContext);
    }

    private static async Task<JsonElement> ReadBodyAsync(DefaultHttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);

        return await JsonSerializer.DeserializeAsync<JsonElement>(context.Response.Body);
    }
}
