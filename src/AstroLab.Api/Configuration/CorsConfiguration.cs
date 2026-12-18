using System.ComponentModel.DataAnnotations;

namespace AstroLab.Api.Configuration;

internal sealed record CorsConfiguration
{
    internal const string SectionName = "Cors";

    [Required(AllowEmptyStrings = true)]
    public required string AllowedOrigins { get; init; }

    internal string[] GetAllowedOrigins()
    {
        return string.IsNullOrWhiteSpace(AllowedOrigins)
            ? []
            : AllowedOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(origin => origin.Trim().TrimEnd('/'))
                .Where(origin => origin.Length > 0)
                .ToArray();
    }

    internal bool IsAllowAnyOrigin()
    {
        var origins = GetAllowedOrigins();

        return origins.Length == 0 || origins is ["*"];
    }
}
