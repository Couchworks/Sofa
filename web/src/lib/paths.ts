export const homePath = '/'
export const inboxPath = '/inbox'
export const projectsPath = '/projects'
export const runnersPath = '/runners'
export const teamPath = '/team'
export const setupPath = '/setup'
export const signInPath = '/sign-in'
export const signedInPath = '/signed-in'

const projectsPrefix = `${projectsPath}/`
const phasesSegment = '/phases/'
const workItemsSegment = '/work-items/'

export function projectPath(projectKey: string) {
  return `${projectsPrefix}${encodeURIComponent(projectKey)}`
}

export function phasePath(projectKey: string, phase: string) {
  return `${projectPath(projectKey)}${phasesSegment}${encodeURIComponent(phase)}`
}

export function workItemPath(projectKey: string, workItemKey: string) {
  return `${projectPath(projectKey)}${workItemsSegment}${encodeURIComponent(workItemKey)}`
}

export type Route =
  | { page: 'home' }
  | { page: 'inbox' }
  | { page: 'projects' }
  | { page: 'runners' }
  | { page: 'team' }
  | { page: 'setup' }
  | { page: 'signIn'; returnUrl: string | null; problem: string | null }
  | { page: 'signedIn' }
  | { page: 'project'; projectKey: string }
  | { page: 'phase'; projectKey: string; phase: string }
  | { page: 'workItem'; projectKey: string; workItemKey: string }

const fixedRoutes: Record<string, Route> = {
  [inboxPath]: { page: 'inbox' },
  [projectsPath]: { page: 'projects' },
  [runnersPath]: { page: 'runners' },
  [teamPath]: { page: 'team' },
  [setupPath]: { page: 'setup' },
  [signedInPath]: { page: 'signedIn' },
}

export function routeOf({ pathname, search }: Pick<Location, 'pathname' | 'search'>): Route {
  if (pathname === signInPath) {
    const query = new URLSearchParams(search)
    return { page: 'signIn', returnUrl: query.get('returnUrl'), problem: query.get('problem') }
  }
  if (pathname.startsWith(projectsPrefix)) return projectRouteOf(pathname.slice(projectsPrefix.length))
  return fixedRoutes[pathname] ?? { page: 'home' }
}

function projectRouteOf(rest: string): Route {
  const [projectPart, workItemKey] = rest.split(workItemsSegment)
  const [projectKey, phase] = projectPart.split(phasesSegment)
  if (workItemKey) return { page: 'workItem', projectKey: decodeURIComponent(projectPart), workItemKey: decodeURIComponent(workItemKey) }
  if (phase) return { page: 'phase', projectKey: decodeURIComponent(projectKey), phase: decodeURIComponent(phase) }
  return { page: 'project', projectKey: decodeURIComponent(projectPart) }
}
