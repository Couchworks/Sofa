import { readFileSync, readdirSync } from 'node:fs'
import { join, relative } from 'node:path'
import ts from 'typescript'

type Oxlint = { ignorePatterns: string[] }

const webClient = join(import.meta.dirname, '..')
const generated = (JSON.parse(readFileSync(join(webClient, '.oxlintrc.json'), 'utf8')) as Oxlint).ignorePatterns.map((pattern) =>
  pattern.replace(/\/\*\*$/, '/'),
)

function isGenerated(path: string) {
  const fromWebClient = relative(webClient, path)
  return generated.some((pattern) => (pattern.endsWith('/') ? fromWebClient.startsWith(pattern) : fromWebClient === pattern))
}

function filesUnder(folder: string): string[] {
  return readdirSync(folder, { withFileTypes: true, recursive: true })
    .filter((entry) => entry.isFile() && /\.tsx?$/.test(entry.name))
    .map((entry) => join(entry.parentPath, entry.name))
    .filter((path) => !isGenerated(path))
    .sort()
}

function tokensOf(node: ts.Node, source: ts.SourceFile): ts.Node[] {
  const children = node.getChildren(source)
  return children.length === 0 ? [node] : children.flatMap((child) => tokensOf(child, source))
}

function commentLinesIn(path: string) {
  const text = readFileSync(path, 'utf8')
  const source = ts.createSourceFile(path, text, ts.ScriptTarget.Latest, true, path.endsWith('.tsx') ? ts.ScriptKind.TSX : ts.ScriptKind.TS)
  const starts = new Set<number>()
  for (const token of tokensOf(source, source)) {
    if (token.kind === ts.SyntaxKind.JsxText) continue
    for (const comment of ts.getLeadingCommentRanges(text, token.pos) ?? []) starts.add(comment.pos)
  }
  return [...starts].sort((a, b) => a - b).map((start) => source.getLineAndCharacterOfPosition(start).line + 1)
}

const findings = process.argv
  .slice(2)
  .flatMap(filesUnder)
  .flatMap((path) =>
    commentLinesIn(path).map((line) => {
      const shown = relative(process.cwd(), path)
      return `::error file=${shown},line=${line}::${shown}:${line} holds a comment: say the why in a name instead`
    }),
  )

for (const finding of findings) console.log(finding)
process.exitCode = findings.length > 0 ? 1 : 0
