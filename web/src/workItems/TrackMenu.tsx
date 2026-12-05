import type { components } from '@/api/schema'
import { ChoiceMenu } from './ChoiceMenu'
import { useChangingTheTrack } from './queries'

type WorkItem = components['schemas']['WorkItemDetails']

type Track = NonNullable<components['schemas']['Track']>

const tracks: Record<Track, string> = {
  Full: 'Full: every Phase',
  Small: 'Small: no Spec, its plan reviewed afterwards',
}

export function TrackMenu({ workspaceId, projectKey, workItem }: { workspaceId: string; projectKey: string; workItem: WorkItem }) {
  const changing = useChangingTheTrack()
  const picked = workItem.track ? `${workItem.track} Track` : 'No Track yet'

  if (workItem.state === 'Done') return <span className="text-muted-foreground">{picked}</span>
  return (
    <ChoiceMenu
      named={picked}
      whatItChanges="change the Track"
      explanation={
        workItem.track
          ? `${workItem.trackChosenByAUser ? 'Chosen by a User' : 'Picked by Triage'}; a change applies to the Phases still ahead.`
          : 'Triage picks it, unless you choose one first.'
      }
      value={workItem.track ?? ''}
      choices={Object.entries(tracks)}
      disabled={changing.isPending}
      onChoose={(track) => changing.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } }, body: { track: track as Track } })}
    />
  )
}
