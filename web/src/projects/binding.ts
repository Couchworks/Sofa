import type { components } from '@/api/schema'

export type Binding = {
  connectionId: string
  requestRepository: string
  label: string
  codeRepositories: string[]
  keepsIssueState: boolean
}

export const noBinding: Binding = { connectionId: '', requestRepository: '', label: 'sofa', codeRepositories: [], keepsIssueState: false }

export function bindingOf(project: components['schemas']['ProjectDetails']): Binding {
  return {
    connectionId: project.requests.connectionId,
    requestRepository: project.requests.repository,
    label: project.requests.label,
    codeRepositories: project.code.repositories,
    keepsIssueState: project.requests.keepsIssueState,
  }
}
