import type { ReactNode } from 'react'
import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Badge } from '@/components/ui/badge'
import { useProject } from './queries'

type Project = components['schemas']['ProjectDetails']

export function LoadedProject({
  workspaceId,
  projectKey,
  children,
}: {
  workspaceId: string
  projectKey: string
  children: (project: Project) => ReactNode
}) {
  const project = useProject(workspaceId, projectKey)

  if (project.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (project.isError) return <p className="text-destructive text-sm">{problemOf(project.error, 'Sofa could not find that Project.')}</p>

  return children(project.data)
}
