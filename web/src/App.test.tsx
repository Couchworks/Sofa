import { cleanup, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import App from './App'
import { fakeGateway, renderWithQueries } from '@/test/fakeGateway'

const session = vi.hoisted(() => ({
  signedInUser: vi.fn(),
  accessToken: vi.fn(),
  startSigningIn: vi.fn(),
  finishSigningIn: vi.fn(),
  signOut: vi.fn(),
  userManager: { signinRedirect: vi.fn() },
}))
vi.mock('@/auth/session', () => session)

const navigation = vi.hoisted(() => ({ goTo: vi.fn(), replaceWith: vi.fn() }))
vi.mock('@/lib/navigation', () => navigation)

const ada = {
  id: '0195e7a0-0000-7000-8000-000000000001',
  name: 'Ada Lovelace',
  email: 'ada@example.com',
  gitHubLogin: null,
  workspaces: [
    { id: '0195e7a0-0000-7000-8000-000000000002', name: "Ada's Workspace", isAdmin: true, teams: [{ id: '0195e7a0-0000-7000-8000-000000000003', name: 'Engines' }] },
  ],
}

beforeEach(() => {
  session.signedInUser.mockResolvedValue({ access_token: 'adas-token' })
  session.accessToken.mockResolvedValue('adas-token')
})

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
  vi.clearAllMocks()
})

function renderAt(pathname: string, search = '') {
  renderWithQueries(<App location={{ pathname, search }} />)
}

function requestTo(requests: Request[], path: string) {
  return requests.find((request) => new URL(request.url).pathname === path)
}

test('shows who is signed in, asking the App Gateway with their token', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: ada },
    'GET /api/status': { body: { name: 'Sofa', environment: 'Development', time: '2026-11-27T12:00:00Z' } },
  })

  renderAt('/')

  expect(await screen.findByText('Ada Lovelace')).toBeDefined()
  expect(screen.getByText('ada@example.com')).toBeDefined()
  expect(screen.getByText("Ada's Workspace")).toBeDefined()
  expect(screen.getByText('Engines')).toBeDefined()
  expect(screen.getByText('Admin')).toBeDefined()
  expect(await screen.findByText('Up')).toBeDefined()
  expect(requestTo(requests, '/api/me')!.headers.get('Authorization')).toBe('Bearer adas-token')
})

test('starts signing in when no one is signed in', async () => {
  session.signedInUser.mockResolvedValue(null)
  fakeGateway({})

  renderAt('/')

  await waitFor(() => expect(session.startSigningIn).toHaveBeenCalledOnce())
})

test('signs out from the button', async () => {
  fakeGateway({ 'GET /api/me': { body: ada } })
  renderAt('/')

  fireEvent.click(await screen.findByRole('button', { name: 'Sign out' }))

  expect(session.signOut).toHaveBeenCalledOnce()
})

test('shows the App Gateway unreachable when its status fails', async () => {
  fakeGateway({ 'GET /api/me': { body: ada }, 'GET /api/status': { status: 502 } })

  renderAt('/')

  expect(await screen.findByText('Unreachable')).toBeDefined()
})

