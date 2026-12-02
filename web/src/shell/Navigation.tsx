import { Badge } from '@/components/ui/badge'
import { useInbox } from '@/inbox/queries'
import { useLiveState } from '@/live/liveState'
import { homePath, inboxPath, projectsPath, runnersPath, teamPath } from '@/lib/paths'
import { useWorkspace } from './queries'

const pages = [
  { href: homePath, label: 'Home' },
  { href: inboxPath, label: 'Inbox' },
  { href: projectsPath, label: 'Projects' },
  { href: runnersPath, label: 'Runners' },
  { href: teamPath, label: 'Team', adminsOnly: true },
]

const liveStates = { connecting: 'Connecting…', live: 'Live', offline: 'Not live' }

export function Navigation() {
  const { workspace } = useWorkspace()
  const inbox = useInbox(workspace?.id)
  const live = useLiveState()
  const waiting = inbox.data?.length ?? 0
  return (
    <nav aria-label="Sofa" className="flex flex-wrap items-center gap-4 text-sm">
      {pages
        .filter((page) => !page.adminsOnly || workspace?.isAdmin)
        .map((page) => (
          <a key={page.href} href={page.href} className="text-muted-foreground hover:text-foreground underline-offset-4 hover:underline">
            {page.label}
            {page.href === inboxPath && waiting > 0 && (
              <Badge className="ml-1" aria-label={`${waiting} waiting`}>
                {waiting}
              </Badge>
            )}
          </a>
        ))}
      <Badge variant={live === 'live' ? 'secondary' : 'outline'} className="ml-auto" title="Pages change as Runs do while live">
        {liveStates[live]}
      </Badge>
    </nav>
  )
}
