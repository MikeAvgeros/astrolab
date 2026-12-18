using System.Diagnostics;
using System.Text.Json.Serialization;
using AstroLab.Api.Configuration;
using AstroLab.Api.ExceptionHandlers;
using AstroLab.Api.Extensions;
using AstroLab.Api.Features.Registration;
using AstroLab.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var services = builder.Services;

services.AddAstroLabInfrastructure(builder.Configuration);

services.AddConfiguredOpenApi();

services.AddOptions<StackingConfiguration>()
    .BindConfiguration(StackingConfiguration.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Every error response carries the same shape and the same traceId format, whether it was produced
// by an exception handler (an exception) or by UseStatusCodePages (a bare status code such as a
// routing 404). Without this customisation the framework's traceId is the full W3C traceparent
// while the handlers' is the bare trace id.
services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;

        if (!string.IsNullOrEmpty(traceId))
        {
            context.ProblemDetails.Extensions["traceId"] = traceId;
        }

        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
    };
});

// Handlers run in registration order: the request-boundary handler claims what it recognises and
// the global handler is the safety net for everything else.
services.AddExceptionHandler<RequestValidationExceptionHandler>();

services.AddExceptionHandler<GlobalExceptionHandler>();

services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

services.AddConfiguredCors();

builder.ConfigureOpenTelemetry();

var app = builder.Build();

app.UseExceptionHandler();

app.UseConfiguredCors();

// Gives bare status codes a ProblemDetails body. Without it a routing 404 returns an empty
// response, so the error contract would hold for exceptions but not for unmatched routes.
app.UseStatusCodePages();

app.MapOpenApi();

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "AstroLab API v1"));
}

// Every endpoint, found by scanning for IApiEndpoint and mapped onto its feature group. A new
// endpoint needs no registration here.
app.MapApiEndpoints();

app.Run();
