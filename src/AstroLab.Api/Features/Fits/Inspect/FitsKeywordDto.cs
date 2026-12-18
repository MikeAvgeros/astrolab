namespace AstroLab.Api.Features.Fits.Inspect;

internal sealed record FitsKeywordDto
{
    private FitsKeywordDto(string name, string value, string? comment)
    {
        Name = name;
        Value = value;
        Comment = comment;
    }

    public string Name { get; }

    public string Value { get; }

    public string? Comment { get; }

    public static FitsKeywordDto Create(string name, string value, string? comment)
    {
        ArgumentNullException.ThrowIfNull(name);

        ArgumentNullException.ThrowIfNull(value);

        return new FitsKeywordDto(name, value, comment);
    }
}
