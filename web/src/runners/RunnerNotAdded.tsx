import { problemOf } from '@/lib/problems'
import { Alert, AlertTitle } from '@/components/ui/alert'

export function RunnerNotAdded({ error }: { error: unknown }) {
  return (
    <Alert variant="destructive">
      <AlertTitle>{problemOf(error, 'The Runner couldn’t be added')}</AlertTitle>
    </Alert>
  )
}
