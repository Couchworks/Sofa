import { fireEvent, screen, waitFor } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent } from '@/test/fakeGateway'
import { navigation } from '@/test/navigation'
import { openTheWorkItem } from '@/test/workItemPage'
import { workItemApi } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

vi.mock('@/lib/navigation', async () => (await import('@/test/navigation')).navigation)

const ready = { state: 'Ready', commit: '4444444abcdef', address: 'https://4444.web.pages.dev', description: null, logUrl: null }

function showing(preview: unknown, opening: { status?: number; body?: unknown } = { body: { address: 'https://4444.web.pages.dev' } }) {
  return openTheWorkItem({ preview }, { more: { [`POST ${workItemApi}/preview/openings`]: opening } })
}

test('a root’s page links to its Preview once it is ready, naming the commit it shows', async () => {
  showing(ready)

  const link = await screen.findByRole('link', { name: 'Preview of 4444444' })
  expect(link.getAttribute('href')).toBe('https://4444.web.pages.dev')
})

test('opening a root’s Preview goes through Sofa, which counts it and answers where it is', async () => {
  const { requests } = showing(ready, { body: { address: 'https://4444.web.pages.dev' } })

  fireEvent.click(await screen.findByRole('link', { name: 'Preview of 4444444' }))

  expect(await bodySent(requests, 'POST')).toEqual({ guideRunId: null })
  await waitFor(() => expect(navigation.goTo).toHaveBeenCalledWith('https://4444.web.pages.dev'))
})

test('a Preview Sofa could not count still opens', async () => {
  navigation.goTo.mockClear()
  showing(ready, { status: 503, body: { title: 'Sofa could not count it.', status: 503 } })

  fireEvent.click(await screen.findByRole('link', { name: 'Preview of 4444444' }))

  await waitFor(() => expect(navigation.goTo).toHaveBeenCalledWith('https://4444.web.pages.dev'))
})

test('a Preview that failed says why and links to its log', async () => {
  showing({ state: 'Failed', commit: '5555555abcdef', address: null, description: 'npm run build failed', logUrl: 'https://github.com/acme/demo/actions/runs/5' })

  expect(await screen.findByText('Preview of 5555555 failed: npm run build failed')).toBeDefined()
  expect(screen.getByRole('link', { name: 'its log' }).getAttribute('href')).toBe('https://github.com/acme/demo/actions/runs/5')
})

test('a Work Item without a Preview shows none', async () => {
  showing(null)

  expect(await screen.findByText('Add a dark mode toggle')).toBeDefined()
  expect(screen.queryByText(/Preview of/)).toBeNull()
})
