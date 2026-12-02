import { expect, test } from 'vitest'
import { together } from './words'

test('names are put together as a sentence lists them', () => {
  expect(together([])).toBe('')
  expect(together(['DEMO-2'])).toBe('DEMO-2')
  expect(together(['DEMO-2', 'DEMO-3'])).toBe('DEMO-2 and DEMO-3')
  expect(together(['DEMO-2', 'DEMO-3', 'DEMO-4'])).toBe('DEMO-2, DEMO-3 and DEMO-4')
})
