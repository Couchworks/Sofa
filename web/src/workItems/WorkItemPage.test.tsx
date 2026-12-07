import { renderAt } from '@/test/renderAt'
import { act, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent, fakeGateway, renderWithQueries, sent } from '@/test/fakeGateway'
import { liveServer } from '@/test/liveServer'
import { me, workspaceId } from '@/test/signedIn'
import {
  answer,
  api,
  aChild,
  asking,
  awaitingASplitPlan,
  awaitingTheSpec,
  planning,
  outOfRounds,
  outOfFixRounds,
  reviewedProject,
  demoProject,
  project,
  question,
  runDetails,
  split,
  specRun,
  theSpec,
  userNames,
  workItemApi,
} from '@/test/workItems'
import { RunActions } from './RunActions'
import type { components } from '@/api/schema'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

function gateway(workItem: unknown, more: Parameters<typeof fakeGateway>[0] = {}) {
  return fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demoProject },
    [`GET ${api}/user-names`]: { body: userNames },
    [`GET ${workItemApi}`]: { body: workItem },
    ...more,
  })
}

test('shows the Work Item’s state, Request, delegating User, Track and each Phase with its Runs', async () => {
  gateway(awaitingTheSpec)

  renderAt('/work-items/DEMO-1')

  expect(await screen.findByText('Add a dark mode toggle')).toBeDefined()
  expect(screen.getAllByText('Waiting for approval').length).toBeGreaterThan(0)
  expect(screen.getByRole('link', { name: 'acme/demo#12' }).getAttribute('href')).toBe('https://github.com/acme/demo/issues/12')
  expect(await screen.findByText('delegated by Ada Lovelace')).toBeDefined()
  expect(screen.getByRole('button', { name: /Full Track/ })).toBeDefined()
  const phases = await screen.findAllByRole('region', { name: /Phase$/ })
  expect(phases.map((phase) => phase.getAttribute('aria-label'))).toEqual(['Triage Phase', 'Spec Phase', 'Plan Phase', 'Implement Phase'])
  expect(within(phases[1]).getAllByRole('link').map((run) => run.getAttribute('href'))).toEqual(['/runs/run-spec-1', '/runs/run-spec-2'])
  expect(within(phases[2]).getByText('No Run yet.')).toBeDefined()
})

test('a split Work Item shows what it and its children spent, and how many Runs kept no figures', async () => {
  gateway(split, {
    [`GET ${workItemApi}/figures`]: {
      body: { runs: 14, runsWithoutFigures: 2, total: { turns: 120, durationMs: 1_800_000, cost: 4.1234, atApiPrices: true, models: [{ model: 'claude-opus-5-5', input: 100, output: 50_000, cacheRead: 1_100_000, cacheWritten: 90_000 }] } },
    },
  })

  renderAt('/work-items/DEMO-1')

  expect(await screen.findByText('spent ≈ $4.12 at API prices and 1.2M tokens over 14 Runs, its children’s included, 2 with no figures')).toBeDefined()
})

test('a Work Item whose Runs kept no figures says so', async () => {
  gateway(awaitingTheSpec, { [`GET ${workItemApi}/figures`]: { body: { runs: 2, runsWithoutFigures: 2, total: null } } })

  renderAt('/work-items/DEMO-1')

  expect(await screen.findByText('2 Runs, with no figures')).toBeDefined()
})

async function stepsOfThePlan(workItem: Parameters<typeof gateway>[0]) {
  gateway(workItem)
  renderAt('/work-items/DEMO-1')
  const plan = await screen.findByRole('region', { name: 'Plan Phase' })
  return { plan, steps: within(plan).getAllByRole('list') }
}

test('a Panel’s Phase shows each step of its Pattern with its Runs, each named by its Agent', async () => {
  const { steps } = await stepsOfThePlan(planning)

  expect(steps.map((step) => step.getAttribute('aria-label'))).toEqual(['Panel', 'Synthesis'])
  expect(within(steps[0]).getAllByRole('link').map((run) => run.textContent?.split('Run of')[0])).toEqual(['Simplest Planner', 'Robust Planner', 'Experience Planner'])
  expect(within(steps[0]).getByText('Lost')).toBeDefined()
  expect(within(steps[1]).getByText('Under way')).toBeDefined()
  expect(within(steps[1]).getByRole('link').getAttribute('href')).toBe('/runs/run-synthesis')
})

