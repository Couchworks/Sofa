import { useState } from 'react'
import { useForm } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { problemOf } from '@/lib/problems'
import { Alert, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { useChangingThePreviewEnvironment } from './queries'

type Project = components['schemas']['ProjectDetails']

export function PreviewEnvironmentCard({ workspaceId, project, isAdmin }: { workspaceId: string; project: Project; isAdmin: boolean }) {
  const [editing, setEditing] = useState(false)
  const form = useForm<{ environment: string }>({ defaultValues: { environment: '' } })
  const environment = useChangingThePreviewEnvironment()
  const named = project.previewEnvironment
  const save = form.handleSubmit((values) =>
    environment.mutate(
      { params: { path: { workspaceId, key: project.key } }, body: { environment: values.environment.trim() || null } },
      { onSuccess: () => setEditing(false) },
    ),
  )

  return (
    <section aria-label="Previews">
      <Card>
        <CardHeader>
          <CardTitle>Previews</CardTitle>
          <CardDescription>
            Sofa learns where a branch’s Preview is from the GitHub deployments of its head commit to this environment. Leave it empty for a Project without
            Previews.
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-2">
          {editing ? (
            <Field id={`preview-environment-${project.key}`} label="GitHub environment" {...form.register('environment')} />
          ) : named ? (
            <p className="text-sm">
              Deployments to <Badge variant="outline">{named}</Badge>
            </p>
          ) : (
            <p className="text-muted-foreground text-sm">No Previews: the Project names no environment.</p>
          )}
          {environment.isError && (
            <Alert variant="destructive">
              <AlertTitle>{problemOf(environment.error, 'The Preview environment couldn’t be changed')}</AlertTitle>
            </Alert>
          )}
        </CardContent>
        {isAdmin && (
          <CardFooter className="mt-4 gap-2">
            {editing ? (
              <>
                <Button disabled={environment.isPending} onClick={() => void save()}>
                  Save the Preview environment
                </Button>
                <Button variant="outline" onClick={() => setEditing(false)}>
                  Cancel
                </Button>
              </>
            ) : (
              <Button
                variant="outline"
                onClick={() => {
                  form.reset({ environment: named ?? '' })
                  setEditing(true)
                }}
              >
                Change the Preview environment
              </Button>
            )}
          </CardFooter>
        )}
      </Card>
    </section>
  )
}
