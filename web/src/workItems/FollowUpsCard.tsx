import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { FollowUpList } from './FollowUpList'
import { findingOf } from './followUps'

type WorkItem = components['schemas']['WorkItemDetails']

export function FollowUpsCard({ workItem }: { workItem: WorkItem }) {
  const followsUp = workItem.followsUp
  const followUps = workItem.followUps ?? []
  if (!followsUp && followUps.length === 0) return null

  return (
    <Card size="sm">
      <CardHeader>
        <CardTitle>Follow-ups</CardTitle>
        <CardDescription>
          Under Autonomous, a Finding its Reviews settle as a follow-up becomes a Work Item of the same Request, planned, built, reviewed and merged on its own.
          The Request is done once every one of its roots is.
        </CardDescription>
      </CardHeader>
      <CardContent className="mt-3 flex flex-col gap-4 text-sm">
        {followsUp && (
          <section aria-label={`Follows up ${followsUp.key}`} className="flex flex-col gap-1">
            <h2 className="font-medium">Follows up {followsUp.key}</h2>
            <p>
              <Link
                to="/work-items/$workItemKey/$tab"
                params={{ workItemKey: followsUp.key, tab: 'findings' }}
                className="underline underline-offset-4"
              >
                {findingOf(followsUp.key, followsUp.finding)}
              </Link>
              : {followsUp.title}
            </p>
            {workItem.state === 'Blocked' && (
              <p className="text-muted-foreground">It waits for {followsUp.key} to reach the main branch before its Implement starts from it.</p>
            )}
          </section>
        )}
        {followUps.length > 0 && <FollowUpList followUps={followUps} />}
      </CardContent>
    </Card>
  )
}