test('a discussed plan shows each round’s comments and revision after the Synthesis, and that its Discussion ran out of rounds with the objections open', async () => {
  const { plan, steps } = await stepsOfThePlan(outOfRounds)

  expect(steps.map((step) => step.getAttribute('aria-label'))).toEqual([
    'Panel',
    'Synthesis',
    'Comments of round 1',
    'Revision of round 1',
    'Comments of round 2',
    'Revision of round 2',
  ])
  expect(within(steps[4]).getByText('Finished: objects')).toBeDefined()
  expect(within(plan).getByText('Its Discussion ran out of rounds; still objecting: the Experience Planner.')).toBeDefined()
})

test('a User with Write changes the Track from the page', async () => {
  const { requests } = gateway(asking, {
    [`PUT ${workItemApi}/track`]: { body: { ...asking, track: 'Small', trackChosenByAUser: true } },
  })
  renderAt('/work-items/DEMO-1')

  fireEvent.click(await screen.findByRole('button', { name: /change the Track/ }))
  fireEvent.click(await screen.findByRole('menuitemradio', { name: /^Small/ }))

  expect(await bodySent(requests, 'PUT')).toEqual({ track: 'Small' })
})

test('a done Work Item’s Track can’t be changed', async () => {
  gateway({ ...asking, state: 'Done', waiting: null, doneAt: '2026-11-28T10:00:00Z' })
  renderAt('/work-items/DEMO-1')

  expect(await screen.findByText('Full Track')).toBeDefined()
  expect(screen.queryByRole('button', { name: /change the Track/ })).toBeNull()
})

test('its Question is answered from the page, and its answers say who gave them', async () => {
  const { requests } = gateway(asking, {
    [`POST ${workItemApi}/questions/q1/answer`]: { body: awaitingTheSpec },
  })
  renderAt('/work-items/DEMO-1/questions')

  const form = await screen.findByRole('form', { name: "Answer DEMO-1's Question" })
  answer(form, 'Yes, follow it.')

  expect(await bodySent(requests, 'POST')).toEqual({ answer: 'Yes, follow it.' })
  expect(within(screen.getByRole('list', { name: 'Questions' })).getByText('Not answered yet')).toBeDefined()
})

test('an answered Question says who answered it', async () => {
  gateway(awaitingTheSpec, { [`GET ${api}/runs/run-spec-2/contribution`]: { body: { ...theSpec, attachments: [] } } })
  renderAt('/work-items/DEMO-1/questions')

  const questions = await screen.findByRole('list', { name: 'Questions' })

  expect(await within(questions).findByText(/answered by Ada Lovelace/)).toBeDefined()
})

test('a Plan left Unverified is marked as looked at', async () => {
  const unverified = {
    ...awaitingTheSpec,
    state: 'AwaitsPullRequest',
    phase: 'Implement',
    track: 'Small',
    waiting: null,
    questions: [],
    runs: [{ ...specRun, runId: 'run-plan', phase: 'Plan', endedAs: 'Finished: planned' }],
    phaseEnds: [
      { runId: 'run-plan', phase: 'Plan', outcome: 'planned', gate: 'ReviewAfterwards', standing: 'Unverified', endedAt: '2026-11-28T09:20:00Z', decidedByUserId: null, comment: null, decidedAt: null },
    ],
    pullRequest: { repository: 'acme/demo', number: 7, url: 'https://github.com/acme/demo/pull/7', state: 'Open' },
  }
  const { requests } = gateway(unverified, { [`POST ${workItemApi}/phases/Plan/approval`]: { body: unverified } })
  renderAt('/work-items/DEMO-1')

  fireEvent.click(await screen.findByRole('button', { name: 'Mark the Plan as looked at' }))

  const lookedAt = await sent(requests, 'POST')
  expect(lookedAt.headers.get('content-type')).toBe('application/json')
  expect(await lookedAt.json()).toEqual({ heldBack: [] })
  expect(screen.getByText('skipped on the Small Track')).toBeDefined()
  expect(screen.getByRole('link', { name: 'Pull request' }).getAttribute('href')).toBe('/work-items/DEMO-1/pull-request')
})

