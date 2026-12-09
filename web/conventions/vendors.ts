import { readFileSync, readdirSync } from 'node:fs'
import { join, relative } from 'node:path'

const aVendorOrModelFamily = /\b(anthropic|openai|claude|opus|sonnet|haiku|gpt|codex)\b/i
const whereVendorsAreNamed = [/^api\//, /^test\//, /^runners\//, /^workItems\/[Rr]un[^/]*\.tsx?$/, /\.test\.tsx?$/]

function filesUnder(folder: string) {
  return readdirSync(folder, { withFileTypes: true, recursive: true })
    .filter((entry) => entry.isFile() && /\.tsx?$/.test(entry.name))
    .map((entry) => join(entry.parentPath, entry.name))
    .filter((path) => !whereVendorsAreNamed.some((place) => place.test(relative(folder, path))))
    .sort()
}

function findingsIn(path: string) {
  const shown = relative(process.cwd(), path)
  return readFileSync(path, 'utf8')
    .split('\n')
    .flatMap((text, index) => {
      const named = aVendorOrModelFamily.exec(text)?.[0]
      return named
        ? [`::error file=${shown},line=${index + 1}::${shown}:${index + 1} names ${named}: say the Level, and leave vendors and models to the Runner, mapping and Run components`]
        : []
    })
}

const findings = process.argv.slice(2).flatMap(filesUnder).flatMap(findingsIn)

for (const finding of findings) console.log(finding)
process.exitCode = findings.length > 0 ? 1 : 0
