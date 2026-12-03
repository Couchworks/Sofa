import { problemOf } from '@/lib/problems'
import { Badge } from '@/components/ui/badge'
import { Markdown } from './Markdown'
import { useContribution } from './queries'
import { AttachmentView } from './AttachmentView'

export function Contribution({ workspaceId, runId }: { workspaceId: string; runId: string }) {
  const contribution = useContribution(workspaceId, runId)

  if (contribution.isPending) return <Badge variant="secondary">Loading the Contribution…</Badge>
  if (contribution.isError) {
    return <p className="text-muted-foreground text-sm">{problemOf(contribution.error, 'The Run has made no Contribution.')}</p>
  }

  return (
    <div role="group" aria-label="Contribution" className="flex flex-col gap-3">
      <Badge variant="outline">Outcome: {contribution.data.outcome}</Badge>
      <Markdown>{contribution.data.markdown}</Markdown>
      {contribution.data.attachments.length > 0 && (
        <ul aria-label="Attachments" className="flex flex-col gap-3">
          {contribution.data.attachments.map((attachment) => (
            <li key={attachment.id}>
              <AttachmentView workspaceId={workspaceId} runId={runId} attachment={attachment} />
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
