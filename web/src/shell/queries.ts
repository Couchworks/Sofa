import { api } from '@/api/client'
import { goTo } from '@/lib/navigation'

export function useMe() {
  return api.useQuery('get', '/api/me')
}

export function useWorkspace() {
  const me = useMe()
  return { me, workspace: me.data?.workspaces[0] }
}

export function useGatewayStatus() {
  return api.useQuery('get', '/api/status')
}

export function useLinkingGitHub() {
  return api.useMutation('post', '/api/me/github-link', { onSuccess: ({ authorizeUrl }) => goTo(authorizeUrl) })
}
