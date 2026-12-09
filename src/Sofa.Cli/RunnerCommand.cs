using Sofa.Contracts.Flow;

namespace Sofa.Cli;

public sealed record RunnerCommand(string Command, string Runner, Vendor? Vendor)
{
    public const string VendorOption = "--vendor";

    public static RunnerCommand? Parse(string[] args)
    {
        if (args is not ["runner", var command and ("login" or "status"), .. var rest])
        {
            return null;
        }

        var vendorAt = Array.IndexOf(rest, VendorOption);
        if (vendorAt < 0)
        {
            return rest is [var runner] ? new RunnerCommand(command, runner, null) : null;
        }

        var named = Enum.GetValues<Vendor>()
            .Where(vendor => rest.ElementAtOrDefault(vendorAt + 1) is { } text && vendor.ToString().Equals(text, StringComparison.OrdinalIgnoreCase))
            .Select(vendor => (Vendor?)vendor)
            .SingleOrDefault();
        return named is not null && rest.Where((_, at) => at != vendorAt && at != vendorAt + 1).ToArray() is [var namedRunner]
            ? new RunnerCommand(command, namedRunner, named)
            : null;
    }
}
