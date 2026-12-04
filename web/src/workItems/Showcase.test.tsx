import { renderAt } from '@/test/renderAt'
import { fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { fakeGateway, sent } from '@/test/fakeGateway'
import { me } from '@/test/signedIn'
import { api, awaitingTheSpec, demoProject, project, userNames, workItemApi } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const showcasingProject = {
  ...demoProject,
  phases: [
    ...demoProject.phases,
    { name: 'Showcase', instructions: '', position: 6, pattern: 'Solo', castAgentId: 'a6', gate: 'Auto', sandbox: 'Showcase' },
  ],
}

const showcaseRun = {
  runId: 'run-showcase',
  phase: 'Showcase',
  startedAt: '2026-12-04T09:40:00Z',
  retryOf: null,
  endedAs: 'Finished: showcased',
  endedAt: '2026-12-04T09:44:00Z',
  agentName: 'Showcaser',
}

function showing(workItem: Record<string, unknown>, more: Record<string, { body: unknown }> = {}) {
  const gateway = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: showcasingProject },
    [`GET ${api}/user-names`]: { body: userNames },
    [`GET ${workItemApi}`]: { body: { ...awaitingTheSpec, phase: 'Showcase', ...workItem } },
    ...more,
  })
  renderAt('/work-items/DEMO-1')
  return gateway
}

test('a root waiting for its Preview says so, and that the Showcaser starts once it is ready', async () => {
  showing({ state: 'AwaitsPreview', waiting: null })

  expect(await screen.findByText('Waiting for its Preview')).toBeDefined()
  const showcase = await screen.findByRole('region', { name: 'Showcase Phase' })
  expect(within(showcase).getByText('No Run yet: the Showcaser starts once the Preview of the Integration branch’s head is ready.')).toBeDefined()
})

const previewNotReady = {
  waitId: 'w-preview',
  kind: 'PreviewNotReady',
  why: 'The Preview of 2d4f6a8 failed: npm run build failed. Retry once it deploys again, or go on without a Preview.',
  since: '2026-12-04T09:50:00Z',
}

test.each([
  ['Retry', 'preview/retry'],
  ['Go on without a Preview', 'preview/going-on-without'],
])('a Preview that failed or never came waits for a User, who can %s', async (button, decision) => {
  const { requests } = showing({ state: 'AwaitsUser', waiting: previewNotReady }, {
    [`POST ${workItemApi}/${decision}`]: { body: { ...awaitingTheSpec, state: 'Running', waiting: null } },
  })

  expect(await screen.findByText(previewNotReady.why)).toBeDefined()
  fireEvent.click(screen.getByRole('button', { name: button }))

  expect(new URL((await sent(requests, 'POST')).url).pathname).toBe(`${workItemApi}/${decision}`)
})

test('a showcased root’s Showcase Phase links to its Validation guide', async () => {
  showing({ state: 'AwaitsPullRequest', runs: [...awaitingTheSpec.runs, showcaseRun], guide: { runId: 'run-showcase', commit: 'abc', previewAddress: null, checks: [] } })

  const showcase = await screen.findByRole('region', { name: 'Showcase Phase' })
  expect(within(showcase).getByRole('link', { name: 'See the Validation guide' }).getAttribute('href')).toBe('/work-items/DEMO-1/validation')
})
