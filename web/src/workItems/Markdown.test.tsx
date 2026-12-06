import { render } from '@testing-library/react'
import { expect, test } from 'vitest'
import { Markdown } from './Markdown'

test('a code block too wide for its column is reached by the keyboard, to scroll it', () => {
  const { container } = render(<Markdown>{'```ts\nexport const DEFAULT_VIEW = { sort: "added", show: "all", search: "" };\n```'}</Markdown>)

  expect(container.querySelector('pre')?.tabIndex).toBe(0)
})
