import { ArrowDown, ArrowUp } from 'lucide-react'
import type { components } from '@/api/schema'
import { Problem } from '@/components/Problem'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { vendorsIn } from '@/lib/levels'
import { useChangingTheVendorOrder } from './queries'

type Project = components['schemas']['ProjectDetails']
type Vendor = NonNullable<components['schemas']['Vendor']>

function moved(order: Vendor[], from: number, to: number) {
  const reordered = [...order]
  const [vendor] = reordered.splice(from, 1)
  reordered.splice(to, 0, vendor)
  return reordered
}

export function VendorOrderCard({ workspaceId, project, isAdmin }: { workspaceId: string; project: Project; isAdmin: boolean }) {
  const changing = useChangingTheVendorOrder()
  const order = vendorsIn(project.vendorOrder)
  const move = (from: number, to: number) => changing.mutate({ params: { path: { workspaceId, key: project.key } }, body: { order: moved(order, from, to) } })

  return (
    <section aria-label="Vendors">
      <Card>
        <CardHeader>
          <CardTitle>Vendor order</CardTitle>
          <CardDescription>
            An Agent pinned to no vendor runs on the first vendor here whose Runner its Request’s delegating User may spend, and waits for that one when it is busy.
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-2">
          <ol aria-label="Vendor order" className="flex flex-col gap-1.5">
            {order.map((vendor, place) => (
              <li key={vendor} className="flex min-h-9 items-center gap-2 rounded-md border px-3 py-1 text-sm">
                <span className="text-muted-foreground tabular-nums">{place + 1}.</span>
                <span className="flex-1 font-medium">{vendor}</span>
                {isAdmin && (
                  <>
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-sm"
                      aria-label={`Move ${vendor} up`}
                      disabled={place === 0 || changing.isPending}
                      onClick={() => move(place, place - 1)}
                    >
                      <ArrowUp />
                    </Button>
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-sm"
                      aria-label={`Move ${vendor} down`}
                      disabled={place === order.length - 1 || changing.isPending}
                      onClick={() => move(place, place + 1)}
                    >
                      <ArrowDown />
                    </Button>
                  </>
                )}
              </li>
            ))}
          </ol>
          {changing.isError && <Problem error={changing.error} fallback="The vendor order couldn’t be changed." />}
        </CardContent>
      </Card>
    </section>
  )
}
