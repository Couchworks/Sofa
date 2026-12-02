import { useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { Textarea } from '@/components/Textarea'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { Contribution } from './Contribution'
import { useApproving, useSendingBack } from './queries'

type SendingBack = { comment: string }

type Props = { workspaceId: string; projectKey: string; workItem: WorkItem; wait: Wait }

type WorkItem = components['schemas']['WorkItemDetails']

type Wait = components['schemas']['WaitDetails']

export function ApproveOrSendBack({ workspaceId, projectKey, workItem, wait }: Props) {
  const form = useForm<SendingBack>({ defaultValues: { comment: '' } })
  const comment = useWatch({ control: form.control, name: 'comment' })
  const path = { workspaceId, key: projectKey, workItemKey: workItem.key, phase: workItem.phase! }
  const approving = useApproving()
  const sendingBack = useSendingBack()
  const failure = approving.error ?? sendingBack.error
  const deciding = approving.isPending || sendingBack.isPending
  const sendBack = form.handleSubmit((values) => sendingBack.mutate({ params: { path }, body: { comment: values.comment.trim() } }))

  return (
    <div className="flex flex-col gap-4">
      <Contribution workspaceId={workspaceId} runId={wait.waitId} />
      <div className="flex flex-col gap-2 border-t pt-4">
        <div>
          <Button disabled={deciding} onClick={() => approving.mutate({ params: { path } })}>
            Approve the {workItem.phase}
          </Button>
        </div>
        <Field id={`send-back-${wait.waitId}`} label="Or send it back, saying what to change" className="contents">
          <Textarea {...form.register('comment')} />
        </Field>
        <div>
          <Button variant="outline" disabled={deciding || comment.trim().length === 0} onClick={() => void sendBack()}>
            Send back
          </Button>
        </div>
        {failure && (
          <p role="alert" className="text-destructive text-sm">
            {problemOf(failure, 'The decision couldn’t be taken.')}
          </p>
        )}
      </div>
    </div>
  )
}
