import { FormProvider, useForm } from 'react-hook-form'
import { problemOf } from '@/lib/problems'
import { Field } from '@/components/Field'
import { Alert, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { noBinding } from './binding'
import { type BindingForm, BindingFields } from './BindingFields'
import { useCreatingAProject } from './queries'

type NewProject = BindingForm & { key: string; name: string }

export function NewProjectCard({ workspaceId }: { workspaceId: string }) {
  const form = useForm<NewProject>({ defaultValues: { key: '', name: '', binding: noBinding } })
  const creating = useCreatingAProject()
  const create = form.handleSubmit(({ key, name, binding }) =>
    creating.mutate({ params: { path: { workspaceId } }, body: { key: key.trim(), name: name.trim(), binding } }),
  )

  return (
    <Card>
      <CardHeader>
        <CardTitle>New Project</CardTitle>
        <CardDescription>
          Its key names its Work Items, such as DEMO-1, and never changes. It starts with milestone 1&apos;s Flow and its
          Triager, Lead and Builder.
        </CardDescription>
      </CardHeader>
      <FormProvider {...form}>
        <form onSubmit={create}>
          <CardContent className="flex flex-col gap-4">
            <Field
              id="project-key"
              label="Key"
              className="flex flex-col gap-2"
              placeholder="DEMO"
              {...form.register('key', { onChange: (event) => form.setValue('key', event.target.value.toUpperCase()) })}
            />
            <Field id="project-name" label="Name" className="flex flex-col gap-2" {...form.register('name')} />
            <BindingFields workspaceId={workspaceId} />
            {creating.isError && (
              <Alert variant="destructive">
                <AlertTitle>{problemOf(creating.error, 'The Project couldn’t be created')}</AlertTitle>
              </Alert>
            )}
          </CardContent>
          <CardFooter className="mt-4">
            <Button type="submit" disabled={creating.isPending}>
              Create
            </Button>
          </CardFooter>
        </form>
      </FormProvider>
    </Card>
  )
}
