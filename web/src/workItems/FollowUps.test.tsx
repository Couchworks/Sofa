import { screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { openTheWorkItem } from '@/test/workItemPage'
import { reviewedFindings, reviewedProject } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const renameTheHelper = { key: 'DEMO-5', title: 'Rename the helper', state: 'Running', phase: 'Implement', followsUpKey: 'DEMO-1', finding: 2 }
const tidyTheTests = { key: 'DEMO-6', title: 'Tidy the tests', state: 'Done', phase: 'Validate', followsUpKey: 'DEMO-3', finding: 1 }

test('a root lists the follow-ups of its Request, each a Work Item with its standing and the Finding it follows up', async () => {
  openTheWorkItem({ state: 'Done', phase: 'Validate', followUps: [renameTheHelper, tidyTheTests] })

  const followUps = await screen.findByRole('region', { name: 'Follow-ups of its Request' })
  const each = within(followUps).getAllByRole('listitem')
  expect(each.map((item) => within(item).getByRole('link', { name: /DEMO-\d/ }).textContent)).toEqual(['DEMO-5', 'DEMO-6'])
  expect(within(each[0]).getByText('Running in Implement')).toBeDefined()
  expect(within(each[0]).getByText('Finding 2 of DEMO-1')).toBeDefined()
  expect(within(each[1]).getByText('Merged')).toBeDefined()
  expect(screen.getByText(/The Request is done once every one of its roots is/)).toBeDefined()
})

test('a follow-up names the Finding it follows up and, while Blocked, waits for that work to merge', async () => {
  openTheWorkItem({ key: 'DEMO-5', title: 'Rename the helper', state: 'Blocked', phase: 'Plan', followsUp: { key: 'DEMO-1', finding: 2, title: 'Rename the helper' }, followUps: [] })

  const followsUp = await screen.findByRole('region', { name: 'Follows up DEMO-1' })
  expect(within(followsUp).getByRole('link', { name: 'Finding 2 of DEMO-1' }).getAttribute('href')).toBe('/work-items/DEMO-1/findings')
  expect(within(followsUp).getByText(/It waits for DEMO-1 to reach the main branch before its Implement starts from it/)).toBeDefined()
})

test('a Finding made a follow-up under Autonomous links to its Work Item', async () => {
  const [fix, rename, dismissed] = reviewedFindings
  openTheWorkItem(
    { findings: [fix, { ...rename, followUpUrl: null, followUpKey: 'DEMO-5' }, dismissed] },
    { at: '/work-items/DEMO-1/findings', ofProject: reviewedProject },
  )

  const findings = await screen.findByRole('list', { name: 'Findings' })
  expect(within(findings).getByRole('link', { name: 'DEMO-5' }).getAttribute('href')).toBe('/work-items/DEMO-5')
})
