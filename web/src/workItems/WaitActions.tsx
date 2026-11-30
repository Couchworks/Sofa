import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { api } from '@/api/client'
import type { components } from '@/api/schema'
import { Textarea } from '@/components/Textarea'
import { problemOf } from '@/components/workspace'
import { Button } from '@/components/ui/button'
import { Label } from '@/components/ui/label'
import { isAboutTheInbox, isAboutWorkItems } from '@/live/liveConnection'
import { Contribution } from './Contribution'
import { Markdown } from './Markdown'

type WorkItem = components['schemas']['WorkItemDetails']
type Wait = components['schemas']['WaitDetails']

type Props = { workspaceId: string; projectKey: string; workItem: WorkItem; wait: Wait }

function useSettled() {
  const queries = useQueryClient()
  return () => void queries.invalidateQueries({ predicate: (query) => isAboutWorkItems(query) || isAboutTheInbox(query) })
}

export function WaitActions(props: Props) {
  switch (props.wait.kind) {
    case 'Question':
      return <AnswerTheQuestion {...props} />
    case 'Approval':
      return <ApproveOrSendBack {...props} />
    case 'RunGoneWrong':
      return <RetryTheRun {...props} />
    case 'PullRequestConflicting':
      return <ResolveTheConflict {...props} />
    case 'FixRoundsRunOut':
      return <OneMoreRoundOrLeaveAsIs {...props} />
    case 'MergeRefused':
      return <p className="text-sm">{props.wait.why}</p>
    case 'PullRequestClosedUnmerged':
      return (
        <p className="text-sm">
          {props.wait.why} Reopen it on GitHub to wait for it again
          {props.workItem.pullRequest && (
            <>
              {': '}
              <a className="underline underline-offset-4" href={props.workItem.pullRequest.url}>
                {props.workItem.pullRequest.repository}#{String(props.workItem.pullRequest.number)}
              </a>
            </>
          )}
          .
        </p>
      )
  }
}

function AnswerTheQuestion({ workspaceId, projectKey, workItem, wait }: Props) {
  const [answer, setAnswer] = useState('')
  const settled = useSettled()
  const answering = api.useMutation('post', '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}/questions/{questionId}/answer', {
    onSuccess: settled,
  })
  const question = workItem.questions.find((asked) => asked.id === wait.waitId)
  const id = `answer-${wait.waitId}`

  return (
    <form
      aria-label={`Answer ${workItem.key}'s Question`}
      className="flex flex-col gap-2"
      onSubmit={(event) => {
        event.preventDefault()
        answering.mutate({
          params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key, questionId: wait.waitId } },
          body: { answer: answer.trim() },
        })
      }}
    >
      <Markdown>{question?.text ?? wait.why}</Markdown>
      <Label htmlFor={id}>Your answer</Label>
      <Textarea id={id} value={answer} onChange={(event) => setAnswer(event.target.value)} />
      <p className="text-muted-foreground text-xs">A new {question?.phase ?? ''} Run reads it. Answering here also settles the Question on the issue.</p>
      <div>
        <Button type="submit" disabled={answer.trim().length === 0 || answering.isPending}>
          Answer
        </Button>
      </div>
      {answering.isError && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(answering.error, 'The answer couldn’t be given.')}
        </p>
      )}
    </form>
  )
}

