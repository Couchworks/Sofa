import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Alert, AlertTitle } from '@/components/ui/alert'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { validationModes } from '@/workItems/words'
import { useChangingTheValidationMode } from './queries'

type Project = components['schemas']['ProjectDetails']
type ValidationMode = components['schemas']['ValidationMode']

export function ValidationModeCard({ workspaceId, project, isAdmin }: { workspaceId: string; project: Project; isAdmin: boolean }) {
  const changing = useChangingTheValidationMode()
  const mode = project.validationMode ?? 'Gated'

  return (
    <section aria-label="Validation">
      <Card>
        <CardHeader>
          <CardTitle>Validation mode</CardTitle>
          <CardDescription>
            How the Project’s finished work reaches its main branch. A Request may choose its own on its root’s page, or with a sofa:gated or sofa:autonomous
            label on its issue.
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-2">
          <label htmlFor={`validation-mode-${project.key}`} className="text-sm font-medium">
            Validation mode
          </label>
          <select
            id={`validation-mode-${project.key}`}
            className="border-input bg-background h-9 rounded-md border px-2 text-sm"
            value={mode}
            disabled={!isAdmin || changing.isPending}
            onChange={(event) =>
              changing.mutate({ params: { path: { workspaceId, key: project.key } }, body: { mode: event.target.value as ValidationMode } })
            }
          >
            {Object.entries(validationModes).map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </select>
          {changing.isError && (
            <Alert variant="destructive">
              <AlertTitle>{problemOf(changing.error, 'The Validation mode couldn’t be changed')}</AlertTitle>
            </Alert>
          )}
        </CardContent>
      </Card>
    </section>
  )
}
