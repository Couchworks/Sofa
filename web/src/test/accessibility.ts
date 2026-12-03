import axe from 'axe-core'

const notMeasurableInJsdom = { 'color-contrast': { enabled: false } }

export async function accessibilityViolationsOf(page: Element) {
  const { violations } = await axe.run(page, { rules: notMeasurableInJsdom })
  return violations.map(({ id, nodes }) => `${id}: ${nodes.map((node) => node.target.join(' ')).join(', ')}`)
}
