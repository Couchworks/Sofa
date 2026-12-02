import type { Query } from '@tanstack/react-query'
import { expect, test } from 'vitest'
import { eitherOf, pathOf, pathParametersOf } from './apiQueries'

const queryOf = (queryKey: unknown[]) => ({ queryKey }) as unknown as Query

test('a query of the API is known by its path and its path’s parameters', () => {
  const run = queryOf(['get', '/api/workspaces/{workspaceId}/runs/{runId}', { params: { path: { workspaceId: 'w1', runId: 'r1' } } }])

  expect(pathOf(run)).toBe('/api/workspaces/{workspaceId}/runs/{runId}')
  expect(pathParametersOf(run)).toEqual({ workspaceId: 'w1', runId: 'r1' })
})

test('a query of something else has no path', () => {
  const session = queryOf(['session'])

  expect(pathOf(session)).toBe('')
  expect(pathParametersOf(session)).toEqual({})
})

test('either of two predicates matches what one of them matches', () => {
  const isSession = (query: Query) => query.queryKey[0] === 'session'
  const isAttachment = (query: Query) => query.queryKey[0] === 'attachment'
  const either = eitherOf(isSession, isAttachment)

  expect(either(queryOf(['session']))).toBe(true)
  expect(either(queryOf(['attachment']))).toBe(true)
  expect(either(queryOf(['github-sign-in']))).toBe(false)
})