function fillIn(label: string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

test('signing in posts the email and password, then goes back to the authorization request', async () => {
  const { requests } = fakeGateway({ 'POST /account/sign-in': { status: 204 } })
  renderAt('/sign-in', '?returnUrl=%2Fconnect%2Fauthorize%3Fclient_id%3Dsofa-web')

  fillIn('Email', 'ada@example.com')
  fillIn('Password', 'a long enough password')
  fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

  await waitFor(() => expect(navigation.goTo).toHaveBeenCalledWith('/connect/authorize?client_id=sofa-web'))
  expect(await requestTo(requests, '/account/sign-in')!.json()).toEqual({ email: 'ada@example.com', password: 'a long enough password' })
})

test('a refused sign-in says why and stays on the page', async () => {
  fakeGateway({
    'POST /account/sign-in': { status: 401, body: { title: "That email and password don't match a User." } },
  })
  renderAt('/sign-in', '?returnUrl=%2Fconnect%2Fauthorize%3F')

  fillIn('Email', 'ada@example.com')
  fillIn('Password', 'wrong')
  fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

  expect((await screen.findByRole('alert')).textContent).toBe("That email and password don't match a User.")
  expect(navigation.goTo).not.toHaveBeenCalled()
})

test('after signing in, a return address elsewhere is not followed', async () => {
  fakeGateway({ 'POST /account/sign-in': { status: 204 } })
  renderAt('/sign-in', '?returnUrl=https%3A%2F%2Fevil.example%2Fconnect%2Fauthorize%3F')

  fillIn('Email', 'ada@example.com')
  fillIn('Password', 'a long enough password')
  fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

  await waitFor(() => expect(navigation.goTo).toHaveBeenCalledWith('/'))
})

test('a User who is no Admin sees no admin pages', async () => {
  const bea = { ...ada, workspaces: [{ ...ada.workspaces[0], isAdmin: false }] }
  fakeGateway({ 'GET /api/me': { body: bea } })

  renderAt('/')

  expect(await screen.findByRole('button', { name: 'Link your GitHub account' })).toBeDefined()
  expect(screen.queryByText('GitHub App')).toBeNull()
})

test('an Admin sees the admin pages of the Workspace they administer', async () => {
  const { requests } = fakeGateway({ 'GET /api/me': { body: ada } })

  renderAt('/')

  expect(await screen.findByText('GitHub App')).toBeDefined()
  await waitFor(() => expect(requestTo(requests, `/api/workspaces/${ada.workspaces[0].id}/github-app`)).toBeDefined())
})

test('linking a GitHub account goes to GitHub where Sofa says', async () => {
  fakeGateway({
    'GET /api/me': { body: ada },
    'POST /api/me/github-link': { body: { authorizeUrl: 'https://github.com/login/oauth/authorize?state=s' } },
  })
  renderAt('/')

  fireEvent.click(await screen.findByRole('button', { name: 'Link your GitHub account' }))

  await waitFor(() => expect(navigation.goTo).toHaveBeenCalledWith('https://github.com/login/oauth/authorize?state=s'))
})

test('a linked GitHub account is shown instead of the link button', async () => {
  fakeGateway({ 'GET /api/me': { body: { ...ada, gitHubLogin: 'ada-gh' } } })

  renderAt('/')

  expect(await screen.findByText('Signs in with GitHub as ada-gh.')).toBeDefined()
  expect(screen.queryByRole('button', { name: 'Link your GitHub account' })).toBeNull()
})

test('signing in with GitHub keeps the authorization request to come back to', async () => {
  fakeGateway({ 'GET /account/github': { body: { available: true } } })
  renderAt('/sign-in', '?returnUrl=%2Fconnect%2Fauthorize%3Fclient_id%3Dsofa-web')

  fireEvent.click(await screen.findByRole('button', { name: 'Sign in with GitHub' }))

  expect(navigation.goTo).toHaveBeenCalledWith(
    '/account/github/sign-in?returnUrl=%2Fconnect%2Fauthorize%3Fclient_id%3Dsofa-web',
  )
})

test('no GitHub button until the GitHub App exists', async () => {
  const { requests } = fakeGateway({ 'GET /account/github': { body: { available: false } } })
  renderAt('/sign-in')

  await waitFor(() => expect(requests).not.toHaveLength(0))
  expect(screen.queryByRole('button', { name: 'Sign in with GitHub' })).toBeNull()
})

test('a GitHub sign-in Sofa refused says why', async () => {
  fakeGateway({ 'GET /account/github': { body: { available: true } } })

  renderAt('/sign-in', '?problem=No%20User%20has%20the%20GitHub%20account%20mallory.')

  expect((await screen.findByRole('alert')).textContent).toBe('No User has the GitHub account mallory.')
})

function fillInSetup(setupCode: string) {
  fillIn('Setup code', setupCode)
  fillIn('Your name', 'Ada Lovelace')
  fillIn('Email', 'ada@example.com')
  fillIn('Password', 'a long enough password')
  fillIn('Workspace', "Ada's Workspace")
  fillIn('Team', 'Engines')
}

test('setting up with the logged code creates the first User and signs them in', async () => {
  const { requests } = fakeGateway({ 'POST /account/setup': { status: 201, body: {} } })
  renderAt('/setup')

  fillInSetup('sofa_setup_logged')
  fireEvent.click(screen.getByRole('button', { name: 'Set up' }))

  await waitFor(() => expect(session.userManager.signinRedirect).toHaveBeenCalledOnce())
  expect(await requestTo(requests, '/account/setup')!.json()).toMatchObject({ setupCode: 'sofa_setup_logged', teamName: 'Engines' })
})

test('a wrong setup code is refused with the reason', async () => {
  fakeGateway({
    'POST /account/setup': { status: 403, body: { title: "That setup code is not right. Use the latest one in Identity's log." } },
  })
  renderAt('/setup')

  fillInSetup('sofa_setup_guessed')
  fireEvent.click(screen.getByRole('button', { name: 'Set up' }))

  expect((await screen.findByRole('alert')).textContent).toContain('setup code is not right')
  expect(session.userManager.signinRedirect).not.toHaveBeenCalled()
})

test('problems with fields are shown beside them', async () => {
  fakeGateway({
    'POST /account/setup': { status: 400, body: { title: 'One or more validation errors occurred.', errors: { password: ['Choose a password of at least 10 characters.'] } } },
  })
  renderAt('/setup')

  fillInSetup('sofa_setup_logged')
  fireEvent.click(screen.getByRole('button', { name: 'Set up' }))

  expect(await screen.findByText('Choose a password of at least 10 characters.')).toBeDefined()
  expect(screen.getByLabelText('Password').getAttribute('aria-invalid')).toBe('true')
})

test('coming back from Identity finishes signing in and goes to the page it was opened on', async () => {
  session.finishSigningIn.mockResolvedValue('/projects/DEMO/work-items/DEMO-4')

  renderAt('/signed-in')

  await waitFor(() => expect(navigation.replaceWith).toHaveBeenCalledWith('/projects/DEMO/work-items/DEMO-4'))
})

test('a Work Item’s address from a Report opens the Work Item’s page', async () => {
  const workspace = ada.workspaces[0].id
  const { requests } = fakeGateway({
    'GET /api/me': { body: ada },
    [`GET /api/workspaces/${workspace}/projects/DEMO/work-items/DEMO-1`]: {
      body: {
        id: 'w1',
        key: 'DEMO-1',
        title: 'Add a dark mode toggle',
        projectId: 'p1',
        requestId: 'r1',
        request: { repository: 'acme/demo', number: 12, url: 'https://github.com/acme/demo/issues/12' },
        delegatingUserId: null,
        openedAt: '2026-11-28T09:00:00Z',
        questions: [],
        state: 'Running',
        phase: 'Triage',
        track: null,
        trackChosenByAUser: false,
        waiting: null,
        runs: [],
        phaseEnds: [],
        pullRequest: null,
        doneAt: null,
      },
    },
  })

  renderAt('/projects/DEMO/work-items/DEMO-1')

  expect(await screen.findByText('Add a dark mode toggle')).toBeDefined()
  expect(screen.getByRole('heading', { name: 'DEMO-1' })).toBeDefined()
  expect(requestTo(requests, `/api/workspaces/${workspace}/projects/DEMO/work-items/DEMO-1`)).toBeDefined()
})

test('a Phase’s address opens the Phase’s page of its Project', async () => {
  const workspace = ada.workspaces[0].id
  fakeGateway({
    'GET /api/me': { body: ada },
    [`GET /api/workspaces/${workspace}/projects/DEMO`]: {
      body: {
        id: 'p1',
        key: 'DEMO',
        name: 'The demo',
        requests: { connectionId: 'c1', repository: 'acme/demo', label: 'sofa', keepsIssueState: false },
        code: { connectionId: 'c1', repositories: ['acme/demo'] },
        phases: [
          {
            name: 'Plan', instructions: 'Write the plan.', position: 2, pattern: 'Solo', castAgentId: 'a2', gate: 'Approve',
            sandbox: 'ReadOnly', panel: [], discussionRounds: null, fixRounds: null,
          },
        ],
        agents: [],
        packageHosts: [],
      },
    },
  })

  renderAt('/projects/DEMO/phases/Plan')

  expect(await screen.findByRole('form', { name: 'Plan Phase' })).toBeDefined()
  expect(screen.getByRole('heading', { name: 'Plan Phase' })).toBeDefined()
})

test('the Inbox has its own address', async () => {
  const workspace = ada.workspaces[0].id
  fakeGateway({
    'GET /api/me': { body: ada },
    [`GET /api/workspaces/${workspace}/inbox`]: { body: [] },
  })

  renderAt('/inbox')

  expect(await screen.findByText(/Nothing waits for you/)).toBeDefined()
})

test('the navigation says how much waits in the Inbox, and that the pages are live', async () => {
  const workspace = ada.workspaces[0].id
  fakeGateway({
    'GET /api/me': { body: ada },
    'GET /api/status': { body: { name: 'Sofa', environment: 'Development', time: '2026-11-27T12:00:00Z' } },
    [`GET /api/workspaces/${workspace}/inbox`]: {
      body: [
        { id: 'i1', kind: 'Question', for: 'TheUser', subjectId: 'q1', projectKey: 'DEMO', workItemKey: 'DEMO-1', title: 'DEMO-1: x', detail: '', url: '', raisedAt: '2026-11-28T09:00:00Z' },
        { id: 'i2', kind: 'Approval', for: 'TheUser', subjectId: 'r1', projectKey: 'DEMO', workItemKey: 'DEMO-2', title: 'DEMO-2: y', detail: '', url: '', raisedAt: '2026-11-28T09:00:00Z' },
      ],
    },
  })

  renderAt('/')

  const navigation = await screen.findByRole('navigation', { name: 'Sofa' })
  expect(await within(navigation).findByLabelText('2 waiting')).toBeDefined()
  expect(within(navigation).getByRole('link', { name: /Inbox/ }).getAttribute('href')).toBe('/inbox')
  expect(await within(navigation).findByText('Live')).toBeDefined()
})
