import type { components } from '@/api/schema'
import { Skeleton } from '@/components/ui/skeleton'
import { Dialog, DialogContent, DialogTitle, DialogTrigger } from '@/components/ui/dialog'
import { useAttachmentAddress } from './queries'

type Attachment = components['schemas']['AttachmentDetails']

export function ScreenshotView({ workspaceId, runId, attachment }: { workspaceId: string; runId: string; attachment: Attachment }) {
  const { address, failed } = useAttachmentAddress(workspaceId, runId, attachment)

  if (failed) return <p className="text-destructive text-sm">Sofa couldn’t give {attachment.name}.</p>
  if (!address) return <Skeleton aria-label={`Loading ${attachment.name}`} className="h-40 w-72 max-w-full" />

  return (
    <Dialog>
      <DialogTrigger aria-label={`Open ${attachment.name} large`} className="focus-visible:ring-ring/50 self-start rounded-lg outline-none focus-visible:ring-3">
        <img src={address} alt="" className="max-h-64 max-w-full cursor-zoom-in rounded-lg border object-contain object-left" />
      </DialogTrigger>
      <DialogContent className="max-h-[95svh] w-[min(95vw,1312px)] overflow-auto sm:max-w-none">
        <DialogTitle>{attachment.name}</DialogTitle>
        <img src={address} alt={attachment.name} className="max-w-full rounded-lg border" />
      </DialogContent>
    </Dialog>
  )
}
