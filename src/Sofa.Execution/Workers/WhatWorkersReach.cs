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

    public static IReadOnlyList<string> RegistriesFor(Sandbox sandbox, IReadOnlyList<string> projectsOwnHosts) =>
        sandbox is Sandbox.OwnBranch or Sandbox.IntegrationBranch ? [.. PackageRegistries.Concat(projectsOwnHosts).Distinct()] : [];

    public static IReadOnlyList<string> ApiOf(Vendor vendor) => vendor switch
    {
        Vendor.Anthropic => ["api.anthropic.com", "platform.claude.com"],
        _ => throw new ArgumentOutOfRangeException(nameof(vendor), vendor, "Sofa knows no such vendor."),
    };

    public static IReadOnlyList<string> Hosts =>
        [.. Enum.GetValues<Vendor>().SelectMany(ApiOf), .. GitHub];
}