function ApproveOrSendBack({ workspaceId, projectKey, workItem, wait }: Props) {
  const [comment, setComment] = useState('')
  const settled = useSettled()
  const path = { workspaceId, key: projectKey, workItemKey: workItem.key, phase: workItem.phase! }
  const approving = api.useMutation('post', '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}/phases/{phase}/approval', {
    onSuccess: settled,
  })
  const sendingBack = api.useMutation('post', '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}/phases/{phase}/sending-back', {
    onSuccess: settled,
  })
  const failure = approving.error ?? sendingBack.error
  const deciding = approving.isPending || sendingBack.isPending
  const id = `send-back-${wait.waitId}`

  return (
    <div className="flex flex-col gap-4">
      <Contribution workspaceId={workspaceId} runId={wait.waitId} />
      <div className="flex flex-col gap-2 border-t pt-4">
        <div>
          <Button disabled={deciding} onClick={() => approving.mutate({ params: { path } })}>
            Approve the {workItem.phase}
          </Button>
        </div>
        <Label htmlFor={id}>Or send it back, saying what to change</Label>
        <Textarea id={id} value={comment} onChange={(event) => setComment(event.target.value)} />
        <div>
          <Button
            variant="outline"
            disabled={deciding || comment.trim().length === 0}
            onClick={() => sendingBack.mutate({ params: { path }, body: { comment: comment.trim() } })}
          >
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

function ResolveTheConflict({ workspaceId, projectKey, workItem, wait }: Props) {
  const settled = useSettled()
  const resolving = api.useMutation('post', '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}/pull-request/resolution', {
    onSuccess: settled,
  })
  const pullRequest = workItem.pullRequest

  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm">
        {wait.why}
        {pullRequest && (
          <>
            {' '}
            <a className="underline underline-offset-4" href={pullRequest.url}>
              {pullRequest.repository}#{String(pullRequest.number)}
            </a>
          </>
        )}
      </p>
      <p className="text-muted-foreground text-xs">
        Resolve starts a Run of Implement that merges the main branch into its branch, resolves the conflict and pushes. Or resolve it on GitHub yourself, and {workItem.key} waits for its pull request again.
      </p>
      <div>
        <Button
          disabled={resolving.isPending}
          onClick={() => resolving.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } } })}
        >
          Resolve
        </Button>
      </div>
      {resolving.isError && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(resolving.error, 'The conflict couldn’t be sent to resolve.')}
        </p>
      )}
    </div>
  )
}

function OneMoreRoundOrLeaveAsIs({ workspaceId, projectKey, workItem, wait }: Props) {
  const settled = useSettled()
  const path = { workspaceId, key: projectKey, workItemKey: workItem.key }
  const oneMoreRound = api.useMutation('post', '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}/review/one-more-round', {
    onSuccess: settled,
  })
  const leavingAsIs = api.useMutation('post', '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}/review/leaving-as-is', {
    onSuccess: settled,
  })
  const failure = oneMoreRound.error ?? leavingAsIs.error
  const deciding = oneMoreRound.isPending || leavingAsIs.isPending

  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm">{wait.why}</p>
      <p className="text-muted-foreground text-xs">
        One more round sends the fixes still open back to Implement, and the whole Review runs again. Leave as is files each of them as a follow-up, a new
        issue, and {workItem.key} waits for its pull request.
      </p>
      <div className="flex flex-wrap gap-2">
        <Button disabled={deciding} onClick={() => oneMoreRound.mutate({ params: { path } })}>
          One more round
        </Button>
        <Button variant="outline" disabled={deciding} onClick={() => leavingAsIs.mutate({ params: { path } })}>
          Leave as is
        </Button>
      </div>
      {failure && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(failure, 'Sofa couldn’t do that.')}
        </p>
      )}
    </div>
  )
}

function RetryTheRun({ workspaceId, projectKey, workItem, wait }: Props) {
  const settled = useSettled()
  const retrying = api.useMutation('post', '/api/workspaces/{workspaceId}/runs/{runId}/retry', { onSuccess: settled })
  const goingOnWithout = api.useMutation('post', '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}/runs/{runId}/going-on-without', {
    onSuccess: settled,
  })
  const failure = retrying.error ?? goingOnWithout.error
  const deciding = retrying.isPending || goingOnWithout.isPending

  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm">{wait.why}</p>
      {wait.mayGoOnWithoutIt && (
        <p className="text-muted-foreground text-xs">
          It is one Run of a Panel: retry it, or go on without it, and the Lead synthesises the plans that finished without it.
        </p>
      )}
      <div className="flex flex-wrap gap-2">
        <Button disabled={deciding} onClick={() => retrying.mutate({ params: { path: { workspaceId, runId: wait.waitId } } })}>
          Retry
        </Button>
        {wait.mayGoOnWithoutIt && (
          <Button
            variant="outline"
            disabled={deciding}
            onClick={() =>
              goingOnWithout.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key, runId: wait.waitId } } })
            }
          >
            Go on without it
          </Button>
        )}
      </div>
      {failure && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(failure, 'Sofa couldn’t do that.')}
        </p>
      )}
    </div>
  )
}
