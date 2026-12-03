import { ReturnFromGitHub } from '@/admin/ReturnFromGitHub'
import { HomeCounts } from './HomeCounts'
import { HomeLately } from './HomeLately'
import { HomeRunning } from './HomeRunning'
import { HomeWaiting } from './HomeWaiting'
import { Page } from './Page'
import { useWorkspace } from './queries'

export function HomePage() {
  const { workspace } = useWorkspace()
  return (
    <Page title="Home">
      <ReturnFromGitHub />
      {workspace && (
        <>
          <HomeCounts workspaceId={workspace.id} />
          <div className="grid grid-cols-1 gap-8 lg:grid-cols-2">
            <HomeWaiting workspaceId={workspace.id} />
            <HomeRunning workspaceId={workspace.id} />
          </div>
          <HomeLately workspaceId={workspace.id} />
        </>
      )}
    </Page>
  )
}
