import { createRootRoute, createRoute, redirect } from '@tanstack/react-router'
import { AdminGitHubPage } from '@/admin/AdminGitHubPage'
import { AdminUsersPage } from '@/admin/AdminUsersPage'
import { SetupPage } from '@/auth/SetupPage'
import { SignedInPage } from '@/auth/SignedInPage'
import { ProjectsPage } from '@/projects/ProjectsPage'
import { RunnersPage } from '@/runners/RunnersPage'
import { TeamPage } from '@/team/TeamPage'
import { AppShell } from './AppShell'
import { HomePage } from './HomePage'
import { InboxItemRoute } from './InboxItemRoute'
import { InboxRoute } from './InboxRoute'
import { NotFoundPage } from './NotFoundPage'
import { PhaseRoute } from './PhaseRoute'
import { ProjectRoute } from './ProjectRoute'
import { ProjectSettingsRoute } from './ProjectSettingsRoute'
import { Root } from './Root'
import { SignInRoute } from './SignInRoute'
import { WorkItemRoute } from './WorkItemRoute'
import { WorkItemTabRoute } from './WorkItemTabRoute'
import { RunRoute } from './RunRoute'
import { RunsRoute } from './RunsRoute'
import { UsageRoute } from './UsageRoute'
import { usageSearchOf } from '@/usage/usageSearch'
import { runListSearchOf } from '@/workItems/runListSearch'
import { WorkItemsRoute } from './WorkItemsRoute'
import { listSearchOf } from '@/workItems/listSearch'

const rootRoute = createRootRoute({ component: Root, notFoundComponent: NotFoundPage })

const setupRoute = createRoute({ getParentRoute: () => rootRoute, path: '/setup', component: SetupPage })

const signInRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/sign-in',
  validateSearch: (search: Record<string, unknown>) => ({
    returnUrl: typeof search.returnUrl === 'string' ? search.returnUrl : undefined,
    problem: typeof search.problem === 'string' ? search.problem : undefined,
  }),
  component: SignInRoute,
})

const signedInRoute = createRoute({ getParentRoute: () => rootRoute, path: '/signed-in', component: SignedInPage })

const shellRoute = createRoute({ getParentRoute: () => rootRoute, id: 'shell', component: AppShell })

const homeRoute = createRoute({ getParentRoute: () => shellRoute, path: '/', component: HomePage })

const projectSearchOf = (search: Record<string, unknown>): { project?: string } => ({ project: typeof search.project === 'string' && search.project ? search.project : undefined })

const inboxRoute = createRoute({ getParentRoute: () => shellRoute, path: '/inbox', validateSearch: projectSearchOf, component: InboxRoute })

const inboxItemRoute = createRoute({ getParentRoute: () => shellRoute, path: '/inbox/$itemId', validateSearch: projectSearchOf, component: InboxItemRoute })

const workItemsRoute = createRoute({ getParentRoute: () => shellRoute, path: '/work-items', validateSearch: listSearchOf, component: WorkItemsRoute })

const workItemRoute = createRoute({
  getParentRoute: () => shellRoute,
  path: '/work-items/$workItemKey',
  component: WorkItemRoute,
})

const workItemTabRoute = createRoute({ getParentRoute: () => shellRoute, path: '/work-items/$workItemKey/$tab', component: WorkItemTabRoute })

const runsRoute = createRoute({ getParentRoute: () => shellRoute, path: '/runs', validateSearch: runListSearchOf, component: RunsRoute })

const runRoute = createRoute({ getParentRoute: () => shellRoute, path: '/runs/$runId', component: RunRoute })

const usageRoute = createRoute({ getParentRoute: () => shellRoute, path: '/usage', validateSearch: usageSearchOf, component: UsageRoute })

const projectsRoute = createRoute({ getParentRoute: () => shellRoute, path: '/projects', component: ProjectsPage })

const projectRoute = createRoute({
  getParentRoute: () => shellRoute,
  path: '/projects/$projectKey',
  validateSearch: listSearchOf,
  component: ProjectRoute,
})

const projectSettingsRoute = createRoute({
  getParentRoute: () => shellRoute,
  path: '/projects/$projectKey/settings',
  component: ProjectSettingsRoute,
})

const phaseRoute = createRoute({
  getParentRoute: () => shellRoute,
  path: '/projects/$projectKey/settings/phases/$phase',
  component: PhaseRoute,
})

const runnersRoute = createRoute({ getParentRoute: () => shellRoute, path: '/runners', component: RunnersPage })

const teamsRoute = createRoute({ getParentRoute: () => shellRoute, path: '/admin/teams', component: TeamPage })

const gitHubRoute = createRoute({ getParentRoute: () => shellRoute, path: '/admin/github', component: AdminGitHubPage })

const usersRoute = createRoute({ getParentRoute: () => shellRoute, path: '/admin/users', component: AdminUsersPage })

const adminRoute = createRoute({
  getParentRoute: () => shellRoute,
  path: '/admin',
  beforeLoad: () => {
    throw redirect({ to: '/admin/users', replace: true })
  },
})

const oldWorkItemRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/projects/$projectKey/work-items/$workItemKey',
  beforeLoad: ({ params }) => {
    throw redirect({ to: '/work-items/$workItemKey', params: { workItemKey: params.workItemKey }, replace: true })
  },
})

const oldPhaseRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/projects/$projectKey/phases/$phase',
  beforeLoad: ({ params }) => {
    throw redirect({ to: '/projects/$projectKey/settings/phases/$phase', params, replace: true })
  },
})

const oldTeamRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/team',
  beforeLoad: () => {
    throw redirect({ to: '/admin/teams', replace: true })
  },
})

export const routeTree = rootRoute.addChildren([
  setupRoute,
  signInRoute,
  signedInRoute,
  oldWorkItemRoute,
  oldPhaseRoute,
  oldTeamRoute,
  shellRoute.addChildren([homeRoute, inboxRoute, inboxItemRoute, workItemsRoute, workItemRoute, workItemTabRoute, runsRoute, runRoute, usageRoute, projectsRoute, projectRoute, projectSettingsRoute, phaseRoute, runnersRoute, teamsRoute, gitHubRoute, usersRoute, adminRoute]),
])
