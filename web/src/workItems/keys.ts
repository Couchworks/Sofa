export function projectKeyOf(workItemKey: string) {
  return workItemKey.slice(0, workItemKey.lastIndexOf('-'))
}
