import { useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { Textarea } from '@/components/Textarea'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { useRejectingAProposal } from './queries'

type Proposal = components['schemas']['ProposalDetails']

type Rejecting = { reason: string }

export function RejectTheProposal({ workspaceId, proposal }: { workspaceId: string; proposal: Proposal }) {
  const rejecting = useRejectingAProposal()
  const form = useForm<Rejecting>({ defaultValues: { reason: '' } })
  const reason = useWatch({ control: form.control, name: 'reason' })
  const reject = form.handleSubmit((values) => rejecting.mutate({ params: { path: { workspaceId, proposalId: proposal.id } }, body: { reason: values.reason.trim() } }))

  return (
    <form aria-label="Reject the proposal" className="flex flex-col gap-2" onSubmit={(event) => void reject(event)}>
      <Field id={`reject-${proposal.id}`} label="Why reject it? Later Runs read your reason." className="contents">
        <Textarea autoFocus {...form.register('reason')} />
      </Field>
      <div>
        <Button type="submit" variant="outline" disabled={rejecting.isPending || reason.trim().length === 0}>
          Reject
        </Button>
      </div>
      {rejecting.error && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(rejecting.error, 'Sofa couldn’t reject it.')}
        </p>
      )}
    </form>
  )
}
