import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { useWithdrawingTheAccept } from './queries'
import type { WaitProps } from './waitProps'

export function WithdrawTheAccept({ workspaceId, projectKey, workItem, wait }: WaitProps) {
  const withdrawing = useWithdrawingTheAccept()
  const started = workItem.validation?.mergeStarted ?? false

  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm">{started ? `${wait.why} Its merge has started.` : wait.why}</p>
      {!started && (
        <div>
          <Button
            variant="outline"
            disabled={withdrawing.isPending}
            onClick={() => withdrawing.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } } })}
          >
            Withdraw the Accept
          </Button>
        </div>
      )}
      {withdrawing.error && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(withdrawing.error, 'Sofa couldn’t withdraw it.')}
        </p>
      )}
    </div>
  )
}
