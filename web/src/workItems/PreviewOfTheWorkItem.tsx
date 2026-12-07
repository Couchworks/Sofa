import type { components } from '@/api/schema'
import { PreviewLink } from './PreviewLink'
import { shortCommit } from './words'

type Preview = components['schemas']['WorkItemPreview']

export function PreviewOfTheWorkItem({ workItemKey, preview }: { workItemKey: string; preview: Preview }) {
  const named = `Preview of ${shortCommit(preview.commit)}`
  if (preview.state === 'Ready' && preview.address) {
    return (
      <PreviewLink className="underline underline-offset-4" workItemKey={workItemKey} address={preview.address}>
        {named}
      </PreviewLink>
    )
  }

  return (
    <span className="text-destructive">
      <span>{`${named} failed${preview.description ? `: ${preview.description}` : ''}`}</span>
      {preview.logUrl && (
        <>
          {' '}
          (
          <a className="underline underline-offset-4" href={preview.logUrl}>
            its log
          </a>
          )
        </>
      )}
    </span>
  )
}
