import { Button } from '@/components/ui/button'
import { isNotFound, problemOf } from '@/lib/problems'
import { NotFound } from './NotFound'

export function LoadFailed({ error, couldNot, onRetry }: { error: unknown; couldNot: string; onRetry: () => unknown }) {
  if (isNotFound(error)) return <NotFound problem={problemOf(error, couldNot)} />
  return (
    <div role="alert" className="border-destructive/40 flex flex-col items-start gap-2 rounded-lg border p-4 text-sm">
      <p className="text-destructive">{problemOf(error, couldNot)}</p>
      <Button size="sm" variant="outline" onClick={() => void onRetry()}>
        Try again
      </Button>
    </div>
  )
}
