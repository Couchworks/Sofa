import { fireEvent, screen } from '@testing-library/react'

export async function choose(dropdown: HTMLElement, option: string) {
  fireEvent.click(dropdown)
  const chosen = await screen.findByRole('option', { name: option })
  fireEvent.pointerDown(chosen, { pointerType: 'mouse' })
  fireEvent.mouseDown(chosen)
  fireEvent.pointerUp(chosen, { pointerType: 'mouse' })
  fireEvent.mouseUp(chosen)
  fireEvent.click(chosen)
}

export function chosenIn(dropdown: HTMLElement) {
  return dropdown.querySelector('[data-slot=select-value]')?.textContent
}

export async function optionsOf(dropdown: HTMLElement) {
  fireEvent.click(dropdown)
  const listbox = await screen.findByRole('listbox')
  const options = Array.from(listbox.querySelectorAll('[role=option]')).map((option) => option.textContent)
  fireEvent.keyDown(listbox, { key: 'Escape' })
  return options
}
