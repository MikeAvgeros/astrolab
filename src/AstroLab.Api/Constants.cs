namespace AstroLab.Api;

/// <summary>Values that never vary.</summary>
internal static class Constants
{
    /// <summary>
    /// The service name reported in telemetry (<c>service.name</c>). Overridable per deployment with
    /// <c>OTEL_SERVICE_NAME</c>.
    /// </summary>
    internal const string ApplicationName = "astrolab-api";
}
