export function summaryOf(markdown: string) {
  return markdown.split(/\n\s*\n/).find((paragraph) => paragraph.trim() && !paragraph.trim().startsWith('#'))?.trim() ?? ''
}
