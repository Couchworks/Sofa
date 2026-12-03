import installation from './installation.json' with { type: 'json' }

type Listed = { key: string; state: string; phase: string | null; delegatedBy: { userId: string } | null; projectKey?: string }

const answers = installation as Record<string, unknown>
const workItemsOfTheWorkspace = /^\/api\/workspaces\/[^/]+\/work-items$/
const notFound = { status: 404, body: { title: 'The Workspace has no such Work Item.', status: 404 } }

export function installationAnswerOf(url: URL): { status: number; body: unknown } {
  if (workItemsOfTheWorkspace.test(url.pathname)) return { status: 200, body: workItemsMatching(url) }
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
