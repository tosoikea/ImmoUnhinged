using System.Net;
using ImmoUnhinged.Application.Interfaces;
using ImmoUnhinged.Application.Services;
using ImmoUnhinged.Domain.Interfaces;
using ImmoUnhinged.Infrastructure.Scraping;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ImmoUnhinged.Infrastructure.Configuration;

/// <summary>
/// Extension methods for registering Infrastructure layer services in the DI container.
/// </summary>
public static class InfrastructureServiceRegistration
{
    /// <summary>
    /// Adds all Infrastructure and Application services to the service collection.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind strongly-typed configs (§2.3)
        services.Configure<ScrapingOptions>(
            configuration.GetSection(ScrapingOptions.SectionName));
        services.Configure<GeminiOptions>(
            configuration.GetSection(GeminiOptions.SectionName));

        // Register application services (scoped per-request)
        services.AddScoped<IScrapingService, ScrapingService>();

        // Register headless browser provider (singleton — reuses browser instance)
        services.AddSingleton<HeadlessBrowserProvider>();

        // Register parser strategies (singleton — stateless)
        services.AddSingleton<ExactParsingStrategy>();
        services.AddSingleton<GeminiParsingStrategy>();

        // Register sitemap discovery (transient — uses HttpClient per call)
        RegisterSitemapDiscovery(services, configuration);

        // Register scraping adapters (Strategy pattern — one per portal)
        RegisterScrapingAdapters(services, configuration);

        return services;
    }

    private static void RegisterSitemapDiscovery(
        IServiceCollection services,
        IConfiguration configuration)
    {
        var scrapingConfig = new ScrapingOptions();
        configuration.GetSection(ScrapingOptions.SectionName).Bind(scrapingConfig);

        services.AddHttpClient<ISitemapDiscoveryService, SitemapDiscoveryService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(scrapingConfig.TimeoutSeconds);
            client.DefaultRequestHeaders.Add("User-Agent", scrapingConfig.UserAgent);
        });
    }

    private static void RegisterScrapingAdapters(
        IServiceCollection services,
        IConfiguration configuration)
    {
        // Kensington adapter — uses the new pipeline (sitemap → render → parse chain)
        services.AddScoped<IScrapingAdapter, KensingtonAdapter>();
    }
}
