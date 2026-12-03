import { screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { fakeGateway } from '@/test/fakeGateway'
import { renderAt } from '@/test/renderAt'
import { me } from '@/test/signedIn'
import { api, runDetails } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const waiting = { id: 'i1', kind: 'Approval', for: 'TheUser', subjectId: 's1', projectKey: 'WEB', workItemKey: 'WEB-11', title: 'WEB-11: Rate read books', detail: '', url: '', raisedAt: '2026-12-02T20:34:00Z' }
const listed = (key: string, state: string, doneAt: string | null = null) => ({
  key,
  title: `The work of ${key}`,
  projectKey: 'WEB',
  requestId: key,
  request: { repository: 'acme/web', number: 1, url: 'https://github.com/acme/web/issues/1' },
  delegatedBy: null,
  openedAt: '2026-11-28T09:00:00Z',
  state,
  phase: 'Plan',
  track: 'Full',
  rootKey: null,
  waiting: null,
  doneAt,
})

test('Home shows what waits for the User, what runs now and the Work Items that moved lately, each linking on', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/inbox`]: { body: [waiting] },
    [`GET ${api}/work-items`]: { body: [listed('WEB-2', 'Done', '2026-11-29T09:00:00Z'), listed('WEB-11', 'AwaitsApproval')] },
    [`GET ${api}/runs`]: { body: [{ run: runDetails('r1', { state: 'Running', phase: 'Plan', outcome: null }), workItemKey: 'WEB-11', projectKey: 'WEB', agentName: 'Lead', runnerName: null }] },
  })

  renderAt('/')

  const forYou = await screen.findByRole('region', { name: 'Waiting for you' })
  expect((await within(forYou).findByRole('link', { name: /WEB-11: Rate read books/ })).getAttribute('href')).toBe('/inbox/i1')
  const running = screen.getByRole('region', { name: 'Running now' })
  expect((await within(running).findByRole('link', { name: /Lead in Plan/ })).getAttribute('href')).toBe('/runs/r1')
  const lately = screen.getByRole('region', { name: 'Lately' })
  expect((await within(lately).findAllByRole('link')).slice(1).map((link) => link.getAttribute('href'))).toEqual(['/work-items/WEB-2', '/work-items/WEB-11'])
  expect(within(screen.getByRole('list', { name: 'At a glance' })).getByText('Waiting for you').nextSibling?.textContent).toBe('1')
})

test('Home says when nothing waits and nothing runs', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/inbox`]: { body: [] },
    [`GET ${api}/work-items`]: { body: [] },
    [`GET ${api}/runs`]: { body: [] },
  })

  renderAt('/')

  expect(await screen.findByText('Nothing waits for you.')).toBeDefined()
  expect(await screen.findByText('No Run is under way.')).toBeDefined()
})
