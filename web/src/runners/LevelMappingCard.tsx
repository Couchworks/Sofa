import { useState } from 'react'
import type { components } from '@/api/schema'
import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { Button } from '@/components/ui/button'
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from '@/components/ui/sheet'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { theModelsOwnEffort } from '@/lib/levels'
import { useLevelMapping } from './queries'
import { LevelModelForm } from './LevelModelForm'

type MappedModel = components['schemas']['MappedModel']

const nameOf = (mapped: MappedModel) => `${mapped.vendor}’s ${mapped.level}`

export function LevelMappingCard({ workspaceId, isAdmin }: { workspaceId: string; isAdmin: boolean }) {
  const mapping = useLevelMapping(workspaceId)
  const [changing, setChanging] = useState<MappedModel>()

  return (
    <section aria-label="Levels" className="flex flex-col gap-3">
      <div>
        <h2 className="font-heading text-base font-medium">Level mapping</h2>
        <p className="text-muted-foreground text-sm">
          The model and reasoning effort each Level runs on, for each vendor. A Run keeps the model it started on; a change touches only the Runs after it.
        </p>
      </div>
      {mapping.isPending && <Loading what="the Level mapping" />}
      {mapping.isError && <LoadFailed error={mapping.error} couldNot="Sofa could not read the Level mapping." onRetry={mapping.refetch} />}
      {mapping.isSuccess && (
        <div className="overflow-hidden rounded-lg border">
          <Table aria-label="Level mapping">
            <TableHeader className="bg-muted/50">
              <TableRow>
                <TableHead>Vendor</TableHead>
                <TableHead>Level</TableHead>
                <TableHead>Model</TableHead>
                <TableHead className="hidden sm:table-cell">Reasoning effort</TableHead>
                {isAdmin && <TableHead className="sr-only">Change</TableHead>}
              </TableRow>
            </TableHeader>
            <TableBody>
              {mapping.data.map((mapped) => (
                <TableRow key={nameOf(mapped)}>
                  <TableCell>{mapped.vendor}</TableCell>
                  <TableCell>{mapped.level}</TableCell>
                  <TableCell className="font-mono text-xs break-all">{mapped.model}</TableCell>
                  <TableCell className="hidden sm:table-cell">{mapped.reasoningEffort ?? <span className="text-muted-foreground">{theModelsOwnEffort}</span>}</TableCell>
                  {isAdmin && (
                    <TableCell className="text-right">
                      <Button type="button" variant="outline" size="sm" aria-label={`Change ${nameOf(mapped)}`} onClick={() => setChanging(mapped)}>
                        Change
                      </Button>
                    </TableCell>
                  )}
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}
      <Sheet open={Boolean(changing)} onOpenChange={(opened) => !opened && setChanging(undefined)}>
        <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
          {changing && (
            <>
              <SheetHeader>
                <SheetTitle>{nameOf(changing)}</SheetTitle>
                <SheetDescription>The model and reasoning effort an Agent at {changing.level} runs on when its Run takes {changing.vendor}.</SheetDescription>
              </SheetHeader>
              <div className="px-4 pb-4">
                <LevelModelForm key={nameOf(changing)} workspaceId={workspaceId} mapped={changing} name={nameOf(changing)} onSaved={() => setChanging(undefined)} />
              </div>
            </>
          )}
        </SheetContent>
      </Sheet>
    </section>
  )
}
