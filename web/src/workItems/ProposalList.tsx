import { Badge } from '@/components/ui/badge'
import { Markdown } from './Markdown'
import { headingOf, proposalStates, pullRequestOf } from './proposals'
import { useProposals } from './queries'

export function ProposalList({ workspaceId, runId }: { workspaceId: string; runId: string }) {
  const proposals = useProposals(workspaceId, runId)
  if (!proposals.data || proposals.data.length === 0) return null

  return (
    <section aria-labelledby={`proposals-${runId}`} className="flex flex-col gap-3">
      <h3 id={`proposals-${runId}`} className="font-medium">
        Proposed for the Project’s Knowledge
      </h3>
      <ul aria-label="Proposed for the Project’s Knowledge" className="flex flex-col gap-3">
        {proposals.data.map((proposal) => (
          <li key={proposal.id} className="flex flex-col gap-1 border-l-2 pl-3 text-sm">
            <div className="flex flex-wrap items-center gap-2">
              <h4 className="font-medium">{headingOf(proposal)}</h4>
              <Badge variant={proposal.state === 'Rejected' ? 'destructive' : 'outline'}>{proposalStates[proposal.state]}</Badge>
            </div>
            {proposal.decision && <Markdown>{proposal.decision.decision}</Markdown>}
            {proposal.term && (
              <>
                <p>{proposal.term.definition}</p>
                {proposal.term.avoid && proposal.term.avoid.length > 0 && (
                  <p className="text-muted-foreground">Avoid: {proposal.term.avoid.join(', ')}</p>
                )}
              </>
            )}
            {proposal.reason && (
              <p>
                <span className="text-muted-foreground">Why it was rejected: </span>
                <span>{proposal.reason}</span>
              </p>
            )}
            {proposal.pullRequestUrl && (
              <a className="self-start underline underline-offset-4" href={proposal.pullRequestUrl}>
                {pullRequestOf(proposal.pullRequestUrl)}
              </a>
            )}
          </li>
        ))}
      </ul>
    </section>
  )
}
