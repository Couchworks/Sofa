import { Link } from '@tanstack/react-router'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { useAccepting } from './queries'
import type { WaitProps } from './waitProps'

export function AcceptOrCorrect({ workspaceId, projectKey, workItem, wait, theDocument }: WaitProps) {
  const accepting = useAccepting()
  const head = workItem.validation?.head ?? ''

  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm">{wait.why}</p>
      {theDocument !== 'inFull' && (
        <Link className="text-sm underline underline-offset-4" to="/work-items/$workItemKey/$tab" params={{ workItemKey: workItem.key, tab: 'validation' }}>
          Open its Validation guide
        </Link>
      )}
      <div className="flex flex-wrap gap-2">
        <Button
          disabled={accepting.isPending}
          onClick={() => accepting.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } }, body: { head } })}
        >
          Accept
        </Button>
        <Button variant="outline" disabled aria-describedby={`correction-${workItem.key}`}>
          File a Correction
        </Button>
      </div>
      <p id={`correction-${workItem.key}`} className="text-xs">
        Filing a Correction from Sofa comes next; until then, file an issue for Sofa saying what to change.
      </p>
      {accepting.error && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(accepting.error, 'Sofa couldn’t accept it.')}
        </p>
      )}
    </div>
  )
}
