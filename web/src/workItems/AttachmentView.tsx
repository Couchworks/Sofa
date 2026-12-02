import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { useAttachmentAddress } from './queries'

type Attachment = components['schemas']['AttachmentDetails']

export function AttachmentView({ workspaceId, runId, attachment }: { workspaceId: string; runId: string; attachment: Attachment }) {
  const { address, failed } = useAttachmentAddress(workspaceId, runId, attachment)
  const isAnImage = attachment.contentType.startsWith('image/')

  if (failed) return <p className="text-destructive text-sm">Sofa couldn’t give {attachment.name}.</p>
  if (!address) return <Badge variant="secondary">Loading {attachment.name}…</Badge>

  return isAnImage ? (
    <figure className="flex flex-col gap-1">
      <img src={address} alt={attachment.name} className="max-h-[32rem] max-w-full rounded-lg border object-contain object-left" />
      <figcaption className="text-muted-foreground text-xs">{attachment.name}</figcaption>
    </figure>
  ) : (
    <a href={address} download={attachment.name} className="text-sm underline underline-offset-4">
      {attachment.name}
    </a>
  )
}
