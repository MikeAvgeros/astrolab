using System.Diagnostics.CodeAnalysis;
using AstroLab.Api.Configuration;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

namespace AstroLab.Api.Extensions;

/// <summary>
/// Registers the CORS policy from configuration. The origin parsing lives on
/// <see cref="CorsConfiguration"/> so it is testable without an ASP.NET host.
/// </summary>
[ExcludeFromCodeCoverage]
internal static class CorsExtensions
{
    private const string PolicyName = "_configuredOrigins";

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Builds the policy from <see cref="CorsConfiguration"/> resolved out of DI, not from a value
        /// read eagerly at startup. An eager read is captured before a <c>WebApplicationFactory</c>
        /// applies its configuration overrides, so a test could never influence the policy it asserts on.
        /// </summary>
        internal void AddConfiguredCors()
        {
            services.AddOptions<CorsConfiguration>()
                .BindConfiguration(CorsConfiguration.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddCors();

            services.AddOptions<CorsOptions>()
                .Configure<IOptions<CorsConfiguration>>((corsOptions, configuredCors) =>
                {
                    var corsConfiguration = configuredCors.Value;

                    corsOptions.AddPolicy(PolicyName, builder =>
                    {
                        if (corsConfiguration.IsAllowAnyOrigin())
                        {
                            builder.AllowAnyOrigin()
                                .AllowAnyHeader()
                                .AllowAnyMethod();
                        }
                        else
                        {
                            builder.WithOrigins(corsConfiguration.GetAllowedOrigins())
                                .AllowAnyHeader()
                                .AllowAnyMethod();
                        }
                    });
                });
        }
    }

    extension(IApplicationBuilder app)
    {
        internal void UseConfiguredCors()
        {
            app.UseCors(PolicyName);
        }
    }
}
