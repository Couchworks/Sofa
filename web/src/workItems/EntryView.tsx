import type { components } from '@/api/schema'

type Entry = components['schemas']['TranscriptEntry']

export function EntryView({ entry }: { entry: Entry }) {
  const said = <span className="text-muted-foreground text-xs">{entry.role}</span>
  if (entry.toolName) {
    return (
      <>
        {said}
        <details>
          <summary className="cursor-pointer font-mono text-xs">{entry.toolName}</summary>
          <pre className="bg-muted mt-1 overflow-x-auto rounded p-2 text-xs">
            {typeof entry.toolInput === 'string' ? entry.toolInput : JSON.stringify(entry.toolInput, null, 2)}
            {entry.toolInputCut && '\n… cut'}
          </pre>
          {entry.toolResult !== null && (
            <pre className="mt-1 overflow-x-auto rounded border p-2 text-xs whitespace-pre-wrap">
              {entry.toolResult}
              {entry.toolResultCut && '\n… cut'}
            </pre>
          )}
        </details>
      </>
    )
  }

  return (
    <>
      {said}
      <p className={entry.role === 'System' ? 'text-muted-foreground whitespace-pre-wrap' : 'whitespace-pre-wrap'}>
        {entry.text ?? entry.toolResult}
      </p>
    </>
  )
}
