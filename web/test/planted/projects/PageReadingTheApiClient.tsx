import { api } from '@/api/client'

export function PageReadingTheApiClient({ workspaceId }: { workspaceId: string }) {
  const projects = api.useQuery('get', '/api/workspaces/{workspaceId}/projects', { params: { path: { workspaceId } } })
  return <p>{projects.data?.length}</p>
}
