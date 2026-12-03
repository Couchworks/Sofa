import { useParams } from '@tanstack/react-router'
import { ProjectPage } from '@/projects/ProjectPage'

export function ProjectRoute() {
  const { projectKey } = useParams({ strict: false })
  return <ProjectPage projectKey={projectKey ?? ''} />
}
