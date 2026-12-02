import { InboxPage } from '@/inbox/InboxPage'
import { HomePage } from '@/pages/HomePage'
import { SetupPage } from '@/pages/SetupPage'
import { SignedInPage } from '@/pages/SignedInPage'
import { SignInPage } from '@/pages/SignInPage'
import { PhasePage } from '@/projects/PhasePage'
import { ProjectPage } from '@/projects/ProjectPage'
import { ProjectsPage } from '@/projects/ProjectsPage'
import { RunnersPage } from '@/runners/RunnersPage'
import { TeamPage } from '@/team/TeamPage'
import { WorkItemPage } from '@/workItems/WorkItemPage'
import { routeOf } from '@/lib/paths'

export default function App({ location = window.location }: { location?: Pick<Location, 'pathname' | 'search'> }) {
  const route = routeOf(location)
  switch (route.page) {
    case 'setup':
      return <SetupPage />
    case 'signIn':
      return <SignInPage returnUrl={route.returnUrl} problem={route.problem} />
    case 'signedIn':
      return <SignedInPage />
    case 'inbox':
      return <InboxPage />
    case 'projects':
      return <ProjectsPage />
    case 'runners':
      return <RunnersPage />
    case 'team':
      return <TeamPage />
    case 'project':
      return <ProjectPage projectKey={route.projectKey} />
    case 'phase':
      return <PhasePage projectKey={route.projectKey} phase={route.phase} />
    case 'workItem':
      return <WorkItemPage projectKey={route.projectKey} workItemKey={route.workItemKey} />
    case 'home':
      return <HomePage />
  }
}
