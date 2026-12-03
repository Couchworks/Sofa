import { expect, test } from 'vitest'
import { treeOf } from './tree'

test("a split root's children are listed under it, in the order they came", () => {
  const tree = treeOf([{ key: 'WEB-11' }, { key: 'WEB-10', rootKey: 'WEB-7' }, { key: 'WEB-8', rootKey: 'WEB-7' }, { key: 'WEB-7' }])

  expect(tree.map((item) => [item.key, item.children.map((child) => child.key)])).toEqual([
    ['WEB-11', []],
    ['WEB-7', ['WEB-10', 'WEB-8']],
  ])
})

test('a child whose root the filters left out stands on its own', () => {
  expect(treeOf([{ key: 'WEB-8', rootKey: 'WEB-7' }]).map((item) => item.key)).toEqual(['WEB-8'])
})
