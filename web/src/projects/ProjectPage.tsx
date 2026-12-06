import { Link } from '@tanstack/react-router'
import type { ComponentProps } from 'react'
import { Settings } from 'lucide-react'
import { buttonVariants } from '@/components/ui/button'
import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { ProposalsOfTheProject } from '@/workItems/ProposalsOfTheProject'
import { WorkItemsList } from '@/workItems/WorkItemsList'
import { LoadedProject } from './LoadedProject'

type WorkItemListSearch = ComponentProps<typeof WorkItemsList>['search']

export function ProjectPage({
  projectKey,
  search,
  onSearchChange,
}: {
  projectKey: string
  search: WorkItemListSearch
  onSearchChange: (change: WorkItemListSearch) => void
}) {
  const { workspace } = useWorkspace()
  return (
    <Page
      title={`Project ${projectKey}`}
      crumbs={[{ label: 'Projects', link: { to: '/projects' } }]}
      actions={
        <Link to="/projects/$projectKey/settings" params={{ projectKey }} className={buttonVariants({ variant: 'outline', size: 'sm' })}>
          <Settings aria-hidden />
          Settings
        </Link>
      }
    >
      {workspace && (
        <LoadedProject workspaceId={workspace.id} projectKey={projectKey}>
          {(project) => (
            <>
              <p className="text-muted-foreground -mt-4 text-sm">
                {project.name}: issues in {project.requests.repository} labelled {project.requests.label}
              </p>
              <WorkItemsList workspaceId={workspace.id} search={search} onSearchChange={onSearchChange} project={projectKey} />
              <ProposalsOfTheProject workspaceId={workspace.id} projectKey={projectKey} />
            </>
          )}
        </LoadedProject>
      )}
    </Page>
  )
}
