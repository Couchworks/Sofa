import { FormProvider, useForm } from 'react-hook-form'
import { problemOf } from '@/lib/problems'
import { Field } from '@/components/Field'
import { Alert, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { DialogFooter } from '@/components/ui/dialog'
import { noBinding } from './binding'
import { type BindingForm, BindingFields } from './BindingFields'
import { useCreatingAProject } from './queries'

type NewProject = BindingForm & { key: string; name: string }

export function NewProjectForm({ workspaceId, onCreated }: { workspaceId: string; onCreated: () => void }) {
  const form = useForm<NewProject>({ defaultValues: { key: '', name: '', binding: noBinding } })
  const creating = useCreatingAProject()
  const create = form.handleSubmit(({ key, name, binding }) =>
    creating.mutate({ params: { path: { workspaceId } }, body: { key: key.trim(), name: name.trim(), binding } }, { onSuccess: onCreated }),
  )

  return (
    <FormProvider {...form}>
      <form onSubmit={create} className="flex flex-col gap-4">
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
        <DialogFooter>
          <Button type="submit" disabled={creating.isPending}>
            Create
          </Button>
        </DialogFooter>
      </form>
    </FormProvider>
  )
}
