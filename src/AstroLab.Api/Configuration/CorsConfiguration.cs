using System.ComponentModel.DataAnnotations;

namespace AstroLab.Api.Configuration;

/// <summary>
/// CORS configuration, bound from the <c>Cors</c> section and validated on startup.
/// </summary>
internal sealed record CorsConfiguration
{
    /// <summary>Configuration section name.</summary>
    internal const string SectionName = "Cors";

    /// <summary>
    /// Comma-separated list of allowed origins. A single <c>*</c> (or an empty value)
    /// means allow any origin.
    /// </summary>
    [Required(AllowEmptyStrings = true)]
    public required string AllowedOrigins { get; init; }

    /// <summary>
    /// Parses <see cref="AllowedOrigins"/> into individual origins, trimming whitespace and any
    /// trailing slash. Parsing lives on the record so it is testable without an ASP.NET host.
    /// </summary>
    internal string[] GetAllowedOrigins()
    {
        return string.IsNullOrWhiteSpace(AllowedOrigins)
            ? []
            : AllowedOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(origin => origin.Trim().TrimEnd('/'))
                .Where(origin => origin.Length > 0)
                .ToArray();
    }

    /// <summary>Whether the configured value means "allow any origin": no origins, or the single wildcard.</summary>
    internal bool IsAllowAnyOrigin()
    {
        var origins = GetAllowedOrigins();

        return origins.Length == 0 || origins is ["*"];
    }
}
