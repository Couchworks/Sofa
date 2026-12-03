import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { useState } from 'react'
import { expect, test } from 'vitest'
import { choose } from '@/test/choose'
import { Dropdown } from './Dropdown'
import { Field } from './Field'

const projects = [
  { value: '', label: 'Every Project' },
  { value: 'WEB', label: 'WEB' },
  { value: 'DOTNET', label: 'DOTNET' },
]

function ProjectFilter({ problem }: { problem?: string }) {
  const [project, setProject] = useState('')
  return (
    <>
      <Field id="project" label="Project" problem={problem}>
        <Dropdown options={projects} value={project} onValueChange={setProject} />
      </Field>
      <output>{`Chosen: ${project || 'none'}`}</output>
    </>
  )
}

test('is named by its label and shows the chosen option', () => {
  render(<ProjectFilter />)

  const dropdown = screen.getByRole('combobox', { name: 'Project' })
  expect(dropdown.textContent).toContain('Every Project')
})

test('chooses an option by pointer', async () => {
  render(<ProjectFilter />)

  await choose(screen.getByLabelText('Project'), 'DOTNET')

  expect(await screen.findByText('Chosen: DOTNET')).toBeDefined()
  expect(screen.getByLabelText('Project').textContent).toContain('DOTNET')
})

test('chooses an option by keyboard', async () => {
  render(<ProjectFilter />)
  const dropdown = screen.getByLabelText('Project')

  dropdown.focus()
  fireEvent.keyDown(dropdown, { key: 'ArrowDown' })
  await waitFor(() => expect(document.activeElement?.textContent).toBe('Every Project'))
  fireEvent.keyDown(document.activeElement!, { key: 'ArrowDown' })
  fireEvent.keyDown(document.activeElement!, { key: 'ArrowDown' })
  expect(document.activeElement?.textContent).toBe('DOTNET')
  fireEvent.keyDown(document.activeElement!, { key: 'Enter' })

  expect(await screen.findByText('Chosen: DOTNET')).toBeDefined()
  await waitFor(() => expect(screen.queryByRole('listbox')).toBeNull())
})

test('carries its Field’s problem', () => {
  render(<ProjectFilter problem="Choose a Project." />)

  const dropdown = screen.getByLabelText('Project')
  expect(dropdown.getAttribute('aria-invalid')).toBe('true')
  expect(dropdown.getAttribute('aria-describedby')).toBe('project-problem')
})
