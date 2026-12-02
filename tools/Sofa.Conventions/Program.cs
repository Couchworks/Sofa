using Sofa.Conventions;

IReadOnlyList<Finding> findings = args switch
{
    ["code", .. var roots] => CodeConventions.In(roots),
    ["commits"] => CommitMessages.In(Console.In.ReadToEnd()),
    ["branch", var name] => BranchNames.Of(name),
    _ => throw new ArgumentException("Run as: code <folder>… | commits (messages on stdin, each \"<sha>\\n<message>\" ended by NUL) | branch <name>"),
};

foreach (var finding in findings)
{
    Console.WriteLine(finding.Annotation);
}

return findings.Any(finding => finding.Level == Level.Error) ? 1 : 0;
