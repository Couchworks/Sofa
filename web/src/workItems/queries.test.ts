import type { Query } from '@tanstack/react-query'
import { expect, test } from 'vitest'
import { isAboutTheRun, isAboutWorkItems, isAboutWorkItemsAndTheInbox } from './queries'

const workspaceId = 'w1'
const queryOf = (path: string, parameters: Record<string, string> = {}) =>
  ({ queryKey: ['get', path, { params: { path: { workspaceId, ...parameters } } }] }) as unknown as Query

const workItems = queryOf('/api/workspaces/{workspaceId}/projects/{key}/work-items', { key: 'DEMO' })
const workItem = queryOf('/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}', { key: 'DEMO', workItemKey: 'DEMO-1' })
const project = queryOf('/api/workspaces/{workspaceId}/projects/{key}', { key: 'DEMO' })
const inbox = queryOf('/api/workspaces/{workspaceId}/inbox')

test('a Work Item’s change is about every list and page of Work Items, and not about its Project', () => {
  expect(isAboutWorkItems(workItems)).toBe(true)
  expect(isAboutWorkItems(queryOf('/api/workspaces/{workspaceId}/work-items'))).toBe(true)
  expect(isAboutWorkItems(workItem)).toBe(true)
  expect(isAboutWorkItems(project)).toBe(false)
  expect(isAboutWorkItems(inbox)).toBe(false)
})

test('a settled wait is about the Work Items and the Inbox', () => {
  expect(isAboutWorkItemsAndTheInbox(workItem)).toBe(true)
  expect(isAboutWorkItemsAndTheInbox(inbox)).toBe(true)
  expect(isAboutWorkItemsAndTheInbox(project)).toBe(false)
})

test('a Run’s change is about that Run, its Transcript and its Contribution only', () => {
  const isAboutRun1 = isAboutTheRun('r1')

  expect(isAboutRun1(queryOf('/api/workspaces/{workspaceId}/runs/{runId}', { runId: 'r1' }))).toBe(true)
  expect(isAboutRun1(queryOf('/api/workspaces/{workspaceId}/runs/{runId}/transcript', { runId: 'r1' }))).toBe(true)
  expect(isAboutRun1(queryOf('/api/workspaces/{workspaceId}/runs/{runId}/contribution', { runId: 'r1' }))).toBe(true)
  expect(isAboutRun1(queryOf('/api/workspaces/{workspaceId}/runs/{runId}', { runId: 'r2' }))).toBe(false)
  expect(isAboutRun1(workItem)).toBe(false)
})
