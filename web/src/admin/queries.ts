import { api } from '@/api/client'
import { confirming } from '@/lib/confirming'
import { goTo } from '@/lib/navigation'
import { sendManifestToGitHub } from './sendManifestToGitHub'

export function useConnections(workspaceId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/connections', { params: { path: { workspaceId } } })
}

export function useRepositories(workspaceId: string, connectionId: string) {
  return api.useQuery(
    'get',
    '/api/workspaces/{workspaceId}/connections/{connectionId}/repositories',
    { params: { path: { workspaceId, connectionId } } },
    { enabled: connectionId !== '' },
  )
}

export function useGitHubApp(workspaceId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/github-app', { params: { path: { workspaceId } } })
}

export function useCreatingTheGitHubApp() {
  return api.useMutation('post', '/api/workspaces/{workspaceId}/github-app/creations', { onSuccess: sendManifestToGitHub })
}

export function useInstallingTheGitHubApp() {
  return api.useMutation('post', '/api/workspaces/{workspaceId}/github-app/installations', { onSuccess: ({ installUrl }) => goTo(installUrl) })
}

export function useAddingAUser() {
  return api.useMutation('post', '/api/workspaces/{workspaceId}/users', { onSuccess: confirming('User added.') })
}
