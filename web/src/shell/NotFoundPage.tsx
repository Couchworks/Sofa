import { NotFound } from '@/components/NotFound'
import { AppShell } from './AppShell'
import { Page } from './Page'

export function NotFoundPage() {
  return (
    <AppShell>
      <Page title="Not found">
        <NotFound problem="Sofa has no page at this address." />
      </Page>
    </AppShell>
  )
}
