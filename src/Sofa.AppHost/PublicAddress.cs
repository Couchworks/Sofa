using Aspire.Hosting.Dotnet;

sealed class PublicAddress(string? configured, IResourceBuilder<DotnetProjectResource> appGateway)
{
    private bool IsConfigured => !string.IsNullOrWhiteSpace(configured);

    public void TellPublicAddress(EnvironmentCallbackContext context) =>
        context.EnvironmentVariables["Sofa__PublicAddress"] = IsConfigured ? configured! : appGateway.GetEndpoint("http");

    public void TellIssuer(EnvironmentCallbackContext context) =>
        context.EnvironmentVariables["Identity__Issuer"] = IsConfigured ? configured! : AppGatewaysOwnAddresses()[0];

    public void TellWebClientOrigins(EnvironmentCallbackContext context)
    {
        List<object> origins = [.. AppGatewaysOwnAddresses()];
        if (IsConfigured)
        {
            origins.Insert(0, configured!);
        }

        for (var index = 0; index < origins.Count; index++)
        {
            context.EnvironmentVariables[$"Identity__WebClientOrigins__{index}"] = origins[index];
        }
    }

    private List<EndpointReference> AppGatewaysOwnAddresses() =>
        appGateway.Resource.Annotations.OfType<EndpointAnnotation>()
            .Where(endpoint => endpoint.UriScheme is "http" or "https")
            .OrderByDescending(endpoint => endpoint.UriScheme == "https")
            .Select(endpoint => appGateway.GetEndpoint(endpoint.Name))
            .ToList();
}