test('a Spec its Work Item went past before the Track changed to Full shows as skipped, not as waiting for a Run', async () => {
  gateway({
    ...awaitingTheSpec,
    state: 'AwaitsPullRequest',
    phase: 'Implement',
    track: 'Full',
    waiting: null,
    questions: [],
    runs: [
      { ...specRun, runId: 'run-plan', phase: 'Plan', endedAs: 'Finished: planned' },
      { ...specRun, runId: 'run-implement', phase: 'Implement', endedAs: 'Finished: implemented' },
    ],
    phaseEnds: [],
  })

  renderAt('/work-items/DEMO-1')

  const spec = await screen.findByRole('region', { name: 'Spec Phase' })
  expect(within(spec).getByText('skipped')).toBeDefined()
  expect(within(spec).queryByText('No Run yet.')).toBeNull()
})

test('the page changes as its Work Item does, over the live connection', async () => {
  let reads = 0
  gateway(undefined, {
    [`GET ${workItemApi}`]: () => {
      reads++
      return { body: reads === 1 ? asking : { ...asking, state: 'Running', waiting: null } }
    },
  })
  renderAt('/work-items/DEMO-1')
  await screen.findByRole('form', { name: "Answer DEMO-1's Question" })

  act(() => liveServer.say('workItemChanged', { projectKey: 'DEMO', workItemKey: 'DEMO-1' }))

  expect(await screen.findByText('Running')).toBeDefined()
  expect(screen.queryByRole('form', { name: "Answer DEMO-1's Question" })).toBeNull()
})

test('a Run a User stopped offers Retry, as one that failed does, and a finished one offers neither', async () => {
  const { requests } = gateway(asking, {
    [`POST ${api}/runs/run-stopped/retry`]: { body: runDetails('run-again', { state: 'Waiting', retryOf: 'run-stopped' }) },
  })
  renderWithQueries(
    <>
      <RunActions workspaceId={workspaceId} run={runDetails('run-stopped', { state: 'Stopped', why: 'Stopped by a User.' }) as components['schemas']['RunDetails']} />
      <RunActions workspaceId={workspaceId} run={runDetails('run-finished') as components['schemas']['RunDetails']} />
    </>,
  )

  fireEvent.click(screen.getByRole('button', { name: 'Retry' }))

  expect((await sent(requests, 'POST')).url).toContain('/runs/run-stopped/retry')
  expect(screen.getAllByRole('button')).toHaveLength(1)
})

test('a Question and its answer are shown as Markdown, as GitHub shows them', async () => {
  const inMarkdown = { ...question, text: 'Should it **sync** across devices, or stay on the device? Reply `device` or `sync`.' }
  gateway({ ...asking, questions: [inMarkdown] })
  renderAt('/work-items/DEMO-1/questions')

  const form = await screen.findByRole('form', { name: "Answer DEMO-1's Question" })
  const questions = screen.getByRole('list', { name: 'Questions' })

  for (const shown of [form, questions]) {
    expect(within(shown).getByText('sync', { selector: 'strong' })).toBeDefined()
    expect(within(shown).getByText('device', { selector: 'code' })).toBeDefined()
    expect(within(shown).queryByText(/\*\*sync\*\*/)).toBeNull()
  }
})

