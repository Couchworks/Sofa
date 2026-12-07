import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { Markdown } from './Markdown'
import { PreviewLink } from './PreviewLink'
import { useContribution } from './queries'
import { ScreenshotView } from './ScreenshotView'
import { shortCommit } from './words'

type Guide = components['schemas']['ValidationGuide']

export function GuideView({ workspaceId, workItemKey, guide }: { workspaceId: string; workItemKey: string; guide: Guide }) {
  const contribution = useContribution(workspaceId, guide.runId)
  const attachments = contribution.data?.attachments ?? []

  return (
    <div role="group" aria-label="Validation guide" className="flex flex-col gap-4">
      {contribution.isPending ? <Badge variant="secondary">Loading the summary…</Badge> : contribution.data && <Markdown>{contribution.data.markdown}</Markdown>}
      <p className="text-sm">
        {guide.previewAddress ? (
          <>
            Shown in the Preview{guide.commit && <> of {shortCommit(guide.commit)}</>} at{' '}
            <PreviewLink className="break-all underline underline-offset-4" workItemKey={workItemKey} address={guide.previewAddress} guideRunId={guide.runId}>
              {guide.previewAddress}
            </PreviewLink>
          </>
        ) : (
          <>No Preview{guide.commit && <> of {shortCommit(guide.commit)}</>} was seen: shown from the code alone.</>
        )}
      </p>
      <ol aria-label="Checks" className="flex flex-col gap-4">
        {guide.checks.map((check, place) => {
          const screenshot = attachments.find((attachment) => attachment.name === check.screenshot)
          return (
            <li key={place} aria-label={`Check ${place + 1}`} className="flex flex-col gap-2 rounded-lg border p-3">
              <p className="text-muted-foreground text-xs">Check {place + 1}</p>
              <p className="text-sm font-medium">{check.criterion}</p>
              {check.address && <p className="text-muted-foreground text-xs break-all">From {check.address}</p>}
              <ol className="text-muted-foreground list-decimal pl-5 text-sm">
                {check.steps.map((step, at) => (
                  <li key={at}>{step}</li>
                ))}
              </ol>
              {screenshot ? (
                <ScreenshotView workspaceId={workspaceId} runId={guide.runId} attachment={screenshot} />
              ) : (
                !check.screenshot && <p className="text-muted-foreground text-xs">No screenshot.</p>
              )}
            </li>
          )
        })}
      </ol>
    </div>
  )
}
