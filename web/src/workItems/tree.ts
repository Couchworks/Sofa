export function treeOf<Item extends { key: string; rootKey?: string | null }>(items: Item[]) {
  const listed = new Set(items.map((item) => item.key))
  const childrenOf = (key: string) => items.filter((item) => item.rootKey === key)
  return items
    .filter((item) => !item.rootKey || !listed.has(item.rootKey))
    .map((item) => ({ ...item, children: childrenOf(item.key).map((child) => ({ ...child, children: [] })) }))
}
