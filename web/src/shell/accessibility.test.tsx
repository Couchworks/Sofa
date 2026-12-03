import { screen } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import routes from '../../fixtures/routes.json'
import { accessibilityViolationsOf } from '@/test/accessibility'
import { installationGateway } from '@/test/installationGateway'
import { renderAt } from '@/test/renderAt'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

test.each(routes)('$path has no WCAG violation axe can find', async ({ path, heading }) => {
  installationGateway()
  renderAt(path)

  await screen.findByRole('heading', { level: 1, name: heading })
  await new Promise((settled) => setTimeout(settled, 50))

  expect(await accessibilityViolationsOf(document.body)).toEqual([])
})
