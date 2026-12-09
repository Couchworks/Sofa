using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Sofa.Execution.Workers.Codex;

public static partial class OpenAIForwarder
{
    public const int Port = 8080;
    public const string NamePrefix = "sofa-forwarder-";
    public const string ReadyPath = "/sofa-forwarder-ready";

    private const string SecretPrefix = "sofa_forwarder_secret_";

    public static string NameOf(Guid runId) => $"{NamePrefix}{runId}";

    public static Uri AddressAt(string address) => new($"http://{address}:{Port}/v1");

    public static string NewSecret() => SecretPrefix + Base64UrlOf(RandomNumberGenerator.GetBytes(32));

    public static string Configuration(string apiKey, string secret, Uri openAI)
    {
        if (!WhatAConfigurationCarries().IsMatch(apiKey) || !WhatAConfigurationCarries().IsMatch(secret))
        {
            throw new ArgumentException("The key and the secret hold only letters, digits, - and _, or the forwarder's configuration couldn't carry them.");
        }

        var upstream = openAI.GetLeftPart(UriPartial.Authority);
        return $$"""
            worker_processes 1;
            error_log /dev/stderr warn;
            events { worker_connections 256; }
            http {
              log_format forwarded '$remote_addr $request_method $uri $status $body_bytes_sent';
              access_log /dev/stdout forwarded;
              client_max_body_size 64m;
              map $uri $sofa_forwards {
                ~^/v1/(responses|responses/compact|models)(/[A-Za-z0-9._:-]+)?$ yes;
                default no;
              }
              server {
                listen {{Port}};
                location = {{ReadyPath}} { access_log off; return 204; }
                location / {
                  if ($sofa_forwards = no) { return 404; }
                  if ($http_authorization != "Bearer {{secret}}") { return 401; }
                  proxy_pass {{upstream}};
                  proxy_set_header Authorization "Bearer {{apiKey}}";
                  proxy_set_header Host {{openAI.Authority}};
                  proxy_ssl_server_name on;
                  proxy_ssl_verify on;
                  proxy_ssl_trusted_certificate /etc/ssl/certs/ca-certificates.crt;
                  proxy_http_version 1.1;
                  proxy_set_header Connection "";
                  proxy_buffering off;
                  proxy_request_buffering off;
                  proxy_read_timeout 1h;
                  proxy_send_timeout 1h;
                }
              }
            }
            """;
    }

    public static string Starting(string configurationVariable) =>
        $$"""
        printf '%s\n' "${{configurationVariable}}" > /etc/nginx/nginx.conf
        exec nginx -g 'daemon off;'
        """;

    private static string Base64UrlOf(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    [GeneratedRegex("^[A-Za-z0-9_-]+$")]
    private static partial Regex WhatAConfigurationCarries();
}
