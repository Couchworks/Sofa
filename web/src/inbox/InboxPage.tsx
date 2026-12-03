import { useNavigate } from '@tanstack/react-router'
import { useEffect, useRef } from 'react'
import { EmptyState } from '@/components/EmptyState'
import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { NativeSelect } from '@/components/NativeSelect'
import { NotFound } from '@/components/NotFound'
import { Label } from '@/components/ui/label'
import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { groupsOf, inOrder, nextOpenAfter } from './grouping'
import { InboxItemView } from './InboxItemView'
import { InboxRow } from './InboxRow'
import { useInbox } from './queries'

export function InboxPage({ itemId, project }: { itemId?: string; project?: string }) {
  const { workspace } = useWorkspace()
  const inbox = useInbox(workspace?.id)
  const navigate = useNavigate()
  const ordered = inOrder(inbox.data ?? [], project).map((item) => item.id)
  const before = useRef(ordered)

  useEffect(() => {
    const next = nextOpenAfter(before.current, ordered, itemId)
    before.current = ordered
    if (inbox.data && next !== itemId) {
      void navigate(next ? { to: '/inbox/$itemId', params: { itemId: next }, search: { project }, replace: true } : { to: '/inbox', search: { project }, replace: true })
    }
  })

  const open = inbox.data?.find((item) => item.id === itemId)
  const projects = [...new Set((inbox.data ?? []).map((item) => item.projectKey).filter(Boolean))]

  return (
    <Page title="Inbox" actions={inbox.data && <span className="text-muted-foreground text-sm">{inbox.data.length} waiting</span>}>
      {inbox.isPending && <Loading what="your Inbox" />}
      {inbox.isError && <LoadFailed error={inbox.error} couldNot="Sofa could not read your Inbox." onRetry={inbox.refetch} />}
      {inbox.data?.length === 0 && <EmptyState title="Nothing waits for you.">Sofa puts Questions, Gates and anything gone wrong here.</EmptyState>}
      {workspace && inbox.data && inbox.data.length > 0 && (
        <div className="grid grid-cols-1 gap-6 md:grid-cols-[20rem_1fr]">
          <div className={`flex min-w-0 flex-col gap-3 ${itemId ? 'hidden md:flex' : ''}`}>
            {projects.length > 1 && (
              <Label className="flex flex-col items-start gap-1.5">
                Project
                <NativeSelect value={project ?? ''} onChange={(event) => void navigate({ to: '/inbox', search: { project: event.target.value || undefined } })}>
                  <option value="">Every Project</option>
                  {projects.map((key) => (
                    <option key={key}>{key}</option>
                  ))}
                </NativeSelect>
              </Label>
            )}
            <nav aria-label="Waiting for you" className="overflow-hidden rounded-lg border">
              {groupsOf(inbox.data, project).map((group) => (
                <section key={group.kind} aria-label={group.label}>
                  <h2 className="text-muted-foreground bg-muted/50 border-b px-4 py-1.5 text-xs font-medium">
                    {group.label} · {group.items.length}
                  </h2>
                  <ul>
                    {group.items.map((item) => (
                      <li key={item.id}>
                        <InboxRow item={item} open={item.id === itemId} project={project} />
                      </li>
                    ))}
                  </ul>
                </section>
              ))}
            </nav>
          </div>
          <div className={`min-w-0 ${itemId ? '' : 'hidden md:block'}`}>
            {open ? (
              <InboxItemView key={open.id} workspaceId={workspace.id} item={open} project={project} />
            ) : itemId ? (
              <NotFound problem="That no longer waits in your Inbox." />
            ) : (
              <p className="text-muted-foreground grid h-40 place-items-center rounded-lg border border-dashed text-sm">Choose an item to see it and act on it.</p>
            )}
          </div>
        </div>
      )}
    </Page>
  )
}
