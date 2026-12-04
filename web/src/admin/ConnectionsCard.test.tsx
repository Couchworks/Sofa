import { screen } from '@testing-library/react'
import { expect, test } from 'vitest'
import { fakeGateway, renderWithQueries } from '@/test/fakeGateway'
import { ConnectionsCard } from './ConnectionsCard'

test('lists the Workspace’s Connections', async () => {
  fakeGateway({
    'GET /api/workspaces/0195e7a0-0000-7000-8000-000000000002/connections': {
      body: [
        {
          id: '0190a0a0-0000-7000-8000-000000000001',
          system: 'GitHub',
          account: 'acme',
          accountType: 'Organization',
          addedAt: '2026-11-27T12:00:00Z',
          suspended: false,
          missingGrants: [],
        },
        {
          id: '0190a0a0-0000-7000-8000-000000000002',
          system: 'GitHub',
          account: 'ada',
          accountType: 'User',
          addedAt: '2026-11-27T12:00:00Z',
          suspended: true,
          missingGrants: null,
        },
      ],
    },
  })

  renderWithQueries(<ConnectionsCard workspaceId="0195e7a0-0000-7000-8000-000000000002" />)

  expect(await screen.findByText('acme')).toBeDefined()
  expect(screen.getByText('ada')).toBeDefined()
  expect(screen.getByText('Suspended')).toBeDefined()
})

test('says how to add the first Connection', async () => {
  fakeGateway({ 'GET /api/workspaces/0195e7a0-0000-7000-8000-000000000002/connections': { body: [] } })

  renderWithQueries(<ConnectionsCard workspaceId="0195e7a0-0000-7000-8000-000000000002" />)

  expect(await screen.findByText(/Install the GitHub App/)).toBeDefined()
})

test('names what an installation hasn’t granted yet and where its owner accepts it', async () => {
  fakeGateway({
    'GET /api/workspaces/0195e7a0-0000-7000-8000-000000000002/connections': {
      body: [
        {
          id: '0190a0a0-0000-7000-8000-000000000001',
          system: 'GitHub',
          account: 'Couchworks',
          accountType: 'Organization',
          addedAt: '2026-11-27T12:00:00Z',
          suspended: false,
          missingGrants: ['Deployments: read', 'the deployment_status event'],
        },
      ],
    },
  })

  renderWithQueries(<ConnectionsCard workspaceId="0195e7a0-0000-7000-8000-000000000002" />)

  expect(await screen.findByText('Needs permissions')).toBeDefined()
  expect(screen.getByText(/Deployments: read and the deployment_status event/)).toBeDefined()
  expect(screen.getByRole('link', { name: 'Couchworks’ installation settings' }).getAttribute('href')).toBe(
    'https://github.com/organizations/Couchworks/settings/installations',
  )
})
