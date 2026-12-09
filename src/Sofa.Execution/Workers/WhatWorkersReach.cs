using Sofa.Contracts.Flow;

namespace Sofa.Execution.Workers;

public static class WhatWorkersReach
{
    public static readonly IReadOnlyList<string> GitHub =
    [
        "github.com",
        "api.github.com",
        "codeload.github.com",
        "uploads.github.com",
        "objects.githubusercontent.com",
        "raw.githubusercontent.com",
    ];

    public static readonly IReadOnlyList<string> PackageRegistries =
    [
        "registry.npmjs.org",
        "api.nuget.org",
        "pypi.org",
        "files.pythonhosted.org",
    ];

    public static IReadOnlyList<string> HostsBeyondTheDefaultsFor(Sandbox sandbox, IReadOnlyList<string> projectsOwnHosts, string? previewAddress) => sandbox switch
    {
        Sandbox.OwnBranch or Sandbox.IntegrationBranch => [.. PackageRegistries.Concat(projectsOwnHosts).Distinct()],
        Sandbox.Showcase when Uri.TryCreate(previewAddress, UriKind.Absolute, out var preview) && preview.Scheme == Uri.UriSchemeHttps => [preview.IdnHost],
        _ => [],
    };

    public static IReadOnlyList<string> ApiOf(Vendor vendor) => vendor switch
    {
        Vendor.Anthropic => ["api.anthropic.com", "platform.claude.com"],
        Vendor.OpenAI => [],
        _ => throw new ArgumentOutOfRangeException(nameof(vendor), vendor, "Sofa knows no such vendor."),
    };

    public static IReadOnlyList<string> SignInOf(Vendor vendor) => vendor switch
    {
        Vendor.Anthropic => [],
        Vendor.OpenAI => ["chatgpt.com", "auth.openai.com"],
        _ => throw new ArgumentOutOfRangeException(nameof(vendor), vendor, "Sofa knows no such vendor."),
    };

    public static IReadOnlyList<string> Hosts =>
        [.. Enum.GetValues<Vendor>().SelectMany(ApiOf), .. GitHub];
}
