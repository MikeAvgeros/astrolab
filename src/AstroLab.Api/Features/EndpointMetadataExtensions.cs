namespace AstroLab.Api.Features;

internal static class EndpointMetadataExtensions
{
    extension(RouteHandlerBuilder builder)
    {
        /// <summary>
        /// Documents the <c>application/problem+json</c> responses an endpoint can return. The 500 from
        /// <c>GlobalExceptionHandler</c> is always included.
        /// </summary>
        internal RouteHandlerBuilder ProducesApiProblems(params int[] statusCodes)
        {
            foreach (var statusCode in statusCodes)
            {
                builder.ProducesProblem(statusCode);
            }

            return builder.ProducesProblem(StatusCodes.Status500InternalServerError);
        }
    }
}
