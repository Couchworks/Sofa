import type { Query } from '@tanstack/react-query'
import { api } from '@/api/client'
import { goTo } from '@/lib/navigation'
import { pathOf, useInvalidation, workspaceApi } from '@/lib/apiQueries'
import { projectPath } from '@/lib/paths'

const projectApi = '/api/workspaces/{workspaceId}/projects/{key}'
const projectPaths = [`${workspaceApi}/projects`, `${workspaceApi}/projects/{key}`]

export function isAboutProjects(query: Query) {
  return projectPaths.includes(pathOf(query))
}

export function useProjects(workspaceId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/projects', { params: { path: { workspaceId } } })
}

export function useProject(workspaceId: string, projectKey: string) {
  return api.useQuery('get', projectApi, { params: { path: { workspaceId, key: projectKey } } })
}

export function useCreatingAProject() {
  return api.useMutation('post', '/api/workspaces/{workspaceId}/projects', { onSuccess: (project) => goTo(projectPath(project.key)) })
}

export function useChangingTheBinding() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/binding`, { onSuccess: () => invalidate(isAboutProjects) })
}

export function useChangingThePackageHosts() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/package-hosts`, { onSuccess: () => invalidate(isAboutProjects) })
}

export function useChangingAnAgent() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/agents/{agentId}`, { onSuccess: () => invalidate(isAboutProjects) })
}

export function useRetryingARegistration() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${projectApi}/agents/{agentId}/registration`, { onSuccess: () => invalidate(isAboutProjects) })
}

export function useChangingAPhase() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/phases/{phase}`, { onSuccess: () => invalidate(isAboutProjects) })
}
