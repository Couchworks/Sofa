import installation from './installation.json' with { type: 'json' }

type Listed = { key: string; state: string; phase: string | null; delegatedBy: { userId: string } | null; projectKey?: string }

const answers = installation as Record<string, unknown>
const workItemsOfTheWorkspace = /^\/api\/workspaces\/[^/]+\/work-items$/
const runsOfTheWorkspace = /^\/api\/workspaces\/[^/]+\/runs$/
const aRun = /^\/api\/workspaces\/[^/]+\/runs\/[^/]+$/
const usageOfTheWorkspace = /^\/api\/workspaces\/[^/]+\/usage$/

type Run = { id: string; state: string; runnerId: string | null }
type Detailed = { key: string; runs: { runId: string; agentName: string | null }[] }
const notFound = { status: 404, body: { title: 'The Workspace has no such Work Item.', status: 404 } }

type FixtureFile = { file: string }

export function fixtureFileOf(body: unknown) {
  return typeof body === 'object' && body !== null && 'file' in body ? (body as FixtureFile).file : undefined
}

export function installationAnswerOf(url: URL): { status: number; body: unknown } {
  if (workItemsOfTheWorkspace.test(url.pathname)) return { status: 200, body: workItemsMatching(url) }
  if (runsOfTheWorkspace.test(url.pathname)) {
    const states = url.searchParams.getAll('state')
    const runs = (answers[url.pathname] as Run[]).filter((run) => states.length === 0 || states.includes(run.state))
    return { status: 200, body: runs.map((run) => named(run, url.pathname)) }
  }
  if (usageOfTheWorkspace.test(url.pathname)) {
    const usage = answers[`${url.pathname}?by=${url.searchParams.get('by') ?? ''}`] as Record<string, unknown> | undefined
    return usage ? { status: 200, body: { ...usage, from: url.searchParams.get('from'), to: url.searchParams.get('to') } } : notFound
  }
  if (aRun.test(url.pathname) && answers[url.pathname]) return { status: 200, body: named(answers[url.pathname] as Run, url.pathname.replace(/\/[^/]+$/, '')) }
  const body = answers[url.pathname]
  return body === undefined ? notFound : { status: 200, body }
}

function workItemsMatching(url: URL) {
  const wanted = (name: string) => url.searchParams.getAll(name)
  const workspace = url.pathname.replace(/\/work-items$/, '')
  return Object.entries(answers)
    .filter(([path]) => path.startsWith(`${workspace}/projects/`) && path.endsWith('/work-items'))
    .flatMap(([path, items]) => (items as Listed[]).map((item) => ({ ...item, projectKey: path.split('/').at(-2), waiting: null, doneAt: null })))
    .filter((item) => wanted('state').length === 0 || wanted('state').includes(item.state))
    .filter((item) => wanted('phase').length === 0 || (item.phase !== null && wanted('phase').includes(item.phase)))
    .filter((item) => wanted('project').length === 0 || wanted('project').includes(item.projectKey ?? ''))
    .filter((item) => !url.searchParams.get('delegatingUser') || item.delegatedBy?.userId === url.searchParams.get('delegatingUser'))
}

function named(run: Run, runsPath: string) {
  const workspace = runsPath.replace(/\/runs$/, '')
  const workItems = Object.entries(answers)
    .filter(([path]) => path.startsWith(`${workspace}/projects/`) && /\/work-items\/[^/]+$/.test(path))
    .map(([, workItem]) => workItem as Detailed)
  const workItem = workItems.find((item) => item.runs.some((ofIt) => ofIt.runId === run.id))
  const runners = (answers[`${workspace}/runners`] ?? []) as { id: string; name: string }[]
  return {
    run,
    workItemKey: workItem?.key ?? null,
    projectKey: workItem?.key.split('-')[0] ?? null,
    agentName: workItem?.runs.find((ofIt) => ofIt.runId === run.id)?.agentName ?? null,
    runnerName: runners.find((runner) => runner.id === run.runnerId)?.name ?? null,
  }
}
