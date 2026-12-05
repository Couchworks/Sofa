import { fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent } from '@/test/fakeGateway'
import { gated, head, pullRequest } from '@/test/validation'
import { openTheWorkItem } from '@/test/workItemPage'
import { awaitingTheSpec, workItemApi } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const validation = gated
const guide = {
  runId: 'run-showcase',
  commit: head,
  previewAddress: 'https://7c3e.demo.pages.dev',
  checks: [
    { criterion: 'The theme switches at once.', address: 'https://7c3e.demo.pages.dev/', steps: ['Click the switch.'], screenshot: null },
    { criterion: 'The choice is kept after a reload.', address: 'https://7c3e.demo.pages.dev/', steps: ['Click the switch.', 'Reload.'], screenshot: null },
  ],
}

const awaitingValidation = {
  phase: 'Validate',
  state: 'AwaitsValidation',
  pullRequest,
  validation,
  guide,
  waiting: {
    waitId: 'w-validate',
    kind: 'Validation',
    why: 'Validate DEMO-1: its Validation guide and its Preview show what changed at 7c3e1a9. Accept it to merge it into the main branch, or file a Correction.',
    since: '2026-12-05T09:00:00Z',
  },
}

const corrected = { ...awaitingValidation, blocks: { blockedBy: [], blocking: [{ key: 'DEMO-7', title: 'Correction of DEMO-1: remember the theme', state: 'Running', phase: 'Triage', ofACorrection: true }] } }

test('a Correction is filed from the guide, saying what to change and which checks failed', async () => {
  const { requests } = openTheWorkItem(awaitingValidation, {
    more: { [`POST ${workItemApi}/corrections`]: { body: { ...awaitingTheSpec, ...awaitingValidation } } },
  })

  fireEvent.click(await screen.findByRole('button', { name: 'File a Correction…' }))
  const dialog = await screen.findByRole('dialog', { name: 'File a Correction of DEMO-1' })
  const file = within(dialog).getByRole('button', { name: 'File the Correction' }) as HTMLButtonElement
  const nothingSaid = file.disabled
  fireEvent.change(within(dialog).getByLabelText('What should change?'), { target: { value: ' The switch should remember the choice after a reload. ' } })
  fireEvent.click(within(dialog).getByLabelText('The choice is kept after a reload.'))
  fireEvent.click(file)

  expect(nothingSaid).toBe(true)
  expect(await bodySent(requests, 'POST')).toEqual({ whatToChange: 'The switch should remember the choice after a reload.', failedChecks: [2] })
  expect(await screen.findByText('Correction filed: Sofa files its issue and starts on it.')).toBeDefined()
})

test('a Request waiting for Validation names its Correction beside Accept', async () => {
  openTheWorkItem(corrected)

  expect(await screen.findByText('It waits for its Correction, DEMO-7: accepting it alone merges it without it.')).toBeDefined()
})

test('a finished root’s Validation section files a Correction of it', async () => {
  openTheWorkItem(
    { ...awaitingValidation, state: 'Done', waiting: null, validation: { ...validation, standing: 'Accepted', accept: { head, byUserId: null, byGitHubLogin: 'bo-gh', at: '2026-12-05T09:10:00Z' } } },
    { at: '/work-items/DEMO-1/validation' },
  )

  expect(await screen.findByText('Found something to change in it? A Correction builds on this work as a new Request.')).toBeDefined()
  expect(screen.getByRole('button', { name: 'File a Correction…' })).toBeDefined()
})
