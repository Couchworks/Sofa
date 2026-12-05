import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { awaitingTheSpec } from '@/test/workItems'
import { mayStillBeBlocked } from './blocks'

type WorkItem = components['schemas']['WorkItemDetails']

const implementRun = { ...awaitingTheSpec.runs[0], runId: 'run-implement', phase: 'Implement' }

test.each([
  [{}, true],
  [{ state: 'Done' }, false],
  [{ state: 'AwaitsIntegrationBranch' }, false],
  [{ integrationBranch: 'sofa/DEMO-1' }, false],
  [{ runs: [...awaitingTheSpec.runs, implementRun] }, false],
])('a root may still be blocked only until its work begins', (changed, may) => {
  expect(mayStillBeBlocked({ ...awaitingTheSpec, ...changed } as unknown as WorkItem)).toBe(may)
})
