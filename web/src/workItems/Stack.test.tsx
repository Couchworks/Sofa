import { fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent } from '@/test/fakeGateway'
import { awaitingValidation, gated, head } from '@/test/validation'
import { openTheWorkItem } from '@/test/workItemPage'
import { ada, awaitingTheSpec, workItemApi } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const themeSwitch = {
  key: 'DEMO-4',
  title: 'Add a theme switch',
  state: 'AwaitsValidation',
  phase: 'Validate',
  accepted: false,
  acceptedWith: null,
}
const settingsPage = {
  key: 'DEMO-2',
  title: 'Add a settings page',
  state: 'Done',
  phase: 'Validate',
  accepted: true,
  acceptedWith: null,
}
const fontSize = {
  key: 'DEMO-9',
  title: 'Remember the font size',
  state: 'Running',
  phase: 'Plan',
  accepted: false,
  acceptedWith: null,
}

const inAStack = { ...awaitingValidation, stack: { below: [settingsPage, themeSwitch], above: [fontSize] } }

test('a root shows its Stack, the Requests below and above it, each with its Phase and whether it is accepted', async () => {
  openTheWorkItem(inAStack)

  const below = await screen.findByRole('region', { name: 'Below it' })
  const above = screen.getByRole('region', { name: 'Above it' })
  expect(
    within(below)
      .getAllByRole('link')
      .map((link) => link.textContent),
  ).toEqual(['DEMO-2', 'DEMO-4'])
  expect(within(below).getByText('Merged, Accepted')).toBeDefined()
  expect(within(below).getByText('Waiting for Validation in Validate')).toBeDefined()
  expect(within(above).getByRole('link', { name: 'DEMO-9' })).toBeDefined()
  expect(within(above).getByText('Running in Plan')).toBeDefined()
})

test('a Request accepted with the one above it says so in its Stack', async () => {
  openTheWorkItem({
    ...inAStack,
    stack: {
      below: [
        {
          ...themeSwitch,
          state: 'AwaitsTheStack',
          accepted: true,
          acceptedWith: 'DEMO-1',
        },
      ],
      above: [],
    },
  })

  const below = await screen.findByRole('region', { name: 'Below it' })
  expect(within(below).getByText('Accepted with DEMO-1')).toBeDefined()
})

test('a Request accepted with the one above it stands accepted with it, waiting for its merge', async () => {
  openTheWorkItem(
    {
      ...inAStack,
      state: 'AwaitsTheStack',
      waiting: null,
      validation: {
        ...gated,
        accept: {
          head,
          byUserId: ada,
          byGitHubLogin: null,
          at: '2026-12-05T09:10:00Z',
          with: 'DEMO-9',
        },
      },
      stack: {
        below: [],
        above: [
          {
            ...fontSize,
            state: 'QueuedToMerge',
            phase: 'Validate',
            accepted: true,
          },
        ],
      },
    },
    { at: '/work-items/DEMO-1/validation' },
  )

  const standing = await screen.findByRole('status', {
    name: 'Its Validation',
  })
  expect(standing.textContent).toBe('Accepted with DEMO-9 by Ada Lovelace at 7c3e1a9: it reaches the main branch in DEMO-9’s merge.')
})

test('accepting a Request with unaccepted Requests below it in its Stack shows them before the User confirms', async () => {
  const { requests } = openTheWorkItem(inAStack, {
    more: {
      [`POST ${workItemApi}/validation/accept`]: {
        body: { ...awaitingTheSpec, ...inAStack, state: 'Blocked' },
      },
    },
  })

  fireEvent.click(await screen.findByRole('button', { name: 'Accept…' }))
  const dialog = await screen.findByRole('dialog', {
    name: 'Accept DEMO-1 and its Stack',
  })
  expect(within(dialog).getByRole('link', { name: 'DEMO-4' })).toBeDefined()
  expect(within(dialog).queryByRole('link', { name: 'DEMO-2' })).toBeNull()
  fireEvent.click(within(dialog).getByRole('button', { name: 'Accept DEMO-1 and DEMO-4' }))

  expect(await bodySent(requests, 'POST')).toEqual({ head })
  expect(await screen.findByText('Accepted.')).toBeDefined()
})
