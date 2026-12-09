import type { Query } from '@tanstack/react-query'
import { api } from '@/api/client'
import { confirming } from '@/lib/confirming'
import { pathOf, useInvalidation, workspaceApi } from '@/lib/apiQueries'

const levelMapping = '/api/workspaces/{workspaceId}/level-mapping'

export function isAboutTheMapping(query: Query) {
  return pathOf(query) === `${workspaceApi}/level-mapping`
}

export function useLevelMapping(workspaceId: string) {
  return api.useQuery('get', levelMapping, { params: { path: { workspaceId } } })
}

export function useMappingALevel() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${levelMapping}/{vendor}/{level}`, { onSuccess: confirming('Mapping saved.', () => invalidate(isAboutTheMapping)) })
}

export function isAboutRunners(query: Query) {
  return [`${workspaceApi}/runners`, `${workspaceApi}/runners/budgets`].includes(pathOf(query))
}

export function useRunners(workspaceId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/runners', { params: { path: { workspaceId } } })
}

export function useRunnerBudgets(workspaceId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/runners/budgets', { params: { path: { workspaceId } } })
}

export function useSettingABudget() {
  const invalidate = useInvalidation()
  return api.useMutation('put', '/api/workspaces/{workspaceId}/runners/{runnerId}/budget', { onSuccess: confirming('Monthly budget saved.', () => invalidate(isAboutRunners)) })
}

export function useLimitingRunsAtOnce() {
  const invalidate = useInvalidation()
  return api.useMutation('put', '/api/workspaces/{workspaceId}/runners/{runnerId}/runs-at-once', { onSuccess: confirming('Runs at once changed.', () => invalidate(isAboutRunners)) })
}

export function useAddingASubscriptionRunner() {
  const invalidate = useInvalidation()
  return api.useMutation('post', '/api/workspaces/{workspaceId}/runners/subscription', { onSuccess: confirming('Subscription Runner added.', () => invalidate(isAboutRunners)) })
}

export function useAddingAnApiKeyRunner() {
  const invalidate = useInvalidation()
  return api.useMutation('post', '/api/workspaces/{workspaceId}/runners/api-key', { onSuccess: confirming('API key Runner added.', () => invalidate(isAboutRunners)) })
}
