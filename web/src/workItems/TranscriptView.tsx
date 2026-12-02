import { problemOf } from '@/lib/problems'
import { Badge } from '@/components/ui/badge'
import { useTranscript } from './queries'
import { EntryView } from './EntryView'

export function TranscriptView({ workspaceId, runId, running }: { workspaceId: string; runId: string; running: boolean }) {
  const transcript = useTranscript(workspaceId, runId, running)

  if (transcript.isPending) return <Badge variant="secondary">Loading the Transcript…</Badge>
  if (transcript.isError) return <p className="text-destructive text-sm">{problemOf(transcript.error, 'Sofa couldn’t read the Transcript.')}</p>
  if (transcript.data.entries.length === 0) {
    return <p className="text-muted-foreground text-sm">{running ? 'Nothing yet: it fills as the Run goes.' : 'The Run left no Transcript.'}</p>
  }

  return (
    <ol aria-label="Transcript" className="flex flex-col gap-2">
      {transcript.data.entries.map((entry) => (
        <li key={`${entry.line}-${entry.part}`} className="flex flex-col gap-1 border-l-2 pl-3 text-sm">
          <EntryView entry={entry} />
        </li>
      ))}
    </ol>
  )
}
