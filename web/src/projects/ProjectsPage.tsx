import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { ProjectList } from './ProjectList'

export function ProjectsPage() {
  const { workspace } = useWorkspace()
  return <Page title="Projects">{workspace && <ProjectList workspaceId={workspace.id} />}</Page>
}