test('every Finding of its Reviews shows with its Reviewer, its place and how it was settled, and a fix round as a step of Implement', async () => {
  gateway(outOfFixRounds, { [`GET ${project}`]: { body: reviewedProject } })

  const { router } = renderAt('/work-items/DEMO-1/findings')
  const findings = await screen.findByRole('list', { name: 'Findings' })
  const each = within(findings).getAllByRole('listitem')

  expect(each).toHaveLength(4)
  expect(within(each[0]).getByText('Finding 1: The filter forgets a null tag')).toBeDefined()
  expect(within(each[0]).getByText('Round 1 · by the Correctness Reviewer · at src/list.ts, lines 12 to 18')).toBeDefined()
  expect(within(each[0]).getByText('blocking')).toBeDefined()
  expect(within(each[0]).getByText('Fix, made in fix round 1')).toBeDefined()
  expect(within(each[0]).getByText('It crashes the page.')).toBeDefined()
  expect(within(each[1]).getByRole('link', { name: 'acme/demo#40' }).getAttribute('href')).toBe('https://github.com/acme/demo/issues/40')
  expect(within(each[2]).getByText('Dismissed')).toBeDefined()
  expect(within(each[3]).getByText('Fix, still open')).toBeDefined()
  await router.navigate({ to: '/work-items/$workItemKey', params: { workItemKey: 'DEMO-1' } })
  const implement = await screen.findByRole('region', { name: 'Implement Phase' })
  expect(within(implement).getByRole('list', { name: 'Fix round 1' })).toBeDefined()
  const review = screen.getByRole('region', { name: 'Review Phase' })
  expect(within(review).getAllByRole('list').map((step) => step.getAttribute('aria-label'))).toEqual(['Panel of round 1', 'Triage of round 1'])
})

test('a Review past its fix round limit gives it one more round or leaves its fixes as follow-ups', async () => {
  const { requests } = gateway(outOfFixRounds, {
    [`GET ${project}`]: { body: reviewedProject },
    [`POST ${workItemApi}/review/one-more-round`]: { body: outOfFixRounds },
    [`POST ${workItemApi}/review/leaving-as-is`]: { body: outOfFixRounds },
  })
  renderAt('/work-items/DEMO-1')

  const waiting = await screen.findByLabelText('What it waits for')
  expect(within(waiting).getByText(outOfFixRounds.waiting.why)).toBeDefined()
  fireEvent.click(within(waiting).getByRole('button', { name: 'One more round' }))
  await waitFor(() => expect(requests.some((request) => request.url.endsWith('/review/one-more-round'))).toBe(true))
  fireEvent.click(within(waiting).getByRole('button', { name: 'Leave as is' }))
  await waitFor(() => expect(requests.some((request) => request.url.endsWith('/review/leaving-as-is'))).toBe(true))
})

test('a plan waiting at its Gate shows the children it splits the work into, each with what blocks it', async () => {
  gateway(awaitingASplitPlan, { [`GET ${api}/runs/run-synthesis/contribution`]: { body: { ...theSpec, attachments: [] } } })

  renderAt('/work-items/DEMO-1/plan')
  const plan = await screen.findByRole('region', { name: 'The plan' })
  const children = within(plan).getByRole('list', { name: 'Children of the plan' })

  expect(Array.from(children.children).map((child) => child.textContent)).toEqual([
    '1. Settings pageThe page and its route.A settings page opens from the header.',
    '2. Theme switchThe switch between light and dark.The theme switches at once.',
    '3. Font size, once 1 and 2 are doneThe choice of font size.The font size applies everywhere.',
  ])
  expect(within(plan).getByText('Approving it splits DEMO-1 into these 3 child Work Items.')).toBeDefined()
})

test('a split Work Item lists its children with their Phase, what each waits for and its pull request, and names its Integration branch', async () => {
  gateway(split)

  renderAt('/work-items/DEMO-1/children')
  const children = await screen.findByRole('table', { name: 'Children' })
  const rows = within(children).getAllByRole('row').slice(1)

  expect(screen.getAllByText('Waiting for its children').length).toBeGreaterThan(0)
  expect(rows.map((row) => within(row).getAllByRole('cell').map((cell) => cell.textContent))).toEqual([
    ['DEMO-2', 'Settings page', 'Review', 'Queued for Sofa to merge', 'acme/demo#21'],
    ['DEMO-3', 'Theme switch', 'Implement', 'Its Implement Run ended Lost.', '—'],
    ['DEMO-4', 'Font size', '—', 'Blocked by DEMO-2 and DEMO-3', '—'],
  ])
  expect(within(rows[0]).getByRole('link', { name: 'DEMO-2' }).getAttribute('href')).toBe('/work-items/DEMO-2')
  expect(screen.getByText('sofa/DEMO-1')).toBeDefined()
})

