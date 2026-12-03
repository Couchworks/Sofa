import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { AddARunner } from './AddARunner'
import { RunnerList } from './RunnerList'

export function RunnersPage() {
  const { workspace } = useWorkspace()
  return (
    <Page title="Runners" actions={workspace && <AddARunner workspaceId={workspace.id} isAdmin={workspace.isAdmin} />}>
      {workspace && <RunnerList workspaceId={workspace.id} />}
    </Page>
  )
}
