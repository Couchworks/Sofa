import { NotFound } from '@/components/NotFound'
import { GatewayStatus } from '@/shell/GatewayStatus'
import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { AdminArea } from './AdminArea'

export function AdminGitHubPage() {
  const { workspace } = useWorkspace()
  return (
    <Page title="GitHub" crumbs={[{ label: 'Admin' }]}>
      {workspace && !workspace.isAdmin && <NotFound problem="Only an Admin of the Workspace sees its GitHub App and Connections." />}
      {workspace?.isAdmin && (
        <div className="flex max-w-xl flex-col gap-4">
          <AdminArea workspaceId={workspace.id} />
          <GatewayStatus />
        </div>
      )}
    </Page>
  )
}
