import { Link } from '@tanstack/react-router'
import { Badge } from '@/components/ui/badge'
import { headingOf, pullRequestOf, stateOf } from './proposals'
import { useProposalsOfAProject } from './queries'

export function ProposalsOfTheProject({ workspaceId, projectKey }: { workspaceId: string; projectKey: string }) {
  const proposals = useProposalsOfAProject(workspaceId, projectKey)
  if (!proposals.data) return null

  return (
    <section aria-labelledby="proposals-of-the-project" className="flex flex-col gap-3">
      <h2 id="proposals-of-the-project" className="font-heading font-medium">
        Proposals
      </h2>
      {proposals.data.length === 0 ? (
        <p className="text-muted-foreground text-sm">No decision or Term proposed for its Knowledge yet.</p>
      ) : (
        <ul aria-label="Proposals" className="divide-y rounded-lg border">
          {proposals.data.map((proposal) => (
            <li key={proposal.id} className="flex flex-col gap-1 px-4 py-3 text-sm">
              <div className="flex flex-wrap items-center gap-2">
                <Badge variant={proposal.state === 'Rejected' ? 'destructive' : proposal.state === 'Proposed' ? 'secondary' : 'outline'}>{stateOf(proposal)}</Badge>
                <span className="min-w-0 flex-1 basis-60 font-medium">{headingOf(proposal)}</span>
                {proposal.workItemKey && (
                  <Link to="/work-items/$workItemKey" params={{ workItemKey: proposal.workItemKey }} className="font-mono text-xs underline underline-offset-4">
                    {proposal.workItemKey}
                  </Link>
                )}
              </div>
              {proposal.reason && (
                <p>
                  <span className="text-muted-foreground">Why it was rejected: </span>
                  {proposal.reason}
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
      )}
    </section>
  )
}
