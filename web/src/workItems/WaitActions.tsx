import type { components } from '@/api/schema'
import { AnswerTheQuestion } from './AnswerTheQuestion'
import { ApproveOrSendBack } from './ApproveOrSendBack'
import { ResolveTheConflict } from './ResolveTheConflict'
import { OneMoreRoundOrLeaveAsIs } from './OneMoreRoundOrLeaveAsIs'
import { RetryTheRun } from './RetryTheRun'
import { RetryOrGoOnWithoutAPreview } from './RetryOrGoOnWithoutAPreview'

type WorkItem = components['schemas']['WorkItemDetails']
type Wait = components['schemas']['WaitDetails']

type Props = { workspaceId: string; projectKey: string; workItem: WorkItem; wait: Wait; theDocument?: 'inFull' | 'summarised' | 'linked' }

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
    case 'PreviewNotReady':
      return <RetryOrGoOnWithoutAPreview {...props} />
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
