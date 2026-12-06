import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { EditAndAccept } from './EditAndAccept'
import { ProposalBody } from './ProposalBody'
import { headingOf, stateOf, waitsAtTheGate } from './proposals'

type Proposal = components['schemas']['ProposalDetails']

type Props = { workspaceId: string; proposals: Proposal[]; unticked: string[]; onToggle: (proposalId: string) => void; onEdited: (proposalId: string) => void }

export function GateProposals({ workspaceId, proposals, unticked, onToggle, onEdited }: Props) {
  return (
    <section aria-labelledby={`gate-proposals-${proposals[0].runId}`} className="flex flex-col gap-3">
      <div className="flex flex-col gap-1">
        <p id={`gate-proposals-${proposals[0].runId}`} className="font-medium">
          Proposed with the plan, for the Project’s Knowledge
        </p>
        <p className="text-sm">Approving the plan accepts those ticked. Any you untick wait in the Inbox; one you edit is accepted on its own.</p>
      </div>
      <ul aria-label="Proposals at the Gate" className="flex flex-col gap-4">
        {proposals.map((proposal) => (
          <li key={proposal.id} className="flex flex-col gap-2 border-l-2 pl-3 text-sm">
            <div className="flex flex-wrap items-start gap-2">
              {waitsAtTheGate(proposal) ? (
                <>
                  <label className="flex flex-1 basis-60 items-start gap-2 font-medium">
                    <input type="checkbox" className="mt-1" checked={!unticked.includes(proposal.id)} onChange={() => onToggle(proposal.id)} />
                    {headingOf(proposal)}
                  </label>
                  <EditAndAccept workspaceId={workspaceId} proposal={proposal} label="Edit" size="sm" onAccepted={() => onEdited(proposal.id)} />
                </>
              ) : (
                <>
                  <span className="flex-1 basis-60 font-medium">{headingOf(proposal)}</span>
                  <Badge variant="outline">{stateOf(proposal)}</Badge>
                </>
              )}
            </div>
            <ProposalBody proposal={proposal} />
          </li>
        ))}
      </ul>
    </section>
  )
}
