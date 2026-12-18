using System.ComponentModel.DataAnnotations;

namespace AstroLab.Api.Configuration;

internal sealed record StackingConfiguration
{
    internal const string SectionName = "Stacking";

    [Range(1, long.MaxValue)]
    public required long MaxSamples { get; init; }
}
