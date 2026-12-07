import { keepPreviousData, type Query, useQuery } from '@tanstack/react-query'
import { api, fetchClient } from '@/api/client'
import { confirming } from '@/lib/confirming'
import type { components, operations } from '@/api/schema'
import { isAboutTheInbox } from '@/inbox/queries'
import { eitherOf, pathOf, pathParametersOf, useInvalidation, workspaceApi } from '@/lib/apiQueries'

type Attachment = components['schemas']['AttachmentDetails']

type RunState = components['schemas']['RunState']

type WorkItemFilters = NonNullable<NonNullable<operations['GetWorkItemsOfTheWorkspace']['parameters']['query']>>

const workItemPath = '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}'
const proposalPath = '/api/workspaces/{workspaceId}/proposals/{proposalId}'
const runPaths = [`${workspaceApi}/runs/{runId}`, `${workspaceApi}/runs/{runId}/transcript`, `${workspaceApi}/runs/{runId}/contribution`]

export const runningTranscriptRefreshesEvery = 3000

export function isAboutWorkItems(query: Query) {
  const path = pathOf(query)
  return path === `${workspaceApi}/work-items` || path.startsWith(`${workspaceApi}/projects/{key}/work-items`)
}

export const isAboutWorkItemsAndTheInbox = eitherOf(isAboutWorkItems, isAboutTheInbox)

export function isAboutProposals(query: Query) {
  const path = pathOf(query)
  return path.endsWith('/proposals') || path === proposalPath
}

const isAboutProposalsAndTheInbox = eitherOf(isAboutProposals, isAboutTheInbox)

export function isAboutRuns(query: Query) {
  return pathOf(query) === `${workspaceApi}/runs`
}

export function isAboutTheRun(runId: string) {
  return (query: Query) => runPaths.includes(pathOf(query)) && pathParametersOf(query).runId === runId
}

export function useWorkItemsOfTheWorkspace(workspaceId: string, filters: WorkItemFilters) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/work-items', { params: { path: { workspaceId }, query: filters } }, { placeholderData: keepPreviousData })
}

export function useWorkItem(workspaceId: string, projectKey: string, workItemKey: string) {
  return api.useQuery('get', workItemPath, { params: { path: { workspaceId, key: projectKey, workItemKey } } })
}

export function useOpenThePreview() {
  return api.useMutation('post', `${workItemPath}/preview/openings`)
}

export function useWorkItemFigures(workspaceId: string, projectKey: string, workItemKey: string) {
  return api.useQuery('get', `${workItemPath}/figures`, { params: { path: { workspaceId, key: projectKey, workItemKey } } })
}

export function useRuns(workspaceId: string, state: RunState[]) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/runs', { params: { path: { workspaceId }, query: { state } } }, { placeholderData: keepPreviousData })
}

export function useRun(workspaceId: string, runId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/runs/{runId}', { params: { path: { workspaceId, runId } } }, { enabled: Boolean(workspaceId) })
}

export function useTranscript(workspaceId: string, runId: string, running: boolean) {
  return api.useQuery(
    'get',
    '/api/workspaces/{workspaceId}/runs/{runId}/transcript',
    { params: { path: { workspaceId, runId } } },
    { refetchInterval: running ? runningTranscriptRefreshesEvery : false },
  )
}

export function useContribution(workspaceId: string, runId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/runs/{runId}/contribution', {
    params: { path: { workspaceId, runId } },
  })
}

export function useProposals(workspaceId: string, runId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/runs/{runId}/proposals', {
    params: { path: { workspaceId, runId } },
  })
}

export function useProposalsOfAWorkItem(workspaceId: string, projectKey: string, workItemKey: string, enabled: boolean) {
  return api.useQuery('get', `${workItemPath}/proposals`, { params: { path: { workspaceId, key: projectKey, workItemKey } } }, { enabled })
}

export function useProposalsOfAProject(workspaceId: string, projectKey: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/projects/{key}/proposals', { params: { path: { workspaceId, key: projectKey } } })
}

export function useProposal(workspaceId: string, proposalId: string) {
  return api.useQuery('get', proposalPath, { params: { path: { workspaceId, proposalId } } })
}

export function useAcceptingAProposal() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${proposalPath}/acceptance`, { onSuccess: confirming('Proposal accepted.', () => invalidate(isAboutProposalsAndTheInbox)) })
}

export function useRejectingAProposal() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${proposalPath}/rejection`, { onSuccess: confirming('Proposal rejected.', () => invalidate(isAboutProposalsAndTheInbox)) })
}

