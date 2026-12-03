import { Link } from '@tanstack/react-router'
import { Settings } from 'lucide-react'
import type { components } from '@/api/schema'
import { buttonVariants } from '@/components/ui/button'
import { Card, CardAction, CardContent, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { ProjectTally } from '@/workItems/ProjectTally'
import { useProject } from './queries'

type Project = components['schemas']['ProjectSummary']

export function ProjectCard({ workspaceId, project }: { workspaceId: string; project: Project }) {
  const details = useProject(workspaceId, project.key)
  const projectKey = project.key

  return (
    <Card role="article" aria-label={projectKey} className="h-full">
      <CardHeader>
        <CardTitle className="text-base">
          <Link to="/projects/$projectKey" params={{ projectKey }} className="flex flex-wrap items-baseline gap-x-2 hover:underline">
            <span className="font-mono">{projectKey}</span> <span className="text-muted-foreground font-normal">{project.name}</span>
          </Link>
        </CardTitle>
        <CardAction>
          <Link
            to="/projects/$projectKey/settings"
            params={{ projectKey }}
            aria-label={`${projectKey}’s settings`}
            className={buttonVariants({ variant: 'ghost', size: 'icon-sm' })}
          >
            <Settings aria-hidden />
          </Link>
        </CardAction>
      </CardHeader>
      <CardContent>
        <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1.5">
          <dt className="text-muted-foreground">Requests</dt>
          <dd className="min-w-0 break-words">
            Issues in <span className="font-medium">{project.requestRepository}</span> labelled{' '}
            <code className="bg-muted rounded px-1 py-0.5 text-xs">{project.requestLabel}</code>
          </dd>
          <dt className="text-muted-foreground">Code</dt>
          <dd className="min-w-0 break-words">
            {details.data ? (
              <ul>
                {details.data.code.repositories.map((repository) => (
                  <li key={repository}>{repository}</li>
                ))}
              </ul>
            ) : (
              '…'
            )}
          </dd>
        </dl>
      </CardContent>
      <CardFooter className="mt-auto">
        <ProjectTally workspaceId={workspaceId} projectKey={projectKey} />
      </CardFooter>
    </Card>
  )
}
