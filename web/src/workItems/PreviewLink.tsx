import type { MouseEvent, ReactNode } from 'react'
import { goTo } from '@/lib/navigation'
import { useWorkspace } from '@/shell/queries'
import { projectKeyOf } from './keys'
import { useOpenThePreview } from './queries'

type PreviewLinkProps = { workItemKey: string; address: string; guideRunId?: string; className?: string; 'aria-label'?: string; children: ReactNode }

const opensElsewhere = (event: MouseEvent) => event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey

export function PreviewLink({ workItemKey, address, guideRunId, children, ...link }: PreviewLinkProps) {
  const { workspace } = useWorkspace()
  const opening = useOpenThePreview()

  const open = (event: MouseEvent<HTMLAnchorElement>) => {
    if (opensElsewhere(event) || !workspace) return
    event.preventDefault()
    opening.mutate(
      { params: { path: { workspaceId: workspace.id, key: projectKeyOf(workItemKey), workItemKey } }, body: { guideRunId: guideRunId ?? null } },
      { onSuccess: (opened) => goTo(opened.address), onError: () => goTo(address) },
    )
  }

  return (
    <a href={address} onClick={open} {...link}>
      {children}
    </a>
  )
}
