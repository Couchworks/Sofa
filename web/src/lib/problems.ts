export function problemOf(error: unknown, otherwise: string) {
  return (error as { title?: string } | null | undefined)?.title ?? otherwise
}

export function isNotFound(error: unknown) {
  return (error as { status?: unknown } | null | undefined)?.status === 404
}
