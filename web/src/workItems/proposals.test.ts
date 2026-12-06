import { expect, test } from 'vitest'
import { aProposal, decision, savedFilter } from '@/test/proposals'
import { editOf, fieldsOf, heldBackOf, onTheGateOf, outcomeOf, sectionsOf, stateOf } from './proposals'

const aTerm = aProposal('t1', { decision: null, term: { ...savedFilter, redefines: 'Filter' } })

test('a decision shows its sections and what it supersedes; a Term its definition, words to avoid, section and what it redefines', () => {
  expect(sectionsOf(aProposal('d1', { decision: { ...decision('Saved filters live in the browser’s storage'), supersedes: 4 } })).map(({ label }) => label)).toEqual([
    'Context',
    'Decision',
    'Considered options',
    'Consequences',
    'Supersedes',
  ])
  expect(sectionsOf(aTerm)).toEqual([
    { label: 'Definition', text: 'A Filter a User named to pick again.' },
    { label: 'Words to avoid', text: 'bookmark, preset' },
    { label: 'Section of the glossary', text: 'Language' },
    { label: 'Redefines', text: 'Filter' },
  ])
  expect(sectionsOf(aProposal('d2')).map(({ label }) => label)).not.toContain('Supersedes')
})

test('the Gate lists the proposals of the plan it waits on and any still waiting there, and holds back those unticked and those edited', () => {
  const ticked = aProposal('a', { waitsAtTheGate: true })
  const unticked = aProposal('b', { waitsAtTheGate: true })
  const edited = aProposal('c', { state: 'Accepted', edited: true })
  const ofTheSpec = aProposal('d', { runId: 'run-spec-2' })
  const ofTheSynthesisBeforeAnAgreedRevision = aProposal('e', { runId: 'run-synthesis-1', waitsAtTheGate: true })
  const onTheGate = onTheGateOf([ticked, unticked, edited, ofTheSpec, ofTheSynthesisBeforeAnAgreedRevision], 'run-synthesis')

  expect(onTheGate.map(({ id }) => id)).toEqual(['a', 'b', 'c', 'e'])
  expect(heldBackOf(onTheGate, ['b'])).toEqual(['b', 'c'])
  expect(heldBackOf([ticked], [])).toEqual([])
})

test('an edit sends the whole decision or Term, trimmed, keeping what it supersedes or redefines', () => {
  const superseding = aProposal('d1', { decision: { ...decision('Old title'), supersedes: 3 } })
  expect(editOf(superseding, { ...fieldsOf(superseding), title: ' New title ' })).toEqual({
    decision: { ...decision('Old title'), title: 'New title', supersedes: 3 },
    term: null,
  })
  expect(editOf(aTerm, { ...fieldsOf(aTerm), avoid: 'bookmark,  preset , ' })).toEqual({
    decision: null,
    term: { ...savedFilter, redefines: 'Filter' },
  })
})

test('a proposal decided says what became of it', () => {
  expect(stateOf(aProposal('a', { state: 'Accepted', edited: true }))).toBe('Accepted, edited')
  expect(stateOf(aProposal('a', { edited: true }))).toBe('Proposed')
  expect(outcomeOf(aProposal('a', { state: 'Rejected', reason: 'Not now.' }))).toBe('It was rejected: Not now.')
  expect(outcomeOf(aProposal('a', { state: 'Accepted', edited: true }))).toBe('It was accepted, edited, and is Published once its pull request merges.')
  expect(outcomeOf(aProposal('a', { state: 'Published' }))).toBe('It was accepted and Published.')
})
