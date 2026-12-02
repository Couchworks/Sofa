import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { ProjectSettings } from './ProjectSettings'

export function ProjectPage({ projectKey }: { projectKey: string }) {
  const { workspace } = useWorkspace()
  return (
    <Page title={`Project ${projectKey}`}>
      {workspace && <ProjectSettings workspaceId={workspace.id} isAdmin={workspace.isAdmin} projectKey={projectKey} />}
    </Page>
  )
}
