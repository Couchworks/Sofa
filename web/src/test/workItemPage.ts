import { fakeGateway } from './fakeGateway'
import { renderAt } from './renderAt'
import { me } from './signedIn'
import { api, awaitingTheSpec, demoProject, project, userNames, workItemApi } from './workItems'

type Answers = Parameters<typeof fakeGateway>[0]

export function openTheWorkItem(workItem: Record<string, unknown>, { at = '/work-items/DEMO-1', ofProject = demoProject as unknown, more = {} as Answers } = {}) {
  const gateway = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: ofProject },
    [`GET ${api}/user-names`]: { body: userNames },
    [`GET ${workItemApi}`]: { body: { ...awaitingTheSpec, ...workItem } },
    ...more,
  })
  renderAt(at)
  return gateway
}
