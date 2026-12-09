using System.Text.Json;

namespace Sofa.Contracts.Execution;

public static class CodexLoginStatus
{
    public static readonly TimeSpan LastsUnrefreshedFor = TimeSpan.FromDays(30);

    public const string Script = """
        if codex login status 2>&1 | grep -qx 'Logged in using ChatGPT'; then chatgpt=true; else chatgpt=false; fi
        last_refresh=$(sed -n 's/.*"last_refresh": *"\([0-9T:.+Z-]*\)".*/\1/p' "$CODEX_HOME/auth.json" 2>/dev/null | head -n 1)
        printf '{"chatGpt":%s,"lastRefresh":"%s"}\n' "$chatgpt" "$last_refresh"
        """;

    public static SignInSeen? Read(string statusLine)
    {
        JsonElement status;
        try
        {
            status = JsonDocument.Parse(statusLine).RootElement;
        }
        catch (JsonException)
        {
            return null;
        }

        if (status.ValueKind != JsonValueKind.Object || !status.TryGetProperty("chatGpt", out var chatGpt)
            || chatGpt.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return null;
        }

        if (chatGpt.ValueKind == JsonValueKind.False)
        {
            return new SignInSeen(false, null);
        }

        var lastRefreshed = status.TryGetProperty("lastRefresh", out var lastRefresh)
            && lastRefresh.ValueKind == JsonValueKind.String
            && DateTimeOffset.TryParse(lastRefresh.GetString(), out var parsed)
                ? parsed
                : (DateTimeOffset?)null;
        return new SignInSeen(true, lastRefreshed + LastsUnrefreshedFor);
    }
}
