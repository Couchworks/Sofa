import { NotFound } from '@/components/NotFound'
import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { Teams } from './Teams'

export function TeamPage() {
  const { workspace } = useWorkspace()
  return (
    <Page title="Teams" crumbs={[{ label: 'Admin' }]}>
      {workspace && !workspace.isAdmin && <NotFound problem="Only an Admin of the Workspace changes who is in its Teams." />}
      {workspace?.isAdmin && <Teams workspaceId={workspace.id} />}
    </Page>
  )
}
