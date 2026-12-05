using Sofa.Contracts.Flow;

namespace Sofa.Intake.Requests;

public static class ValidationModeLabels
{
    public const string Gated = "sofa:gated";

    public const string Autonomous = "sofa:autonomous";

    public static ValidationMode? ModeOf(string label) => label.Trim().ToLowerInvariant() switch
    {
        Gated => ValidationMode.Gated,
        Autonomous => ValidationMode.Autonomous,
        _ => null,
    };

    public static ValidationMode? ModeAmong(IEnumerable<string> labels) => labels.Select(ModeOf).LastOrDefault(mode => mode is not null);
}
