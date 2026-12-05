import { fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { choose, optionsOf } from '@/test/choose'
import { bodySent, sent } from '@/test/fakeGateway'
import { openTheWorkItem } from '@/test/workItemPage'
import { api, awaitingTheSpec, workItemApi } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const themeSwitch = { key: 'DEMO-4', title: 'Add a theme switch', state: 'AwaitsValidation', phase: 'Validate', ofACorrection: false }
const correction = { key: 'DEMO-7', title: 'Correction of DEMO-1: remember the theme', state: 'Running', phase: 'Plan', ofACorrection: true }
const blocked = { blocks: { blockedBy: [themeSwitch], blocking: [correction] } }

const requestsOfTheProject = [
  { id: 'w-1', key: 'DEMO-1', title: 'Add a dark mode toggle', rootKey: null, projectKey: 'DEMO' },
  { id: 'w-4', key: 'DEMO-4', title: 'Add a theme switch', rootKey: null, projectKey: 'DEMO' },
  { id: 'w-5', key: 'DEMO-5', title: 'Add a font-size choice', rootKey: null, projectKey: 'DEMO' },
  { id: 'w-6', key: 'DEMO-6', title: 'Settings page', rootKey: 'DEMO-5', projectKey: 'DEMO' },
  { id: 'w-8', key: 'DEMO-8', title: 'Name the theme in its label', rootKey: null, projectKey: 'DEMO', followsUpKey: 'DEMO-4' },
]

const listed = { [`GET ${api}/work-items`]: { body: requestsOfTheProject } }

test('a root lists the Requests blocking it and those it blocks, naming its Correction', async () => {
  openTheWorkItem(blocked, { more: listed })

  const blockedBy = await screen.findByRole('region', { name: 'Blocked by' })
  const blocking = screen.getByRole('region', { name: 'Blocking' })
  expect(within(blockedBy).getByRole('link', { name: 'DEMO-4' })).toBeDefined()
  expect(within(blockedBy).getByText('Waiting for Validation in Validate')).toBeDefined()
  expect(within(blocking).getByRole('link', { name: 'DEMO-7' })).toBeDefined()
  expect(within(blocking).getByText('Its Correction')).toBeDefined()
})

test('a User adds a Block from a picker of the Project’s Requests, which leaves out itself, children, follow-ups and those blocking it already', async () => {
  const { requests } = openTheWorkItem(blocked, {
    more: { ...listed, [`POST ${workItemApi}/blocks`]: { body: { ...awaitingTheSpec, ...blocked } } },
  })

  const picker = await screen.findByLabelText('Add a Request blocking it')
  const options = await optionsOf(picker)
  await choose(picker, 'DEMO-5 · Add a font-size choice')
  fireEvent.click(screen.getByRole('button', { name: 'Add the Block' }))

  expect(options).toEqual(['DEMO-5 · Add a font-size choice'])
  expect(await bodySent(requests, 'POST')).toEqual({ blockedBy: 'DEMO-5' })
  expect(await screen.findByText('Block added.')).toBeDefined()
})

test('a Block that would close a cycle is refused, saying why', async () => {
  openTheWorkItem(blocked, {
    more: {
      ...listed,
      [`POST ${workItemApi}/blocks`]: { status: 400, body: { title: 'DEMO-1 can’t be blocked by DEMO-5: DEMO-5 is already blocked by DEMO-1, so the Block would close a cycle.' } },
    },
  })

  await choose(await screen.findByLabelText('Add a Request blocking it'), 'DEMO-5 · Add a font-size choice')
  fireEvent.click(screen.getByRole('button', { name: 'Add the Block' }))

  expect((await screen.findByRole('alert')).textContent).toBe('DEMO-1 can’t be blocked by DEMO-5: DEMO-5 is already blocked by DEMO-1, so the Block would close a cycle.')
})

test('a User removes a Block', async () => {
  const { requests } = openTheWorkItem(blocked, {
    more: { ...listed, [`DELETE ${workItemApi}/blocks/DEMO-4`]: { body: { ...awaitingTheSpec, blocks: { blockedBy: [], blocking: [correction] } } } },
  })

  fireEvent.click(await screen.findByRole('button', { name: 'Remove DEMO-4’s Block' }))

  expect(new URL((await sent(requests, 'DELETE')).url).pathname).toBe(`${workItemApi}/blocks/DEMO-4`)
})

test('a done root’s Blocks can no longer change', async () => {
  openTheWorkItem({ ...blocked, state: 'Done', waiting: null }, { more: listed })

  await screen.findByRole('region', { name: 'Blocked by' })
  expect(screen.queryByRole('button', { name: 'Remove DEMO-4’s Block' })).toBeNull()
  expect(screen.queryByLabelText('Add a Request blocking it')).toBeNull()
})
