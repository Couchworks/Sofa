using Microsoft.Extensions.Options;

namespace Sofa.Connections.GitHub;

public static class GitHubSetup
{
    public static IServiceCollection AddGitHub(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GitHubOptions>().Bind(configuration.GetSection(GitHubOptions.Section));
        services.AddOptions<PublicAddressOptions>()
            .Bind(configuration.GetSection(PublicAddressOptions.Section))
            .Validate(options => options.PublicAddress is { IsAbsoluteUri: true },
                $"{PublicAddressOptions.Section}:{nameof(PublicAddressOptions.PublicAddress)} must be the absolute address " +
                "where GitHub and browsers reach Sofa's App Gateway.")
            .ValidateOnStart();
        services.AddSingleton(provider =>
            new PublicAddress(provider.GetRequiredService<IOptions<PublicAddressOptions>>().Value.PublicAddress!));

        services.AddHttpClient<GitHubApi>((provider, http) =>
            GitHubApi.Configure(http, provider.GetRequiredService<IOptions<GitHubOptions>>().Value));
        services.AddScoped<GitHubAppAccess>();
        services.AddSingleton<GitHubAppManifests>();
        services.AddHostedService<DeliverySweep>();
        return services;
    }
}
