import type { components } from '@/api/schema'
import { shortCommit } from './words'

type Preview = components['schemas']['WorkItemPreview']

export function PreviewOfTheWorkItem({ preview }: { preview: Preview }) {
  const named = `Preview of ${shortCommit(preview.commit)}`
  if (preview.state === 'Ready' && preview.address) {
    return (
      <a className="underline underline-offset-4" href={preview.address}>
        {named}
      </a>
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
