import type { Query } from '@tanstack/react-query'
import { api } from '@/api/client'
import { confirming } from '@/lib/confirming'
import { pathOf, useInvalidation, workspaceApi } from '@/lib/apiQueries'

export function isAboutTeams(query: Query) {
  return pathOf(query) === `${workspaceApi}/teams`
}

export function useTeams(workspaceId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/teams', { params: { path: { workspaceId } } }, { enabled: Boolean(workspaceId) })
}

export function useUsers(workspaceId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/users', { params: { path: { workspaceId } } }, { enabled: Boolean(workspaceId) })
}

export function useNamedUsers(workspaceId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/user-names', { params: { path: { workspaceId } } })
}

export function useUserNames(workspaceId: string) {
  const names = useNamedUsers(workspaceId)
  return (userId: string | null | undefined) => (userId && names.data?.find((user) => user.userId === userId)?.name) ?? 'a User'
}

export function useAddingToATeam() {
  const invalidate = useInvalidation()
  return api.useMutation('post', '/api/workspaces/{workspaceId}/teams/{teamId}/users', { onSuccess: confirming('Added to the Team.', () => invalidate(isAboutTeams)) })
}

export function useRemovingFromATeam() {
  const invalidate = useInvalidation()
  return api.useMutation('delete', '/api/workspaces/{workspaceId}/teams/{teamId}/users/{userId}', { onSuccess: confirming('Removed from the Team.', () => invalidate(isAboutTeams)) })
}
