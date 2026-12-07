import { useState } from 'react'
import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { EditAndAccept } from './EditAndAccept'
import { RejectTheProposal } from './RejectTheProposal'
import { outcomeOf, pullRequestOf } from './proposals'
import { useAcceptingAProposal } from './queries'

type Proposal = components['schemas']['ProposalDetails']

export function DecideTheProposal({ workspaceId, proposal }: { workspaceId: string; proposal: Proposal }) {
  const accepting = useAcceptingAProposal()
  const [rejecting, setRejecting] = useState(false)

  if (proposal.state !== 'Proposed') {
    return (
      <div className="flex flex-col gap-1 border-t pt-4 text-sm">
        <p>{outcomeOf(proposal)}</p>
        {proposal.pullRequestUrl && (
          <a className="self-start underline underline-offset-4" href={proposal.pullRequestUrl}>
            {pullRequestOf(proposal.pullRequestUrl)}
          </a>
        )}
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-3 border-t pt-4">
      <div className="flex flex-wrap gap-2">
        <Button disabled={accepting.isPending} onClick={() => accepting.mutate({ params: { path: { workspaceId, proposalId: proposal.id } }, body: { decision: null, term: null } })}>
          Accept
        </Button>
        <EditAndAccept workspaceId={workspaceId} proposal={proposal} label="Edit and accept…" />
        {!rejecting && (
          <Button variant="outline" onClick={() => setRejecting(true)}>
            Reject…
          </Button>
        )}
      </div>
      {rejecting && <RejectTheProposal workspaceId={workspaceId} proposal={proposal} />}
      {accepting.error && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(accepting.error, 'Sofa couldn’t accept it.')}
        </p>
      )}
    </div>
  )
}