function readAsAddress(file: Blob) {
  return new Promise<string>((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(reader.result as string)
    reader.onerror = () => reject(reader.error)
    reader.readAsDataURL(file)
  })
}

export function useAttachmentAddress(workspaceId: string, runId: string, attachment: Attachment) {
  const file = useQuery({
    queryKey: ['attachment', workspaceId, runId, attachment.id],
    queryFn: async () => {
      const { data, error } = await fetchClient.GET('/api/workspaces/{workspaceId}/runs/{runId}/contribution/attachments/{attachmentId}', {
        params: { path: { workspaceId, runId, attachmentId: attachment.id } },
        parseAs: 'blob',
      })
      if (error || !data) throw new Error(`Sofa couldn’t give ${attachment.name}.`)
      return readAsAddress(new Blob([data as Blob], { type: attachment.contentType }))
    },
    staleTime: Infinity,
  })

  return { address: file.data, failed: file.isError }
}

export function useChangingTheTrack() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${workItemPath}/track`, { onSuccess: confirming('Track changed.', () => invalidate(isAboutWorkItems)) })
}

export function useApproving() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/phases/{phase}/approval`, {
    onSuccess: confirming('Approved.', () => invalidate(eitherOf(isAboutWorkItemsAndTheInbox, isAboutProposals))),
  })
}

export function useSendingBack() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/phases/{phase}/sending-back`, { onSuccess: confirming('Sent back.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useAnswering() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/questions/{questionId}/answer`, { onSuccess: confirming('Answer sent.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useResolving() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/pull-request/resolution`, { onSuccess: confirming('A Run will resolve the conflict.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useRetryingThePreview() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/preview/retry`, { onSuccess: confirming('Waiting for the Preview again.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useGoingOnWithoutAPreview() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/preview/going-on-without`, { onSuccess: confirming('The Showcaser will show the code alone.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useAccepting() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/validation/accept`, { onSuccess: confirming('Accepted.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useWithdrawingTheAccept() {
  const invalidate = useInvalidation()
  return api.useMutation('delete', `${workItemPath}/validation/accept`, { onSuccess: confirming('Accept withdrawn.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useFilingACorrection() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/corrections`, {
    onSuccess: confirming('Correction filed: Sofa files its issue and starts on it.', () => invalidate(isAboutWorkItemsAndTheInbox)),
  })
}

export function useAddingABlock() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/blocks`, { onSuccess: confirming('Block added.', () => invalidate(isAboutWorkItems)) })
}

export function useRemovingABlock() {
  const invalidate = useInvalidation()
  return api.useMutation('delete', `${workItemPath}/blocks/{blockingKey}`, { onSuccess: confirming('Block removed.', () => invalidate(isAboutWorkItems)) })
}

export function useChoosingTheValidationMode() {
  const invalidate = useInvalidation()
  return api.useMutation('put', `${workItemPath}/validation/mode`, { onSuccess: confirming('Validation mode changed.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useOneMoreRound() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/review/one-more-round`, { onSuccess: confirming('One more round started.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useLeavingAsIs() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/review/leaving-as-is`, { onSuccess: confirming('Left as is: the fixes still open become follow-ups.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useGoingOnWithout() {
  const invalidate = useInvalidation()
  return api.useMutation('post', `${workItemPath}/runs/{runId}/going-on-without`, { onSuccess: confirming('Going on without it.', () => invalidate(isAboutWorkItemsAndTheInbox)) })
}

export function useRetrying() {
  const invalidate = useInvalidation()
  return api.useMutation('post', '/api/workspaces/{workspaceId}/runs/{runId}/retry', {
    onSuccess: confirming('Retry started.', (_, { params }) => invalidate(eitherOf(isAboutWorkItemsAndTheInbox, isAboutRuns, isAboutTheRun(params.path.runId)))),
  })
}

export function useStopping() {
  const invalidate = useInvalidation()
  return api.useMutation('post', '/api/workspaces/{workspaceId}/runs/{runId}/stop', {
    onSuccess: confirming('Stopped.', (_, { params }) => invalidate(eitherOf(isAboutWorkItemsAndTheInbox, isAboutRuns, isAboutTheRun(params.path.runId)))),
  })
}
