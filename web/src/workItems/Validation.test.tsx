import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent } from '@/test/fakeGateway'
import { navigation } from '@/test/navigation'
import { openTheWorkItem } from '@/test/workItemPage'
import { api, awaitingTheSpec, workItemApi } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

vi.mock('@/lib/navigation', async () => (await import('@/test/navigation')).navigation)

const address = 'https://7c3e1a9b.sofa-trial-web.pages.dev'
const head = '7c3e1a9b5d2f4e6a8c0b1d3f5a7c9e2b4d6f8a0c'
const pullRequest = { repository: 'acme/demo', number: 21, url: 'https://github.com/acme/demo/pull/21', state: 'Open', intoDefaultBranch: true, baseBranch: 'main' }

const showcaseRun = (runId: string, endedAt: string | null) => ({
  runId,
  phase: 'Showcase',
  startedAt: '2026-12-04T09:40:00Z',
  retryOf: null,
  endedAs: endedAt ? 'Finished: showcased' : null,
  endedAt,
  agentName: 'Showcaser',
})

const guide = {
  runId: 'run-showcase',
  commit: head,
  previewAddress: address,
  checks: [
    { criterion: 'A switch in the header turns the page dark.', address, steps: ['Open the reading list.', 'Click the switch.'], screenshot: 'dark.png' },
    { criterion: 'The page follows the system setting.', address, steps: ['Set the system to dark.'], screenshot: null },
  ],
}

const contribution = (runId: string, markdown: string, attachments: unknown[] = []) => ({
  [`GET ${api}/runs/${runId}/contribution`]: { body: { runId, outcome: 'showcased', markdown, attachments } },
})

const darkShot = { id: 'att-dark', name: 'dark.png', contentType: 'image/png', size: 3 }

function validationOf(workItem: Record<string, unknown>, more: Record<string, { body: unknown }> = {}, at = '/work-items/DEMO-1/validation') {
  return openTheWorkItem({ phase: 'Showcase', waiting: null, pullRequest, ...workItem }, { at, more })
}

const showcased = { state: 'AwaitsPullRequest', runs: [...awaitingTheSpec.runs, showcaseRun('run-showcase', '2026-12-04T09:44:00Z')], guide }

test('a showcased root’s Validation section shows the summary, the Preview, each check and the pull request with its changed files', async () => {
  validationOf(showcased, {
    ...contribution('run-showcase', 'The header now has a **theme switch**.', [darkShot]),
    [`GET ${api}/runs/run-showcase/contribution/attachments/att-dark`]: { body: 'png' },
  })

  const validation = await screen.findByRole('region', { name: 'Validation' })
  expect(await within(validation).findByText('theme switch', { selector: 'strong' })).toBeDefined()
  expect(within(validation).getByText(/Shown in the Preview of 7c3e1a9/)).toBeDefined()
  expect(within(validation).getByRole('link', { name: address }).getAttribute('href')).toBe(address)
  const checks = within(validation).getAllByRole('listitem', { name: /^Check / })
  expect(checks).toHaveLength(2)
  expect(within(checks[0]).getByText('A switch in the header turns the page dark.')).toBeDefined()
  expect(within(checks[0]).getByText('Click the switch.')).toBeDefined()
  expect(await within(checks[0]).findByRole('button', { name: 'Open dark.png large' })).toBeDefined()
  expect(within(checks[1]).getByText('No screenshot.')).toBeDefined()
  expect(within(validation).getByRole('link', { name: 'Pull request #21' }).getAttribute('href')).toBe(pullRequest.url)
  expect(within(validation).getByRole('link', { name: 'Its changed files' }).getAttribute('href')).toBe(`${pullRequest.url}/files`)
})

test('a check’s screenshot opens large on a click', async () => {
  validationOf(showcased, {
    ...contribution('run-showcase', 'A switch.', [darkShot]),
    [`GET ${api}/runs/run-showcase/contribution/attachments/att-dark`]: { body: 'png' },
  })

  fireEvent.click(await screen.findByRole('button', { name: 'Open dark.png large' }))

  const large = await screen.findByRole('dialog', { name: 'dark.png' })
  expect(within(large).getByRole('img', { name: 'dark.png' })).toBeDefined()
})

test('the Validation section sits between the plan and the children, for a root that reached Showcase', async () => {
  validationOf(showcased, contribution('run-showcase', 'A switch.'), '/work-items/DEMO-1')

  const tabs = await screen.findByRole('navigation', { name: 'Sections' })
  expect(within(tabs).getByRole('link', { name: 'Validation' }).getAttribute('href')).toBe('/work-items/DEMO-1/validation')
})

