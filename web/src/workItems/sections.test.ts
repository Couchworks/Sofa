import { expect, test } from 'vitest'
import * as fixtures from '@/test/workItems'
import { lastEndOf, sectionOf, sectionsOf } from './sections'

type WorkItem = Parameters<typeof sectionsOf>[0]

const asking = fixtures.asking as never as WorkItem
const awaitingASplitPlan = fixtures.awaitingASplitPlan as never as WorkItem
const outOfFixRounds = fixtures.outOfFixRounds as never as WorkItem
const split = fixtures.split as never as WorkItem

const labels = (workItem: WorkItem) => sectionsOf(workItem).map(({ label }) => label)

test('a Work Item shows only the sections it has something in', () => {
  expect(labels(asking)).toEqual(['Overview', 'Questions'])
  expect(labels(awaitingASplitPlan)).toContain('Plan')
  expect(labels(split)).toContain('Children')
  expect(labels(outOfFixRounds)).toContain('Findings')
})

test('a section counts what it holds', () => {
  expect(sectionsOf(asking).find(({ section }) => section === 'questions')?.count).toBe(1)
})

test("a Phase's document is the Contribution of its last end, after any sending back", () => {
  expect(lastEndOf(awaitingASplitPlan, 'Plan')?.runId).toBe(awaitingASplitPlan.phaseEnds.filter((end) => end.phase === 'Plan').at(-1)?.runId)
  expect(lastEndOf(asking, 'Plan')).toBeUndefined()
})

test("an address's tab is read as a section, an unknown one as none", () => {
  expect(sectionOf(undefined)).toBe('overview')
  expect(sectionOf('findings')).toBe('findings')
  expect(sectionOf('transcripts')).toBeUndefined()
})
