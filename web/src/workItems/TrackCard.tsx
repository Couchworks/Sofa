import { useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { NativeSelect } from '@/components/NativeSelect'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { useChangingTheTrack } from './queries'

type WorkItem = components['schemas']['WorkItemDetails']

type Track = NonNullable<components['schemas']['Track']>

const tracks: Record<Track, string> = {
  Full: 'Full: every Phase',
  Small: 'Small: no Spec, its plan reviewed afterwards',
}

type TrackChoice = { track: Track | '' }

export function TrackCard({ workspaceId, projectKey, workItem }: { workspaceId: string; projectKey: string; workItem: WorkItem }) {
  const form = useForm<TrackChoice>({ defaultValues: { track: workItem.track ?? '' } })
  const track = useWatch({ control: form.control, name: 'track' })
  const changing = useChangingTheTrack()
  const done = workItem.state === 'Done'
  const change = form.handleSubmit((choice) => {
    if (choice.track) {
      changing.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } }, body: { track: choice.track } })
    }
  })

  return (
    <Card size="sm">
      <form aria-label="Track" onSubmit={change}>
        <CardHeader>
          <CardTitle>Track</CardTitle>
          <CardDescription>
            {workItem.track
              ? `${workItem.track}, ${workItem.trackChosenByAUser ? 'chosen by a User' : 'picked by Triage'}.`
              : 'Triage picks it, unless you choose one first.'}{' '}
            {done ? 'It is done, so its Track no longer changes anything.' : 'A change applies to the Phases still ahead.'}
          </CardDescription>
        </CardHeader>
        <CardContent className="mt-3 flex flex-wrap items-end gap-2">
          <Field id="track" label="Track" className="flex flex-col gap-1">
            <NativeSelect disabled={done} {...form.register('track')}>
              {!workItem.track && <option value="">Not picked yet</option>}
              {Object.entries(tracks).map(([value, label]) => (
                <option key={value} value={value}>
                  {label}
                </option>
              ))}
            </NativeSelect>
          </Field>
          <Button type="submit" variant="outline" disabled={done || !track || track === workItem.track || changing.isPending}>
            Change the Track
          </Button>
          {changing.isError && (
            <p role="alert" className="text-destructive w-full text-sm">
              {problemOf(changing.error, 'The Track couldn’t be changed.')}
            </p>
          )}
        </CardContent>
      </form>
    </Card>
  )
}
