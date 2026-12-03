import { expect, test } from 'vitest'
import { isNotFound, problemOf } from './problems'

test("a problem's title says what went wrong", () => {
  expect(problemOf({ title: 'The Workspace has no such Work Item.', status: 404 }, 'Sofa could not read it.')).toBe('The Workspace has no such Work Item.')
})

test('a problem without a title says what Sofa could not do', () => {
  expect(problemOf(new TypeError('Failed to fetch'), 'Sofa could not read it.')).toBe('Sofa could not read it.')
})

test('only a 404 is something not found', () => {
  expect(isNotFound({ status: 404 })).toBe(true)
  expect(isNotFound({ status: 403 })).toBe(false)
  expect(isNotFound(undefined)).toBe(false)
})
