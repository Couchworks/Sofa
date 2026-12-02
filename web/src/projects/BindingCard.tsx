import { useState } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Alert, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { bindingOf } from './binding'
import { type BindingForm, BindingFields } from './BindingFields'
import { useChangingTheBinding } from './queries'

type Project = components['schemas']['ProjectDetails']

export function BindingCard({ workspaceId, project, isAdmin }: { workspaceId: string; project: Project; isAdmin: boolean }) {
  const [editing, setEditing] = useState(false)
  const form = useForm<BindingForm>({ defaultValues: { binding: bindingOf(project) } })
  const binding = useChangingTheBinding()
  const startEditing = () => {
    form.reset({ binding: bindingOf(project) })
    setEditing(true)
  }
  const save = form.handleSubmit((values) =>
    binding.mutate({ params: { path: { workspaceId, key: project.key } }, body: values.binding }, { onSuccess: () => setEditing(false) }),
  )

  return (
    <Card>
      <CardHeader>
        <CardTitle>Providers</CardTitle>
        <CardDescription>Where its Requests come from and where its code lives.</CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-4">
        {editing ? (
          <FormProvider {...form}>
            <BindingFields workspaceId={workspaceId} />
          </FormProvider>
        ) : (
          <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1 text-sm">
            <dt className="text-muted-foreground">Requests</dt>
            <dd>
              issues in {project.requests.repository} labelled <Badge variant="outline">{project.requests.label}</Badge>
            </dd>
            <dt className="text-muted-foreground">Code</dt>
            <dd>{project.code.repositories.join(', ')}</dd>
            <dt className="text-muted-foreground">Issue state</dt>
            <dd>{project.requests.keepsIssueState ? 'kept: labelled with its Phase, closed once merged' : 'left alone'}</dd>
          </dl>
        )}
        {binding.isError && (
          <Alert variant="destructive">
            <AlertTitle>{problemOf(binding.error, 'The binding couldn’t be changed')}</AlertTitle>
          </Alert>
        )}
      </CardContent>
      {isAdmin && (
        <CardFooter className="mt-4 gap-2">
          {editing ? (
            <>
              <Button disabled={binding.isPending} onClick={() => void save()}>
                Save binding
              </Button>
              <Button variant="outline" onClick={() => setEditing(false)}>
                Cancel
              </Button>
            </>
          ) : (
            <Button variant="outline" onClick={startEditing}>
              Change binding
            </Button>
          )}
        </CardFooter>
      )}
    </Card>
  )
}
