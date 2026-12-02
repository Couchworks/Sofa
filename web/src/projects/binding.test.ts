import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { bindingOf } from './binding'

test('a Project’s binding is where its Requests come from and its code lives', () => {
  const project = {
    requests: { connectionId: 'c1', repository: 'acme/demo', label: 'sofa', keepsIssueState: true },
    code: { connectionId: 'c1', repositories: ['acme/demo', 'acme/web'] },
  } as components['schemas']['ProjectDetails']

  expect(bindingOf(project)).toEqual({
    connectionId: 'c1',
    requestRepository: 'acme/demo',
    label: 'sofa',
    codeRepositories: ['acme/demo', 'acme/web'],
    keepsIssueState: true,
  })
})
