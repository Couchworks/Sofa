import { type Query, useQueryClient } from '@tanstack/react-query'

export type QueryPredicate = (query: Query) => boolean

export const workspaceApi = '/api/workspaces/{workspaceId}'

export function pathOf(query: Query) {
  return typeof query.queryKey[1] === 'string' ? query.queryKey[1] : ''
}

export function pathParametersOf(query: Query): Record<string, string> {
  return (query.queryKey[2] as { params?: { path?: Record<string, string> } } | undefined)?.params?.path ?? {}
}

export function eitherOf(...predicates: QueryPredicate[]): QueryPredicate {
  return (query) => predicates.some((predicate) => predicate(query))
}

export function useInvalidation() {
  const queries = useQueryClient()
  return (predicate: QueryPredicate) => void queries.invalidateQueries({ predicate })
}
