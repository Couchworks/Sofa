using Sofa.Contracts.Flow;
using Sofa.Execution.Workers;

namespace Sofa.UnitTests.Execution.Workers;

public class EgressRelayTests
{
    private static readonly Uri AgentGateway = new("http://host.docker.internal:5159");

    [Fact]
    public void The_relay_passes_on_only_TLS_to_the_names_it_allows_and_sends_everything_else_nowhere()
    {
        var configuration = EgressRelay.Configuration(["api.anthropic.com", "github.com"], AgentGateway);

        Assert.Contains("api.anthropic.com api.anthropic.com:443;", configuration);
        Assert.Contains("github.com github.com:443;", configuration);
        Assert.Contains("default 127.0.0.1:1;", configuration);
        Assert.Contains("ssl_preread on;", configuration);
        Assert.DoesNotContain("listen 80;", configuration);
    }

    [Fact]
    public void The_relay_passes_its_own_port_on_to_the_Agent_Gateway_and_to_no_other_port_of_the_box()
    {
        var configuration = EgressRelay.Configuration(["github.com"], AgentGateway);

        Assert.Contains($"listen 8080; proxy_pass {EgressRelay.BoxsIPv4AddressToFillIn}:5159;", configuration);
        Assert.Single(configuration.Split('\n'), line => line.Contains(EgressRelay.BoxsIPv4AddressToFillIn, StringComparison.Ordinal));
    }

    [Fact]
    public void The_relay_reaches_the_box_at_its_IPv4_address_as_Docker_Desktop_also_names_an_IPv6_one_it_cant_reach()
    {
        var starting = EgressRelay.Starting("SOFA_RELAY_CONFIGURATION");

        Assert.Contains("$2 == \"host.docker.internal\" && $1 !~ /:/", starting);
        Assert.Contains($"sed \"s/{EgressRelay.BoxsIPv4AddressToFillIn}/$box/g\"", starting);
    }

    [Fact]
    public void Workers_reach_their_vendors_API_and_GitHub_and_nothing_else()
    {
        Assert.Equal(["api.anthropic.com", "platform.claude.com"], WhatWorkersReach.ApiOf(Vendor.Anthropic));
        Assert.Contains("github.com", WhatWorkersReach.Hosts);
        Assert.Contains("api.github.com", WhatWorkersReach.Hosts);
        Assert.DoesNotContain(WhatWorkersReach.Hosts, host => host.Contains("statsig", StringComparison.Ordinal));
    }

    [Fact]
    public void A_Worker_finds_every_name_it_may_reach_at_the_relay_and_the_Agent_Gateway_behind_it()
    {
        var placement = EgressRelay.PlacementBehind("sofa-workers-5159", "172.30.0.2", ["github.com", "api.anthropic.com"], []);

        Assert.Equal("sofa-workers-5159", placement.Network.Name);
        Assert.All(placement.Network.HostsAt.Values, address => Assert.Equal("172.30.0.2", address));
        Assert.Equal(new Uri("http://172.30.0.2:8080/"), placement.AgentGateway);
    }

    [Fact]
    public void A_changed_configuration_has_another_fingerprint_so_the_relay_is_started_again()
    {
        Assert.NotEqual(
            EgressRelay.FingerprintOf(EgressRelay.Configuration(["github.com"], AgentGateway)),
            EgressRelay.FingerprintOf(EgressRelay.Configuration(["github.com"], new Uri("http://host.docker.internal:6000"))));
    }

    [Fact]
    public void A_name_only_some_Runs_may_reach_passes_only_from_the_address_of_one_of_them()
    {
        var configuration = EgressRelay.Configuration(["github.com"], AgentGateway);
        var runs = EgressRelay.RunsEntries(new Dictionary<string, IReadOnlyList<string>>
        {
            ["172.30.0.5"] = ["registry.npmjs.org", "pkgs.example.com"],
        });

        Assert.Contains("map \"$remote_addr $ssl_preread_server_name\" $sofa_allowed {", configuration);
        Assert.Contains($"include {EgressRelay.RunsEntriesFile};", configuration);
        Assert.Contains("default $sofa_open_to_every_run;", configuration);
        Assert.Equal(
            "\"172.30.0.5 registry.npmjs.org\" registry.npmjs.org:443;\n\"172.30.0.5 pkgs.example.com\" pkgs.example.com:443;\n",
            runs);
    }

    [Fact]
    public void Implement_and_Integrate_reach_the_package_registries_and_its_Projects_own_hosts_and_a_read_only_Run_none()
    {
        var implement = WhatWorkersReach.HostsBeyondTheDefaultsFor(Sandbox.OwnBranch, ["pkgs.example.com", "registry.npmjs.org"], null);

        Assert.Equal(["registry.npmjs.org", "api.nuget.org", "pypi.org", "files.pythonhosted.org", "pkgs.example.com"], implement);
        Assert.Empty(WhatWorkersReach.HostsBeyondTheDefaultsFor(Sandbox.ReadOnly, ["pkgs.example.com"], null));
        Assert.Equal(implement, WhatWorkersReach.HostsBeyondTheDefaultsFor(Sandbox.IntegrationBranch, ["pkgs.example.com", "registry.npmjs.org"], null));
    }

    [Fact]
    public void A_Showcase_reaches_its_Previews_host_and_no_registry_and_no_other_Run_reaches_a_Preview()
    {
        Assert.Equal(["aaaa.web.pages.dev"], WhatWorkersReach.HostsBeyondTheDefaultsFor(Sandbox.Showcase, ["pkgs.example.com"], "https://aaaa.web.pages.dev/settings"));
        Assert.Empty(WhatWorkersReach.HostsBeyondTheDefaultsFor(Sandbox.Showcase, [], null));
        Assert.Empty(WhatWorkersReach.HostsBeyondTheDefaultsFor(Sandbox.Showcase, [], "not an address"));
        Assert.Empty(WhatWorkersReach.HostsBeyondTheDefaultsFor(Sandbox.ReadOnlyOnItsBranch, [], "https://aaaa.web.pages.dev"));
        Assert.DoesNotContain("aaaa.web.pages.dev", WhatWorkersReach.HostsBeyondTheDefaultsFor(Sandbox.OwnBranch, [], "https://aaaa.web.pages.dev"));
    }

    [Fact]
    public void A_Worker_finds_its_registries_at_the_relay_too()
    {
        var placement = EgressRelay.PlacementBehind("sofa-workers-5159", "172.30.0.2", ["github.com"], ["registry.npmjs.org"]);

        Assert.Equal("172.30.0.2", placement.Network.HostsAt["registry.npmjs.org"]);
        Assert.Equal("172.30.0.2", placement.Network.HostsAt["github.com"]);
    }

    [Theory]
    [InlineData("172.30.0.5\n", "172.30.0.5")]
    [InlineData("invalid IP\n", null)]
    [InlineData("", null)]
    [InlineData("<no value>", null)]
    public void A_containers_address_counts_only_once_Docker_gives_one_and_not_while_it_says_invalid_IP(string dockerSaid, string? address)
    {
        Assert.Equal(address, EgressRelay.AddressIn(dockerSaid));
    }
}
