using System.Text;
using Sofa.Contracts.Knowledge;

namespace Sofa.AgentGateway.WorkItems;

public static class ProposalsText
{
    public static string Of(ProposalsRead? proposals)
    {
        if (proposals is null or ProposalsRead.Kept { Proposals.Count: 0 })
        {
            return "";
        }

        var text = new StringBuilder();
        text.AppendLine("## Decisions and Terms it proposed");
        text.AppendLine();
        switch (proposals)
        {
            case ProposalsRead.Kept { Proposals: var kept }:
                foreach (var proposal in kept)
                {
                    text.AppendLine(Of(proposal));
                    text.AppendLine();
                }

                break;
            case ProposalsRead.Unread { Why: var why }:
                text.AppendLine($"*Sofa couldn't read its proposals now: {why}*");
                text.AppendLine();
                break;
        }

        return text.ToString();
    }

    private static string Of(ProposalDetails proposal)
    {
        var what = proposal.Decision is { } decision ? $"Decision \"{decision.Title}\"" : $"Term \"{proposal.Term!.Name}\"";
        var said = proposal.Decision?.Decision ?? proposal.Term!.Definition;
        var state = proposal switch
        {
            { State: ProposalState.Proposed } => "*Proposed: no User has accepted or rejected it yet.*",
            { State: ProposalState.Accepted, Edited: true } => "*Accepted* as a User edited it, and waiting to be Published.",
            { State: ProposalState.Accepted } => "*Accepted*, and waiting to be Published.",
            { State: ProposalState.Rejected } => $"*Rejected:* {proposal.Reason}",
            { State: ProposalState.Published, PullRequestUrl: { } url } => $"*Published* in {url}.",
            _ => "*Published*.",
        };
        return $"### {what}, proposed in the {proposal.Phase} Phase by Run {proposal.RunId}\n\n{said.Trim()}\n\n{state}";
    }
}
