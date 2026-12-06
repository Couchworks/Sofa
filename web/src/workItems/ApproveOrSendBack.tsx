import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { Textarea } from '@/components/Textarea'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { Contribution } from './Contribution'
import { GateProposals } from './GateProposals'
import { useApproving, useSendingBack } from './queries'
import { useProposalsAtTheGate } from './useProposalsAtTheGate'

type SendingBack = { comment: string }

type Props = { workspaceId: string; projectKey: string; workItem: WorkItem; wait: Wait; theDocument?: 'inFull' | 'summarised' | 'linked' }

type WorkItem = components['schemas']['WorkItemDetails']

type Wait = components['schemas']['WaitDetails']

export function ApproveOrSendBack({ workspaceId, projectKey, workItem, wait, theDocument = 'inFull' }: Props) {
  const showsTheDocument = theDocument !== 'linked'
  const form = useForm<SendingBack>({ defaultValues: { comment: '' } })
  const comment = useWatch({ control: form.control, name: 'comment' })
  const path = { workspaceId, key: projectKey, workItemKey: workItem.key, phase: workItem.phase! }
  const approving = useApproving()
  const sendingBack = useSendingBack()
  const failure = approving.error ?? sendingBack.error
  const deciding = approving.isPending || sendingBack.isPending
  const [writingBack, setWritingBack] = useState(showsTheDocument)
  const { onTheGate, unticked, heldBack, toggle, holdBack } = useProposalsAtTheGate(workspaceId, projectKey, workItem, wait.waitId)
  const approve = () => approving.mutate({ params: { path }, body: heldBack.length > 0 ? { heldBack } : undefined })
  const sendBack = form.handleSubmit((values) => sendingBack.mutate({ params: { path }, body: { comment: values.comment.trim() } }))

  return (
    <div className="flex flex-col gap-4">
      {showsTheDocument ? (
        <Contribution workspaceId={workspaceId} runId={wait.waitId} summarised={theDocument === 'summarised'} withProposals={workItem.phase !== 'Plan'} />
      ) : (
        workItem.phase && (
          <Link to="/work-items/$workItemKey/$tab" params={{ workItemKey: workItem.key, tab: workItem.phase.toLowerCase() }} className="text-sm underline underline-offset-4">
            Read the {workItem.phase.toLowerCase()} in full
          </Link>
        )
      )}
      {onTheGate.length > 0 && <GateProposals workspaceId={workspaceId} proposals={onTheGate} unticked={unticked} onToggle={toggle} onEdited={holdBack} />}
      <div className={`flex flex-col gap-2 ${showsTheDocument || onTheGate.length > 0 ? 'border-t pt-4' : ''}`}>
        <div className="flex flex-wrap gap-2">
          <Button disabled={deciding} onClick={approve}>
            Approve the {workItem.phase}
          </Button>
          {!writingBack && (
            <Button variant="outline" onClick={() => setWritingBack(true)}>
              Send back…
            </Button>
          )}
        </div>
        {writingBack && (
          <>
            <Field id={`send-back-${wait.waitId}`} label="Or send it back, saying what to change" className="contents">
              <Textarea autoFocus={!showsTheDocument} {...form.register('comment')} />
            </Field>
            <div>
              <Button variant="outline" disabled={deciding || comment.trim().length === 0} onClick={() => void sendBack()}>
                Send back
              </Button>
            </div>
          </>
        )}
        {failure && (
          <p role="alert" className="text-destructive text-sm">
            {problemOf(failure, 'The decision couldn’t be taken.')}
          </p>
        )}
      </div>
    </div>
  )
}
