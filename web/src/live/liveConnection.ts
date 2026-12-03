import { HubConnectionBuilder, HubConnectionState, type HubConnection } from '@microsoft/signalr'
import type { QueryClient } from '@tanstack/react-query'
import { accessToken } from '@/auth/session'
import { isAboutTheInbox } from '@/inbox/queries'
import { isAboutRuns, isAboutTheRun, isAboutWorkItemsAndTheInbox } from '@/workItems/queries'

export type WorkItemChanged = { projectKey: string; workItemKey: string }
export type RunChanged = { runId: string; workItemId: string; state: string }

export function hearLiveUpdates(connection: HubConnection, queries: QueryClient) {
  connection.on('workItemChanged', () => {
    void queries.invalidateQueries({ predicate: isAboutWorkItemsAndTheInbox })
  })
  connection.on('runChanged', ({ runId }: RunChanged) => {
    void queries.invalidateQueries({ predicate: (query) => isAboutRuns(query) || isAboutTheRun(runId)(query) })
  })
  connection.on('inboxChanged', () => {
    void queries.invalidateQueries({ predicate: isAboutTheInbox })
  })
}

export function connectionTo(workspaceId: string) {
  return new HubConnectionBuilder()
    .withUrl(`${window.location.origin}/api/workspaces/${workspaceId}/live`, { accessTokenFactory: async () => (await accessToken()) ?? '' })
    .withAutomaticReconnect()
    .build()
}

export function isConnected(connection: HubConnection) {
  return connection.state === HubConnectionState.Connected
}
