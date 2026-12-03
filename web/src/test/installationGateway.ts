import installation from '../../fixtures/installation.json'
import { fakeGateway } from './fakeGateway'

export const installationWorkspaceId = '0195e7a0-0000-7000-8000-0000000000aa'

const notFound = { status: 404, body: { title: 'The Workspace has no such Work Item.', status: 404 } }

export function installationGateway() {
  const answers = Object.fromEntries(Object.entries(installation).map(([path, body]) => [`GET ${path}`, { body }]))
  return fakeGateway({ ...answers, [`GET /api/workspaces/${installationWorkspaceId}/projects/WEB/work-items/WEB-999`]: notFound })
}