test('a child shows its root, its part of the plan and the Phases after Plan only', async () => {
  gateway(aChild, { [`GET ${project}/work-items/DEMO-4`]: { body: aChild } })

  renderAt('/work-items/DEMO-4')
  const part = await screen.findByRole('region', { name: 'Its part of DEMO-1' })

  expect(screen.getByRole('link', { name: 'child 3 of DEMO-1' }).getAttribute('href')).toBe('/work-items/DEMO-1')
  expect(within(part).getByText('The choice of font size.')).toBeDefined()
  expect(within(part).getByText('The font size applies everywhere.')).toBeDefined()
  expect(within(part).getByText('It starts once DEMO-2 and DEMO-3 are done.')).toBeDefined()
  expect((await screen.findAllByRole('region', { name: /Phase$/ })).map((phase) => phase.getAttribute('aria-label'))).toEqual(['Implement Phase'])
})

test('an Integrate Phase without a Run says the Integrator runs only when a pull request no longer merges', async () => {
  gateway(awaitingTheSpec, {
    [`GET ${project}`]: {
      body: {
        ...reviewedProject,
        phases: [
          ...reviewedProject.phases,
          { name: 'Integrate', instructions: '', position: 5, pattern: 'Solo', castAgentId: 'a3', gate: 'Auto', sandbox: 'IntegrationBranch' },
        ],
      },
    },
  })

  renderAt('/work-items/DEMO-1')
  const integrate = await screen.findByRole('region', { name: 'Integrate Phase' })

  expect(within(integrate).getByText('No Run: the Integrator runs only when a pull request no longer merges.')).toBeDefined()
})

test('a Work Item shows a tab only for what it has, and its spec once, in its own tab, not beside its Gate', async () => {
  gateway(awaitingTheSpec, { [`GET ${api}/runs/run-spec-2/contribution`]: { body: { ...theSpec, attachments: [] } } })
  const { router } = renderAt('/work-items/DEMO-1')

  const sections = await screen.findByRole('navigation', { name: 'Sections' })
  expect(within(sections).getAllByRole('link').map((tab) => tab.textContent)).toEqual(['Overview', 'Spec', 'Questions1'])
  const waiting = screen.getByRole('region', { name: 'What it waits for' })
  expect(within(waiting).queryByRole('heading', { name: 'The spec' })).toBeNull()

  fireEvent.click(within(waiting).getByRole('link', { name: 'Read the spec in full' }))

  await waitFor(() => expect(router.state.location.pathname).toBe('/work-items/DEMO-1/spec'))
  expect(await screen.findAllByRole('heading', { name: 'The spec' })).toHaveLength(1)
})

test('a section a Work Item has no such of says so', async () => {
  gateway(awaitingTheSpec)

  renderAt('/work-items/DEMO-1/transcripts')

  expect(await screen.findByText('DEMO-1 has no such section.')).toBeDefined()
})

test("a Gate on the Work Item's page is approved at once, or sent back once a comment is opened and written", async () => {
  const { requests } = gateway(awaitingTheSpec, { [`POST ${workItemApi}/phases/Spec/sending-back`]: { body: awaitingTheSpec } })
  renderAt('/work-items/DEMO-1')
  const waiting = await screen.findByRole('region', { name: 'What it waits for' })
  expect(within(waiting).queryByLabelText('Or send it back, saying what to change')).toBeNull()

  fireEvent.click(within(waiting).getByRole('button', { name: 'Send back…' }))
  fireEvent.change(within(waiting).getByLabelText('Or send it back, saying what to change'), { target: { value: 'Say how it syncs.' } })
  fireEvent.click(within(waiting).getByRole('button', { name: 'Send back' }))

  expect(await bodySent(requests, 'POST')).toEqual({ comment: 'Say how it syncs.' })
})
