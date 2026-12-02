export function problemOf(error: unknown, otherwise: string) {
  return (error as { title?: string } | null | undefined)?.title ?? otherwise
}
