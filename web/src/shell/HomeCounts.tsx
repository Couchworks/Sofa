import { Link } from '@tanstack/react-router'
import { stateChoices } from '@/workItems/listSearch'
import { useRuns, useWorkItemsOfTheWorkspace } from '@/workItems/queries'
import { useInbox } from '@/inbox/queries'

export function HomeCounts({ workspaceId }: { workspaceId: string }) {
  const inbox = useInbox(workspaceId)
  const underWay = useWorkItemsOfTheWorkspace(workspaceId, { state: stateChoices.open.states, phase: [], project: [] })
  const running = useRuns(workspaceId, ['Running'])
  const counts = [
    { label: 'Waiting for you', count: inbox.data?.length, link: { to: '/inbox' } as const },
    { label: 'Work Items under way', count: underWay.data?.length, link: { to: '/work-items' } as const },
    { label: 'Runs running now', count: running.data?.length, link: { to: '/runs', search: { state: 'underWay' as const } } },
  ]
  return (
    <ul aria-label="At a glance" className="grid grid-cols-3 gap-2 sm:gap-4">
      {counts.map(({ label, count, link }) => (
        <li key={label}>
          <Link {...link} className="hover:bg-muted/40 flex h-full flex-col gap-1 rounded-lg border p-3 sm:p-4">
            <span className="text-muted-foreground text-xs sm:text-sm">{label}</span>
            <span className="text-2xl font-medium tabular-nums sm:text-3xl">{count ?? '…'}</span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
