export const head = '7c3e1a9b5d2f4e6a8c0b1d3f5a7c9e2b4d6f8a0c'

export const pullRequest = {
  repository: 'acme/demo',
  number: 21,
  url: 'https://github.com/acme/demo/pull/21',
  state: 'Open',
  intoDefaultBranch: true,
  baseBranch: 'main',
}

export const gated = { mode: 'Gated', modeChosenForTheRequest: false, head, standing: null, accept: null, mergeStarted: false }

export const awaitingValidation = {
  phase: 'Validate',
  state: 'AwaitsValidation',
  pullRequest,
  validation: gated,
  waiting: {
    waitId: 'w-validate',
    kind: 'Validation',
    why: 'Validate DEMO-1: its Validation guide and its Preview show what changed at 7c3e1a9. Accept it to merge it into the main branch, or file a Correction.',
    since: '2026-12-05T09:00:00Z',
  },
}
