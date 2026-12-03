import { createAppRouter } from '@/shell/router'

export function PageReadingTheRouteTree() {
  return <p>{Object.keys(createAppRouter().routesById).length}</p>
}
