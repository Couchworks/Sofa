import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { findingOf, standingOfAFollowUp } from './followUps'

type RequestFollowUp = components['schemas']['RequestFollowUp']

export function FollowUpList({ followUps }: { followUps: RequestFollowUp[] }) {
  return (
    <section aria-label="Follow-ups of its Request" className="flex flex-col gap-1">
      <h2 className="text-sm font-medium">Follow-ups of its Request</h2>
      <ol className="divide-y text-sm">
        {followUps.map((followUp) => (
          <li key={followUp.key} className="flex flex-wrap items-baseline gap-x-3 gap-y-1 py-1.5">
            <Link className="font-mono underline-offset-4 hover:underline" to="/work-items/$workItemKey" params={{ workItemKey: followUp.key }}>
              {followUp.key}
            </Link>
            <span className="min-w-0 flex-1">{followUp.title}</span>
            <span className="text-muted-foreground">{findingOf(followUp.followsUpKey, followUp.finding)}</span>
            <span className="text-muted-foreground">{standingOfAFollowUp(followUp)}</span>
          </li>
        ))}
      </ol>
    </section>
  )
}
