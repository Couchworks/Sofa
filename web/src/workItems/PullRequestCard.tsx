import type { components } from '@/api/schema'
import { Card, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { momentOf } from '@/lib/moments'

type WorkItem = components['schemas']['WorkItemDetails']

export function PullRequestCard({ workItem }: { workItem: WorkItem }) {
  const pull = workItem.pullRequest
  return (
    <Card size="sm">
      <CardHeader>
        <CardTitle>Pull request</CardTitle>
        <CardDescription>
          {pull ? (
            <>
              <a className="underline underline-offset-4" href={pull.url}>
                {pull.repository}#{String(pull.number)}
              </a>{' '}
              is {pull.state === 'ClosedUnmerged' ? 'closed without being merged' : pull.state.toLowerCase()}
              {workItem.doneAt && `; the Work Item was done on ${momentOf(workItem.doneAt)}`}.
            </>
          ) : (
            'None yet: Implement opens one.'
          )}
        </CardDescription>
      </CardHeader>
    </Card>
  )
}
