import { useLiveState } from '@/live/liveState'

const liveStates = {
  connecting: { label: 'Connecting…', dot: 'bg-amber-500' },
  live: { label: 'Live', dot: 'bg-emerald-500' },
  offline: { label: 'Not live', dot: 'bg-muted-foreground' },
}

export function LiveBadge() {
  const live = liveStates[useLiveState()]
  return (
    <p className="text-muted-foreground flex items-center gap-2 px-2 text-xs" title="Pages change as Runs do while live">
      <span aria-hidden className={`size-2 rounded-full ${live.dot}`} />
      {live.label}
    </p>
  )
}
