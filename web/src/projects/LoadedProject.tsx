import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import type { ReactNode } from 'react'
import type { components } from '@/api/schema'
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

  if (project.isPending) return <Loading what="the Project" lines={6} />
  if (project.isError) return <LoadFailed error={project.error} couldNot="Sofa could not read that Project." onRetry={project.refetch} />

  return children(project.data)
}
