import { Controller, useFormContext, useWatch } from 'react-hook-form'
import { useConnections, useRepositories } from '@/admin/queries'
import { Field } from '@/components/Field'
import { Dropdown } from '@/components/Dropdown'
import type { Binding } from './binding'

export type BindingForm = { binding: Binding }

export function BindingFields({ workspaceId }: { workspaceId: string }) {
  const { control, register, setValue } = useFormContext<BindingForm>()
  const connectionId = useWatch({ control, name: 'binding.connectionId' })
  const connections = useConnections(workspaceId)
  const repositories = useRepositories(workspaceId, connectionId)
  const reached = repositories.data ?? []

  return (
    <div className="flex flex-col gap-4">
      <Controller
        control={control}
        name="binding.connectionId"
        render={({ field }) => (
          <Field
            id="binding-connection"
            label="Connection"
            className="flex flex-col gap-2"
            hint={
              connections.data?.length === 0 && (
                <p className="text-muted-foreground text-xs">Install the GitHub App on the home page to add a Connection.</p>
              )
            }
          >
            <Dropdown
              options={[
                { value: '', label: 'Choose a Connection…' },
                ...(connections.data ?? []).map((connection) => ({ value: connection.id, label: `${connection.system} ${connection.account}` })),
              ]}
              value={field.value}
              onValueChange={(chosen) => {
                field.onChange(chosen)
                setValue('binding.requestRepository', '')
                setValue('binding.codeRepositories', [])
              }}
            />
          </Field>
        )}
      />
      {repositories.isError && (
        <p role="alert" className="text-destructive text-sm">
          The Connection couldn&apos;t say which Repositories it reaches.
        </p>
      )}
      {connectionId !== '' && (
        <>
          <Controller
            control={control}
            name="binding.requestRepository"
            render={({ field }) => (
              <Field id="binding-request-repository" label="Requests come from issues in" className="flex flex-col gap-2">
                <Dropdown
                  options={[{ value: '', label: 'Choose a Repository…' }, ...reached.map((repository) => ({ value: repository.fullName, label: repository.fullName }))]}
                  value={field.value}
                  onValueChange={field.onChange}
                />
              </Field>
            )}
          />
          <Field id="binding-label" label="Labelled" className="flex flex-col gap-2" {...register('binding.label')} />
          <Controller
            control={control}
            name="binding.codeRepositories"
            render={({ field }) => (
              <fieldset className="flex flex-col gap-2">
                <legend className="mb-2 text-sm font-medium">Code lives in</legend>
                {reached.map((repository) => (
                  <label key={repository.fullName} className="flex items-center gap-2 text-sm">
                    <input
                      type="checkbox"
                      checked={field.value.includes(repository.fullName)}
                      onChange={(event) =>
                        field.onChange(
                          event.target.checked
                            ? [...field.value, repository.fullName]
                            : field.value.filter((name) => name !== repository.fullName),
                        )
                      }
                    />
                    {repository.fullName}
                  </label>
                ))}
              </fieldset>
            )}
          />
          <label className="flex items-start gap-2 text-sm">
            <input type="checkbox" className="mt-1" {...register('binding.keepsIssueState')} />
            <span>
              Keep the issue&apos;s state
              <span className="text-muted-foreground block text-xs">
                Label it with its Phase, such as <code>sofa: spec</code>, and close it once its work reaches the main branch.
              </span>
            </span>
          </label>
        </>
      )}
    </div>
  )
}
