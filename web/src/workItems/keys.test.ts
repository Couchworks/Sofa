import { expect, test } from 'vitest'
import { projectKeyOf } from './keys'

test("a Work Item's key starts with its Project's", () => {
  expect(projectKeyOf('WEB-7')).toBe('WEB')
  expect(projectKeyOf('DOTNET2-112')).toBe('DOTNET2')
})
