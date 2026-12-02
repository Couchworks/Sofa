import { api } from '@/api/client'

export function useMe() {
  return api.useQuery('get', '/api/me')
}

export function useWorkspace() {
  const me = useMe()
  return { me, workspace: me.data?.workspaces[0] }
}
