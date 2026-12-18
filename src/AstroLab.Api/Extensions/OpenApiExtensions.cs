using System.Diagnostics.CodeAnalysis;
using Microsoft.OpenApi;

namespace AstroLab.Api.Extensions;

[ExcludeFromCodeCoverage]
internal static class OpenApiExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers the OpenAPI document. A <see cref="Stream"/> body is documented as raw binary, not as an object.</summary>
        internal void AddConfiguredOpenApi()
        {
            services.AddOpenApi(options => options.AddSchemaTransformer((schema, context, _) =>
            {
                if (context.JsonTypeInfo.Type == typeof(Stream))
                {
                    schema.Type = JsonSchemaType.String;
                    schema.Format = "binary";
                    schema.Properties?.Clear();
                }

                return Task.CompletedTask;
            }));
        }
    }
}
