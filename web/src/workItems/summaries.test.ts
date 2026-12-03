import { expect, test } from 'vitest'
import { summaryOf } from './summaries'

test("a Contribution's summary is its first paragraph that is no heading, as its Report's is", () => {
  expect(summaryOf('# The plan\n\n**Summary.** Three children.\n\nThen the detail.')).toBe('**Summary.** Three children.')
  expect(summaryOf('')).toBe('')
})
