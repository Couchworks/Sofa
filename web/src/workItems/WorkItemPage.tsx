import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { projectKeyOf } from './keys'
import { sectionOf } from './sections'
import { WorkItemView } from './WorkItemView'

export function WorkItemPage({ workItemKey, tab }: { workItemKey: string; tab?: string }) {
  const { workspace } = useWorkspace()
  const projectKey = projectKeyOf(workItemKey)
  return (
    <Page title={workItemKey} crumbs={[{ label: 'Work Items', link: { to: '/work-items' } }, { label: projectKey, link: { to: '/projects/$projectKey', params: { projectKey } } }]}>
      {workspace && <WorkItemView workspaceId={workspace.id} projectKey={projectKey} workItemKey={workItemKey} section={sectionOf(tab)} />}
    </Page>
  )
}
