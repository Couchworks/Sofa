import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { isAFixStillOpen, issueOf, placeOf, settlementOf, whoRaised } from './findings'

type Finding = components['schemas']['FindingDetails']

const finding = (fields: Partial<Finding>) =>
  ({ round: 1, reviewerName: 'Security Reviewer', file: null, fromLine: null, toLine: null, settledAs: null, fixRound: null, ...fields }) as Finding

test('a Finding’s place is its file, with its line or lines when known', () => {
  expect(placeOf(finding({}))).toBeNull()
  expect(placeOf(finding({ file: 'src/a.ts' }))).toBe('src/a.ts')
  expect(placeOf(finding({ file: 'src/a.ts', fromLine: 12 }))).toBe('src/a.ts, line 12')
  expect(placeOf(finding({ file: 'src/a.ts', fromLine: '12', toLine: '12' }))).toBe('src/a.ts, line 12')
  expect(placeOf(finding({ file: 'src/a.ts', fromLine: 12, toLine: 20 }))).toBe('src/a.ts, lines 12 to 20')
})

test('who raised a Finding names its round, its Reviewer and its place', () => {
  expect(whoRaised(finding({ file: 'src/a.ts', fromLine: 3 }))).toBe('Round 1 · by the Security Reviewer · at src/a.ts, line 3')
  expect(whoRaised(finding({ round: '2', reviewerName: null }))).toBe('Round 2 · by the Reviewer')
})

test('a Finding’s settlement says whether its fix was made, and in which round', () => {
  expect(settlementOf(finding({}))).toBe('Not settled yet')
  expect(settlementOf(finding({ settledAs: 'Fix' }))).toBe('Fix, still open')
  expect(settlementOf(finding({ settledAs: 'Fix', fixRound: 1 }))).toBe('Fix, made in fix round 1')
  expect(settlementOf(finding({ settledAs: 'FollowUp' }))).toBe('Follow-up')
  expect(settlementOf(finding({ settledAs: 'Dismiss' }))).toBe('Dismissed')
})

test('only a fix not made yet is still open', () => {
  expect(isAFixStillOpen(finding({ settledAs: 'Fix' }))).toBe(true)
  expect(isAFixStillOpen(finding({ settledAs: 'Fix', fixRound: 1 }))).toBe(false)
  expect(isAFixStillOpen(finding({ settledAs: 'Dismiss' }))).toBe(false)
})

test('a follow-up on GitHub is named as its issue, any other address as itself', () => {
  expect(issueOf('https://github.com/acme/demo/issues/31')).toBe('acme/demo#31')
  expect(issueOf('https://example.com/follow-up')).toBe('https://example.com/follow-up')
})
