using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Sofa.Execution.Workers;

public static class EgressRelay
{
    public const int AgentGatewayPort = 8080;
    public const int TlsPort = 443;
    public const string BoxAsTheRelaySeesIt = "host.docker.internal";

    public const string RunsEntriesFile = "/etc/nginx/sofa-runs.conf";
    public const string BoxsIPv4AddressToFillIn = "__SOFA_BOX_IPV4__";

    private const string NowhereToRelayTo = "127.0.0.1:1";
    private const string DockersOwnResolver = "127.0.0.11";

    public static string Configuration(IReadOnlyList<string> hosts, Uri agentGateway) =>
        $$"""
        worker_processes 1;
        error_log /dev/stderr warn;
        events { worker_connections 1024; }
        stream {
          resolver {{DockersOwnResolver}} valid=60s ipv6=off;
          log_format relayed '$remote_addr $ssl_preread_server_name $status $bytes_sent $bytes_received';
          access_log /dev/stdout relayed;
          map $ssl_preread_server_name $sofa_open_to_every_run {
        {{string.Join('\n', hosts.Select(host => $"    {host} {host}:{TlsPort};"))}}
            default {{NowhereToRelayTo}};
          }
          map "$remote_addr $ssl_preread_server_name" $sofa_allowed {
            include {{RunsEntriesFile}};
            default $sofa_open_to_every_run;
          }
          server { listen {{TlsPort}}; ssl_preread on; proxy_connect_timeout 10s; proxy_pass $sofa_allowed; }
          server { listen {{AgentGatewayPort}}; proxy_pass {{(agentGateway.Host == BoxAsTheRelaySeesIt ? BoxsIPv4AddressToFillIn : agentGateway.Host)}}:{{agentGateway.Port}}; }
        }
        """;

    public static string Starting(string configurationVariable) =>
        $$"""
        box=$(awk '$2 == "{{BoxAsTheRelaySeesIt}}" && $1 !~ /:/ { print $1; exit }' /etc/hosts)
        : > {{RunsEntriesFile}}
        printf '%s\n' "${{configurationVariable}}" | sed "s/{{BoxsIPv4AddressToFillIn}}/$box/g" > /etc/nginx/nginx.conf
        exec nginx -g 'daemon off;'
        """;

    public static string TakingRunsEntries(string variable) =>
        $$"""
        serving() { for p in /proc/[0-9]*; do case "$(tr '\0' ' ' < "$p/cmdline" 2>/dev/null)" in "nginx: worker process "|"nginx: worker process") echo "${p#/proc/}";; esac; done; }
        before=" $(serving | tr '\n' ' ') "
        printf '%s' "${{variable}}" > {{RunsEntriesFile}}.next && mv -f {{RunsEntriesFile}}.next {{RunsEntriesFile}} && nginx -t -q && nginx -s reload || exit 1
        tries=0
        while [ $tries -lt 100 ]; do
          now=$(serving)
          old=no
          for pid in $now; do case "$before" in *" $pid "*) old=yes;; esac; done
          [ -n "$now" ] && [ $old = no ] && exit 0
          tries=$((tries + 1))
          sleep 0.05
        done
        exit 1
        """;

    public static string? AddressIn(string dockerSaid) =>
        IPAddress.TryParse(dockerSaid.Trim(), out var address) && address.AddressFamily == AddressFamily.InterNetwork
            ? address.ToString()
            : null;

    public static string FingerprintOf(string configuration) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(configuration)))[..16];

    public static string RunsEntries(IReadOnlyDictionary<string, IReadOnlyList<string>> hostsEachAddressReaches) =>
        string.Concat(hostsEachAddressReaches.SelectMany(each =>
            each.Value.Select(host => $"\"{each.Key} {host}\" {host}:{TlsPort};\n")));

    public static WorkerPlacement PlacementBehind(
        string network, string relayAddress, IReadOnlyList<string> hosts, IReadOnlyList<string> beyondTheDefaults) =>
        new(new WorkerNetwork(network, hosts.Concat(beyondTheDefaults).Distinct().ToDictionary(host => host, _ => relayAddress)),
            new Uri($"http://{relayAddress}:{AgentGatewayPort}/"));
}
