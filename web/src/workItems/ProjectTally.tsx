import { Link } from '@tanstack/react-router'
import { tallied, tallyOf } from './listSearch'
import { useWorkItemsOfTheWorkspace } from './queries'

const everyWorkItem = { state: [], phase: [], project: [] }

const labels = { waiting: 'waiting for a User', underWay: 'under way', done: 'done' }

export function ProjectTally({ workspaceId, projectKey }: { workspaceId: string; projectKey: string }) {
  const workItems = useWorkItemsOfTheWorkspace(workspaceId, everyWorkItem)
  const tally = workItems.data && tallyOf(workItems.data, projectKey)

  return (
    <ul aria-label={`${projectKey}’s Work Items`} className="grid w-full grid-cols-3 gap-2">
      {tallied.map((choice) => (
        <li key={choice}>
          <Link to="/work-items" search={{ project: projectKey, state: choice }} className="hover:bg-muted flex flex-col rounded-md px-2 py-1.5">
            <span className="text-xl font-medium tabular-nums">{tally?.[choice] ?? '…'}</span>{' '}
            <span className="text-muted-foreground text-xs">{labels[choice]}</span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
