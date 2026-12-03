import { expect, test } from 'vitest'
import { documentTitleOf } from './documentTitle'

test("a page's title names the page and Sofa", () => {
  expect(documentTitleOf('WEB-7', 0)).toBe('WEB-7 · Sofa')
})

test('what waits in the Inbox leads the title', () => {
  expect(documentTitleOf('WEB-7', 4)).toBe('(4) WEB-7 · Sofa')
})
