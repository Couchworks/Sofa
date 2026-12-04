import { expect, test } from 'vitest'
import { awaitingTheSpec } from '@/test/workItems'
import { guidesOf } from './guides'

type WorkItem = Parameters<typeof guidesOf>[0]

const guide = (runId: string) => ({ runId, commit: runId, previewAddress: null, checks: [] })
const showcased = { ...awaitingTheSpec, state: 'AwaitsPullRequest', waiting: null, guide: guide('second'), earlierGuides: [guide('first')] } as never as WorkItem

test('the latest guide is the current one, the earlier ones listed newest first', () => {
  const twice = { ...showcased, earlierGuides: [guide('first'), guide('second')], guide: guide('third') } as WorkItem

  expect(guidesOf(twice).current?.runId).toBe('third')
  expect(guidesOf(twice).earlier.map((earlier) => earlier.runId)).toEqual(['second', 'first'])
})

test('a root showcasing a new head has no current guide, its latest one being earlier', () => {
  const waiting = { ...showcased, state: 'AwaitsPreview' } as WorkItem

  expect(guidesOf(waiting).current).toBeUndefined()
  expect(guidesOf(waiting).earlier.map((earlier) => earlier.runId)).toEqual(['second', 'first'])
})

test('a root waiting for a User over its Preview, or whose Showcaser runs, is showcasing anew', () => {
  const overItsPreview = { ...showcased, state: 'AwaitsUser', waiting: { waitId: 'w', kind: 'PreviewNotReady', why: '', since: '' } } as WorkItem
  const running = { ...showcased, state: 'Running', runs: [{ runId: 'r', phase: 'Showcase', startedAt: '', retryOf: null, endedAs: null, endedAt: null }] } as never as WorkItem

  expect(guidesOf(overItsPreview).current).toBeUndefined()
  expect(guidesOf(running).current).toBeUndefined()
})
