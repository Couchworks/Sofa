import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { EmptyState } from '@/components/EmptyState'
import { useInbox } from './queries'
import { InboxCard } from './InboxCard'

export function InboxList({ workspaceId }: { workspaceId: string }) {
  const inbox = useInbox(workspaceId)

  if (inbox.isPending) return <Loading what="your Inbox" />
  if (inbox.isError) return <LoadFailed error={inbox.error} couldNot="Sofa could not read your Inbox." onRetry={inbox.refetch} />
  if (inbox.data.length === 0) {
    return <EmptyState title="Nothing waits for you.">Sofa puts Questions, Gates and anything gone wrong here.</EmptyState>
  }

  return (
    <ul aria-label="Inbox" className="flex flex-col gap-4">
      {inbox.data.map((item) => (
        <li key={item.id}>
          <InboxCard workspaceId={workspaceId} item={item} />
        </li>
      ))}
    </ul>
  )
}
