import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, relative, resolve } from 'node:path'
import { runJscpd } from 'jscpd'
import ts from 'typescript'

type Place = { name: string; start: number; end: number }
type Clone = { firstFile: Place; secondFile: Place; tokens: number }

const fewestTokens = '50'
const languages = 'csharp,typescript,tsx'
const generated = '**/Migrations/**,**/bin/**,**/obj/**,**/node_modules/**,**/components/ui/**,**/schema.d.ts'

function clonesIn(folders: string[]): Clone[] {
  const report = mkdtempSync(join(tmpdir(), 'sofa-clones-'))
  try {
    const run = runJscpd(
      ['--min-tokens', fewestTokens, '--format', languages, '--ignore', generated, '--reporters', 'json', '--output', report, '--absolute', '--silent', ...folders],
      { encoding: 'utf8' },
    )
    if (run.status !== 0) throw new Error(`jscpd failed: ${run.stderr}`)
    return (JSON.parse(readFileSync(join(report, 'jscpd-report.json'), 'utf8')) as { duplicates: Clone[] }).duplicates
  } finally {
    rmSync(report, { recursive: true, force: true })
  }
}

function lastLineOfTheImports(path: string) {
  const text = readFileSync(path, 'utf8')
  if (path.endsWith('.cs')) {
    const lines = text.split('\n')
    const header = lines.findIndex((line) => line.trim() !== '' && !/^(global )?using .*;$/.test(line.trim()))
    return header === -1 ? lines.length : header
  }

  const source = ts.createSourceFile(path, text, ts.ScriptTarget.Latest, true)
  const imports = source.statements.filter(ts.isImportDeclaration)
  return imports.length === 0 ? 0 : source.getLineAndCharacterOfPosition(imports.at(-1)!.end).line + 1
}

const onlyImports = (clone: Clone) =>
  clone.firstFile.end <= lastLineOfTheImports(clone.firstFile.name) && clone.secondFile.end <= lastLineOfTheImports(clone.secondFile.name)

const projects = process.argv.slice(2).map((folder) => resolve(folder))
const projectOf = (path: string) => projects.find((project) => resolve(path).startsWith(project + '/'))
const shown = (place: Place) => `${relative(process.cwd(), place.name)}:${place.start}-${place.end}`
const annotation = (level: string, clone: Clone, said: string) =>
  `::${level} file=${relative(process.cwd(), clone.firstFile.name)},line=${clone.firstFile.start}::${shown(clone.firstFile)} ${said} ${shown(clone.secondFile)} (${clone.tokens} tokens)`

const within = projects.flatMap((project) => clonesIn([project]).filter((clone) => !onlyImports(clone)).map((clone) => annotation('error', clone, 'repeats')))
const across = clonesIn(projects)
  .filter((clone) => !onlyImports(clone))
  .filter((clone) => projectOf(clone.firstFile.name) !== projectOf(clone.secondFile.name))
  .map((clone) => annotation('notice', clone, 'looks like, in another project,'))

for (const finding of [...within.sort(), ...across.sort()]) console.log(finding)
process.exitCode = within.length > 0 ? 1 : 0
