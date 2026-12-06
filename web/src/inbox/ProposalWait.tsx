import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { Loading } from '@/components/Loading'
import { momentOf } from '@/lib/moments'
import { isNotFound, problemOf } from '@/lib/problems'
import { DecideTheProposal } from '@/workItems/DecideTheProposal'
import { ProposalBody } from '@/workItems/ProposalBody'
import { useProposal } from '@/workItems/queries'

type InboxItem = components['schemas']['InboxItemSummary']

export function ProposalWait({ workspaceId, item }: { workspaceId: string; item: InboxItem }) {
  const proposal = useProposal(workspaceId, item.subjectId)

  if (proposal.isPending) return <Loading what="the proposal" />
  if (proposal.isError) {
    return (
      <p className="text-muted-foreground text-sm">
        {item.detail}. {isNotFound(proposal.error) ? 'Sofa no longer keeps it.' : problemOf(proposal.error, 'Sofa couldn’t read it.')}
      </p>
    )
  }

  return (
    <div className="flex flex-col gap-4 text-sm">
      <div className="flex flex-col gap-1">
        <h3 className="font-medium">{item.detail}</h3>
        <p className="text-muted-foreground">
          Proposed by the {proposal.data.phase} of{' '}
          <Link to="/work-items/$workItemKey" params={{ workItemKey: proposal.data.workItemKey ?? item.workItemKey ?? '' }} className="underline underline-offset-4">
            {proposal.data.workItemKey ?? item.workItemKey}
          </Link>
          , {momentOf(proposal.data.proposedAt)}
        </p>
      </div>
      <ProposalBody proposal={proposal.data} />
      <DecideTheProposal workspaceId={workspaceId} proposal={proposal.data} />
    </div>
  )
}
