using AstroLab.Api.Features.Registration;
using AstroLab.Infrastructure.Archives;

namespace AstroLab.Api.Features.Archives.Search;

/// <summary>Searches an upstream archive's (ESO or MAST) observation catalogue.</summary>
internal sealed class SearchEndpoint : IApiEndpoint<MapArchivesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/search", SearchAsync)
            .WithName("SearchArchiveObservations")
            .WithSummary("Searches an upstream archive's observation catalogue.")
            .Produces<ObservationSearchResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status502BadGateway);
    }

    private static async Task<IResult> SearchAsync(
        ArchiveSource archive,
        string target,
        IEsoArchiveClient esoClient,
        IMastArchiveClient mastClient,
        CancellationToken cancellationToken,
        string? mission = null,
        string? instrument = null,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        double? searchRadiusDegrees = null,
        int maxResults = ObservationSearchRequest.DefaultMaxResults)
    {
        var request = ObservationSearchRequest.Create(archive, target, mission, instrument, from, to, searchRadiusDegrees, maxResults);

        var query = ArchiveSearchQuery.Create(
            request.Target, request.Mission, request.Instrument, request.From, request.To, request.SearchRadiusDegrees, request.MaxResults);

        var client = ArchiveClientResolver.Resolve(request.Archive, esoClient, mastClient);

        var result = await client.SearchAsync(query, cancellationToken);

        return result.ToApiResult(observations => TypedResults.Ok(ObservationSearchResponse.Create(observations)));
    }
}
