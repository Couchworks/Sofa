import { screen } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { openTheWorkItem } from '@/test/workItemPage'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

function showing(preview: unknown) {
  openTheWorkItem({ preview })
}

test('a root’s page links to its Preview once it is ready, naming the commit it shows', async () => {
  showing({ state: 'Ready', commit: '4444444abcdef', address: 'https://4444.web.pages.dev', description: null, logUrl: null })

  const link = await screen.findByRole('link', { name: 'Preview of 4444444' })
  expect(link.getAttribute('href')).toBe('https://4444.web.pages.dev')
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
