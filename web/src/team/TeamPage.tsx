import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { Teams } from './Teams'

export function TeamPage() {
  const { workspace } = useWorkspace()
  return (
    <Page title="Team" crumbs={[{ label: 'Admin' }]}>
      {workspace && !workspace.isAdmin && <p className="text-muted-foreground text-sm">Only an Admin changes who is in the Team.</p>}
      {workspace?.isAdmin && <Teams workspaceId={workspace.id} />}
    </Page>
  )
}
