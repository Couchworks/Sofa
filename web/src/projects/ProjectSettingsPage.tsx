import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { ProjectSettings } from './ProjectSettings'

export function ProjectSettingsPage({ projectKey }: { projectKey: string }) {
  const { workspace } = useWorkspace()
  return (
    <Page
      title="Settings"
      crumbs={[
        { label: 'Projects', link: { to: '/projects' } },
        { label: projectKey, link: { to: '/projects/$projectKey', params: { projectKey } } },
      ]}
    >
      {workspace && <ProjectSettings workspaceId={workspace.id} isAdmin={workspace.isAdmin} projectKey={projectKey} />}
    </Page>
  )
}
