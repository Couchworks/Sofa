using Sofa.Flow.Labels;

namespace Sofa.UnitTests.Flow.Labels;

public sealed class LabelRulesTests
{
    public bool A_label_never_archived_is_not_stale() => !LabelRules.IsStaleNow(new Label(), new Clock());

    private sealed class Clock : TimeProvider;
}
