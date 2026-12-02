import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { RunnerList } from './RunnerList'
import { AddSubscriptionRunner } from './AddSubscriptionRunner'
import { AddApiKeyRunner } from './AddApiKeyRunner'

export function RunnersPage() {
  const { workspace } = useWorkspace()
  if (!workspace) return <Page title="Runners">{null}</Page>

  return (
    <Page title="Runners">
      <RunnerList workspaceId={workspace.id} />
      <AddSubscriptionRunner workspaceId={workspace.id} />
      <AddApiKeyRunner workspaceId={workspace.id} forTheTeam={false} />
      {workspace.isAdmin && <AddApiKeyRunner workspaceId={workspace.id} forTheTeam />}
    </Page>
  )
}
