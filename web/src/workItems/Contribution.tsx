import { useState } from 'react'
import { problemOf } from '@/lib/problems'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Markdown } from './Markdown'
import { summaryOf } from './summaries'
import { useContribution } from './queries'
import { AttachmentView } from './AttachmentView'
import { ProposalList } from './ProposalList'

type Props = { workspaceId: string; runId: string; summarised?: boolean; withProposals?: boolean }

export function Contribution({ workspaceId, runId, summarised = false, withProposals = true }: Props) {
  const contribution = useContribution(workspaceId, runId)
  const [whole, setWhole] = useState(!summarised)

  if (contribution.isPending) return <Badge variant="secondary">Loading the Contribution…</Badge>
  if (contribution.isError) {
    return <p className="text-muted-foreground text-sm">{problemOf(contribution.error, 'The Run has made no Contribution.')}</p>
  }

  return (
    <div role="group" aria-label="Contribution" className="flex flex-col gap-3">
      <Badge variant="outline">Outcome: {contribution.data.outcome}</Badge>
      <Markdown>{whole ? contribution.data.markdown : summaryOf(contribution.data.markdown)}</Markdown>
      {!whole && (
        <Button variant="outline" size="sm" className="self-start" onClick={() => setWhole(true)}>
          Read it all
        </Button>
      )}
      {whole && contribution.data.attachments.length > 0 && (
        <ul aria-label="Attachments" className="flex flex-col gap-3">
          {contribution.data.attachments.map((attachment) => (
            <li key={attachment.id}>
              <AttachmentView workspaceId={workspaceId} runId={runId} attachment={attachment} />
            </li>
          ))}
        </ul>
      )}
      {withProposals && <ProposalList workspaceId={workspaceId} runId={runId} />}
    </div>
  )
}
