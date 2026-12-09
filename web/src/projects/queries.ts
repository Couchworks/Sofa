import type { Query } from '@tanstack/react-query'
import { api } from '@/api/client'
import { confirming } from '@/lib/confirming'
import { useNavigate } from '@tanstack/react-router'
import { pathOf, useInvalidation, workspaceApi } from '@/lib/apiQueries'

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
  const navigate = useNavigate()
  const invalidate = useInvalidation()
  return api.useMutation('post', '/api/workspaces/{workspaceId}/projects', {
    onSuccess: confirming('Project created.', (project: { key: string }) => {
      invalidate(isAboutProjects)
      return navigate({ to: '/projects/$projectKey', params: { projectKey: project.key } })
    }),
  })
}

export function useChangingTheBinding() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/binding`, { onSuccess: confirming('Binding saved.', () => invalidate(isAboutProjects)) })
}

export function useChangingThePackageHosts() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/package-hosts`, { onSuccess: confirming('Package hosts saved.', () => invalidate(isAboutProjects)) })
}

export function useChangingThePreviewEnvironment() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/preview-environment`, {
    onSuccess: confirming('Preview environment saved.', () => invalidate(isAboutProjects)),
  })
}

export function useChangingTheKnowledge() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/knowledge`, { onSuccess: confirming('Knowledge saved.', () => invalidate(isAboutProjects)) })
}

export function useChangingTheValidationMode() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/validation-mode`, { onSuccess: confirming('Validation mode saved.', () => invalidate(isAboutProjects)) })
}

export function useChangingTheVendorOrder() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/vendor-order`, { onSuccess: confirming('Vendor order saved.', () => invalidate(isAboutProjects)) })
}

export function useChangingAnAgent() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/agents/{agentId}`, { onSuccess: confirming('Agent saved.', () => invalidate(isAboutProjects)) })
}

export function useRetryingARegistration() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${projectApi}/agents/{agentId}/registration`, { onSuccess: confirming('Identity is asked again.', () => invalidate(isAboutProjects)) })
}

export function useChangingAPhase() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${projectApi}/phases/{phase}`, { onSuccess: confirming('Phase saved.', () => invalidate(isAboutProjects)) })
}
