import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { ProjectList } from './ProjectList'
import { NewProjectCard } from './NewProjectCard'

export function ProjectsPage() {
  const { workspace } = useWorkspace()
  return (
    <Page title="Projects">
      {workspace && <ProjectList workspaceId={workspace.id} />}
      {workspace?.isAdmin && <NewProjectCard workspaceId={workspace.id} />}
    </Page>
  )
}
