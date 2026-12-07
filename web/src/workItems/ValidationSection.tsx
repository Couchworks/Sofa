import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { FileACorrection } from './FileACorrection'
import { GuideView } from './GuideView'
import { guidesOf } from './guides'
import { StateOfTheShowcase } from './StateOfTheShowcase'
import { standingOf } from './validationStanding'
import { shortCommit } from './words'

type WorkItem = components['schemas']['WorkItemDetails']

export function ValidationSection({
  workspaceId,
  projectKey,
  item,
  nameOf,
}: {
  workspaceId: string
  projectKey: string
  item: WorkItem
  nameOf: (userId: string | null | undefined) => string
}) {
  const { current, earlier } = guidesOf(item)
  const standing = standingOf(item, nameOf)

  return (
    <section aria-label="Validation" className="flex flex-col gap-6">
      {standing && (
        <p role="status" aria-label="Its Validation" className="rounded-lg border p-3 text-sm">
          {standing}
        </p>
      )}
      {item.state === 'Done' && !item.waiting && (
        <div className="flex flex-col items-start gap-2">
          <p className="text-sm">Found something to change in it? A Correction builds on this work as a new Request.</p>
          <FileACorrection workspaceId={workspaceId} projectKey={projectKey} workItem={item} />
        </div>
      )}
      <Card size="sm">
        <CardHeader>
          <CardTitle>Validation guide</CardTitle>
        </CardHeader>
        <CardContent className="mt-3 flex flex-col gap-4">
          {current ? <GuideView workspaceId={workspaceId} workItemKey={item.key} guide={current} /> : <StateOfTheShowcase item={item} />}
          {item.pullRequest && (
            <p className="flex flex-wrap gap-x-4 gap-y-1 text-sm">
              <a className="underline underline-offset-4" href={item.pullRequest.url}>
                Pull request #{item.pullRequest.number}
              </a>
              <a className="underline underline-offset-4" href={`${item.pullRequest.url}/files`}>
                Its changed files
              </a>
            </p>
          )}
        </CardContent>
      </Card>
      {earlier.length > 0 && (
        <section aria-label="Earlier guides" className="flex flex-col gap-3">
          <h2 className="font-medium">Earlier guides</h2>
          {earlier.map((guide) => (
            <div key={guide.runId} className="flex flex-col gap-2 rounded-lg border p-3">
              <p className="text-sm">
                {guide.commit ? `Of ${shortCommit(guide.commit)}` : 'Of an earlier head'}, kept from before the head moved, under{' '}
                <Link to="/runs/$runId" params={{ runId: guide.runId }} className="underline underline-offset-4">
                  The Showcaser’s Run
                </Link>
              </p>
              <details>
                <summary className="text-muted-foreground cursor-pointer text-sm">Its guide</summary>
                <div className="mt-3">
                  <GuideView workspaceId={workspaceId} workItemKey={item.key} guide={guide} />
                </div>
              </details>
            </div>
          ))}
        </section>
      )}
    </section>
  )
}
