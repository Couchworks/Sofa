import { ChevronDown } from 'lucide-react'
import type { components } from '@/api/schema'
import { buttonVariants } from '@/components/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { useChangingTheTrack } from './queries'

type WorkItem = components['schemas']['WorkItemDetails']

type Track = NonNullable<components['schemas']['Track']>

const tracks: Record<Track, string> = {
  Full: 'Full: every Phase',
  Small: 'Small: no Spec, its plan reviewed afterwards',
}

export function TrackMenu({ workspaceId, projectKey, workItem }: { workspaceId: string; projectKey: string; workItem: WorkItem }) {
  const changing = useChangingTheTrack()
  const done = workItem.state === 'Done'
  const picked = workItem.track ? `${workItem.track} Track` : 'No Track yet'

  if (done) return <span className="text-muted-foreground">{picked}</span>
  return (
    <DropdownMenu>
      <DropdownMenuTrigger className={buttonVariants({ variant: 'outline', size: 'xs' })} disabled={changing.isPending}>
        {picked}
        <span className="sr-only">: change the Track</span>
        <ChevronDown aria-hidden />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="min-w-72">
        <DropdownMenuGroup>
          <DropdownMenuLabel>
            {workItem.track ? `${workItem.trackChosenByAUser ? 'Chosen by a User' : 'Picked by Triage'}; a change applies to the Phases still ahead.` : 'Triage picks it, unless you choose one first.'}
          </DropdownMenuLabel>
          <DropdownMenuRadioGroup
            value={workItem.track ?? ''}
            onValueChange={(track) =>
              changing.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } }, body: { track: track as Track } })
            }
          >
            {Object.entries(tracks).map(([value, label]) => (
              <DropdownMenuRadioItem key={value} value={value}>
                {label}
              </DropdownMenuRadioItem>
            ))}
          </DropdownMenuRadioGroup>
        </DropdownMenuGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
