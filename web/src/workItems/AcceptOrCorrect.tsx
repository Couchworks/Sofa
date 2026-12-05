import { Link } from '@tanstack/react-router'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { AcceptTheStack } from './AcceptTheStack'
import { FileACorrection } from './FileACorrection'
import { unacceptedBelow } from './stack'
import { useAccepting } from './queries'
import type { WaitProps } from './waitProps'

export function AcceptOrCorrect({ workspaceId, projectKey, workItem, wait, theDocument }: WaitProps) {
  const accepting = useAccepting()
  const head = workItem.validation?.head ?? ''
  const corrections = (workItem.blocks?.blocking ?? []).filter((block) => block.ofACorrection)
  const below = unacceptedBelow(workItem)
  const accept = () =>
    accepting.mutate({
      params: {
        path: { workspaceId, key: projectKey, workItemKey: workItem.key },
      },
      body: { head },
    })

  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm">{wait.why}</p>
      {theDocument !== 'inFull' && (
        <Link className="text-sm underline underline-offset-4" to="/work-items/$workItemKey/$tab" params={{ workItemKey: workItem.key, tab: 'validation' }}>
          Open its Validation guide
        </Link>
      )}
      <div className="flex flex-wrap gap-2">
        {below.length > 0 ? (
          <AcceptTheStack workItem={workItem} below={below} accepting={accepting.isPending} onAccept={accept} />
        ) : (
          <Button disabled={accepting.isPending} onClick={accept}>
            Accept
          </Button>
        )}
        <FileACorrection workspaceId={workspaceId} projectKey={projectKey} workItem={workItem} />
      </div>
      {corrections.length > 0 && (
        <p className="text-sm">
          It waits for its Correction{corrections.length > 1 ? 's' : ''}, {corrections.map((block) => block.key).join(', ')}: accepting it alone merges it
          without
          {corrections.length > 1 ? ' them' : ' it'}.
        </p>
      )}
      {accepting.error && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(accepting.error, 'Sofa couldn’t accept it.')}
        </p>
      )}
    </div>
  )
}