test('a root waiting for its Preview says so in its Validation section', async () => {
  validationOf({ state: 'AwaitsPreview' })

  const validation = await screen.findByRole('region', { name: 'Validation' })
  expect(within(validation).getByText('Waiting for the Preview of its head: the Showcaser starts once it is ready.')).toBeDefined()
})

test('a failed Preview shows in the Validation section with its log', async () => {
  validationOf({
    state: 'AwaitsUser',
    waiting: { waitId: 'w', kind: 'PreviewNotReady', why: 'The Preview of 2d4f6a8 failed: npm run build failed.', since: '2026-12-04T09:50:00Z' },
    preview: { state: 'Failed', commit: '2d4f6a8c0e1b', address: null, description: 'npm run build failed', logUrl: 'https://github.com/acme/demo/actions/runs/31' },
  })

  const validation = await screen.findByRole('region', { name: 'Validation' })
  expect(within(validation).getByText('Preview of 2d4f6a8 failed: npm run build failed')).toBeDefined()
  expect(within(validation).getByRole('link', { name: 'its log' }).getAttribute('href')).toBe('https://github.com/acme/demo/actions/runs/31')
})

test('a guide written without a Preview says none was seen', async () => {
  validationOf(
    { ...showcased, guide: { runId: 'run-showcase', commit: '9999999abcdef', previewAddress: null, checks: [{ criterion: 'The page turns dark.', address: null, steps: ['Read src/theme.ts.'], screenshot: null }] } },
    contribution('run-showcase', 'No Preview was seen.'),
  )

  const validation = await screen.findByRole('region', { name: 'Validation' })
  expect(within(validation).getByText('No Preview of 9999999 was seen: shown from the code alone.')).toBeDefined()
})

test('a guide from before the head moved is kept under the Run that wrote it, while the new head waits for its Preview', async () => {
  validationOf(
    { state: 'AwaitsPreview', runs: [...awaitingTheSpec.runs, showcaseRun('run-showcase', '2026-12-04T09:44:00Z')], guide, earlierGuides: [] },
    contribution('run-showcase', 'A switch.'),
  )

  const validation = await screen.findByRole('region', { name: 'Validation' })
  expect(within(validation).getByText('Waiting for the Preview of its head: the Showcaser starts once it is ready.')).toBeDefined()
  const earlier = within(validation).getByRole('region', { name: 'Earlier guides' })
  expect(within(earlier).getByRole('link', { name: 'The Showcaser’s Run' }).getAttribute('href')).toBe('/runs/run-showcase')
  expect(within(earlier).getByText(/^Of 7c3e1a9, kept from before the head moved/)).toBeDefined()
})

test('a guide before the latest is kept as an earlier one', async () => {
  const older = { ...guide, runId: 'run-older', commit: '1111111aaaa' }
  validationOf(
    { ...showcased, runs: [...showcased.runs, showcaseRun('run-older', '2026-12-04T09:30:00Z')], earlierGuides: [older] },
    { ...contribution('run-showcase', 'The new head.'), ...contribution('run-older', 'The old head.') },
  )

  const validation = await screen.findByRole('region', { name: 'Validation' })
  const earlier = within(validation).getByRole('region', { name: 'Earlier guides' })
  expect(within(earlier).getByRole('link', { name: 'The Showcaser’s Run' }).getAttribute('href')).toBe('/runs/run-older')
  expect(within(earlier).getByText(/^Of 1111111, kept from before the head moved/)).toBeDefined()
})

test('a child links to its root’s Validation guide', async () => {
  validationOf(
    {
      phase: 'Review',
      root: { key: 'DEMO-7', title: 'The root', id: 'root' },
      part: { placeInPlan: 1, covers: 'Its part.', acceptanceCriteria: [], blockedBy: [], runsItsChildrenRead: [] },
    },
    {},
    '/work-items/DEMO-1',
  )

  expect((await screen.findByRole('link', { name: 'DEMO-7’s Validation guide' })).getAttribute('href')).toBe('/work-items/DEMO-7/validation')
})

test('opening the Preview a guide was shown in goes through Sofa, naming the guide', async () => {
  const { requests } = validationOf(showcased, { ...contribution('run-showcase', 'Shown.'), [`POST ${workItemApi}/preview/openings`]: { body: { address } } })

  const validation = await screen.findByRole('region', { name: 'Validation' })
  fireEvent.click(within(validation).getByRole('link', { name: address }))

  expect(await bodySent(requests, 'POST')).toEqual({ guideRunId: 'run-showcase' })
  await waitFor(() => expect(navigation.goTo).toHaveBeenCalledWith(address))
})
