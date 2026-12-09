import { mkdirSync } from 'node:fs'
import { join } from 'node:path'
import { AxeBuilder } from '@axe-core/playwright'
import { chromium, type Page } from 'playwright'
import { preview } from 'vite'
import { fixtureFileOf, installationAnswerOf } from '../fixtures/installationAnswers.ts'
import routes from '../fixtures/routes.json' with { type: 'json' }

const looks = [
  { name: 'light', viewport: { width: 1440, height: 900 }, colorScheme: 'light' },
  { name: 'dark', viewport: { width: 1440, height: 900 }, colorScheme: 'dark' },
  { name: 'phone', viewport: { width: 390, height: 844 }, colorScheme: 'light' },
] as const

type Opener = { role: 'button' | 'combobox' | 'option'; name: string }
type Route = { name: string; path: string; heading: string; opens?: Opener | Opener[] }

const wcag = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']
const out = join(import.meta.dirname, 'out')
const attachments = join(import.meta.dirname, '..', 'fixtures', 'attachments')
mkdirSync(out, { recursive: true })

const server = await preview({ preview: { port: 4179, strictPort: true } })
const origin = 'http://localhost:4179'
const browser = await chromium.launch()
const problems: string[] = []

for (const look of looks) {
  const context = await browser.newContext({ viewport: look.viewport, colorScheme: look.colorScheme, reducedMotion: 'reduce' })
  await context.addInitScript(signedInAs, origin)
  await context.route('**/api/**', async (route) => {
    const { status, body } = installationAnswerOf(new URL(route.request().url()))
    const file = fixtureFileOf(body)
    await (file ? route.fulfill({ status, path: join(attachments, file) }) : route.fulfill({ status, json: body }))
  })
  const page = await context.newPage()
  for (const { name, path, heading, opens } of routes as Route[]) {
    await page.goto(origin + path)
    await page.getByRole('heading', { level: 1, name: heading }).waitFor()
    await page.waitForFunction(() => !document.querySelector('[data-slot=skeleton]'))
    for (const step of opens ? [opens].flat() : []) await open(page, step)
    const height = opens ? look.viewport.height : await page.evaluate(() => document.documentElement.scrollHeight)
    await page.setViewportSize({ width: look.viewport.width, height: Math.max(height, look.viewport.height) })
    await page.screenshot({ path: join(out, `${name}-${look.name}.png`), timeout: 120_000 })
    await page.setViewportSize(look.viewport)
    console.log(`${name}-${look.name}`)
    if (look.name === 'phone') continue
    const { violations } = await new AxeBuilder({ page }).withTags(wcag).analyze()
    for (const violation of violations) problems.push(`${path} (${look.name}): ${violation.id}, ${violation.nodes.map((node) => node.target.join(' ')).join(', ')}`)
    if (look.name === 'light' && !opens) problems.push(...(await keyboardProblemsOf(page, path)))
  }
  await context.close()
}

await browser.close()
await new Promise((closed) => server.httpServer.close(closed))

console.log(`Screenshots of ${routes.length} pages in ${looks.length} looks are in ${out}.`)
if (problems.length > 0) {
  console.error(problems.join('\n'))
  process.exit(1)
}

async function open(page: Page, { role, name }: Opener) {
  const opener = page.getByRole(role, { name, exact: true })
  if (role === 'button' && !(await opener.isVisible())) await page.getByRole('button', { name: 'Show or hide the navigation' }).click()
  await opener.click()
  const opened = page.locator('[role=dialog], [role=listbox]').filter({ visible: true }).last()
  await opened.waitFor()
  await opened.evaluate((element) => new Promise<void>((shown) => {
    const isOpaque = () => getComputedStyle(element).opacity === '1' && document.getAnimations().every((animation) => animation.playState === 'finished')
    const check = () => (isOpaque() ? shown() : requestAnimationFrame(check))
    check()
  }))
}

function signedInAs(address: string) {
  const user = { access_token: 'screenshots', token_type: 'Bearer', scope: 'openid', profile: { sub: 'screenshots' }, expires_at: 4102444800 }
  sessionStorage.setItem(`oidc.user:${address}:sofa-web`, JSON.stringify(user))
}

async function keyboardProblemsOf(page: Page, path: string) {
  await page.evaluate(() => (document.activeElement as HTMLElement | null)?.blur())
  const actions = await page.evaluate(() =>
    [...document.querySelectorAll<HTMLElement>('a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), summary, [tabindex="0"]')]
      .filter((element) => element.checkVisibility() && element.tabIndex >= 0 && !element.matches(':disabled, [data-disabled]'))
      .map((element) => element.outerHTML.slice(0, 120)),
  )
  const reached = new Set<string>()
  const unmarked: string[] = []
  for (let press = 0; press < actions.length + 5; press++) {
    await page.keyboard.press('Tab')
    const focused = await page.evaluate(() => {
      const element = document.activeElement as HTMLElement | null
      if (!element || element === document.body) return null
      const style = getComputedStyle(element)
      const marked = (style.outlineStyle !== 'none' && style.outlineWidth !== '0px') || style.boxShadow !== 'none'
      return { html: element.outerHTML.slice(0, 120), marked }
    })
    if (!focused) continue
    reached.add(focused.html)
    if (!focused.marked) unmarked.push(focused.html)
  }
  return [
    ...actions.filter((action) => !reached.has(action)).map((action) => `${path}: never reached by Tab: ${action}`),
    ...[...new Set(unmarked)].map((html) => `${path}: no visible focus: ${html}`),
  ]
}
