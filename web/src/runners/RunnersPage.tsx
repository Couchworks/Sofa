import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { AddARunner } from './AddARunner'
import { RunnerList } from './RunnerList'
import { LevelMappingCard } from './LevelMappingCard'

export function RunnersPage() {
  const { workspace } = useWorkspace()
  return (
    <Page title="Runners" actions={workspace && <AddARunner workspaceId={workspace.id} isAdmin={workspace.isAdmin} />}>
      {workspace && (
        <div className="flex flex-col gap-6">
          <RunnerList workspaceId={workspace.id} />
          <LevelMappingCard workspaceId={workspace.id} isAdmin={workspace.isAdmin} />
        </div>
      )}
    </Page>
  )
}
