import { spawnSync } from 'node:child_process'
import { createRequire } from 'node:module'
import { expect, test } from 'vitest'

type Violation = { rule: { name: string }; from: string; to: string }

const config = createRequire(import.meta.url)('../.dependency-cruiser.cjs') as { forbidden: { name: string }[] }

const cruised = spawnSync('node_modules/.bin/depcruise', ['test/planted', '--config', '.dependency-cruiser.cjs', '--output-type', 'json'], {
  encoding: 'utf8',
})
const planted = (JSON.parse(cruised.stdout) as { summary: { violations: Violation[] } }).summary.violations.map(({ rule, from, to }) => ({
  rule: rule.name,
  from,
  to,
}))

test('each rule of lint:deps reports exactly its planted violation', () => {
  expect(planted).toEqual(
    expect.arrayContaining([
      { rule: 'only-query-modules-reach-the-api-client', from: 'test/planted/projects/PageReadingTheApiClient.tsx', to: 'src/api/client.ts' },
      {
        rule: 'a-feature-reaches-only-the-public-modules-of-another',
        from: 'test/planted/inbox/InboxReadingAnotherFeaturesInternals.tsx',
        to: 'src/workItems/children.ts',
      },
      { rule: 'only-the-entry-reaches-the-route-tree', from: 'test/planted/runners/PageReadingTheRouteTree.tsx', to: 'src/shell/router.ts' },
      { rule: 'components-reach-no-feature', from: 'test/planted/components/CardReadingAFeature.tsx', to: 'src/projects/words.ts' },
    ]),
  )
  expect(planted).toHaveLength(4)
})

test('every rule of lint:deps has a planted violation', () => {
  expect(new Set(planted.map(({ rule }) => rule))).toEqual(new Set(config.forbidden.map(({ name }) => name)))
})
