import { Controller, useForm } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Dropdown } from '@/components/Dropdown'
import { Field } from '@/components/Field'
import { Problem } from '@/components/Problem'
import { Button } from '@/components/ui/button'
import { reasoningEfforts, theModelsOwnEffort } from '@/lib/levels'
import { useMappingALevel } from './queries'

type MappedModel = components['schemas']['MappedModel']
type ReasoningEffort = NonNullable<components['schemas']['ReasoningEffort']>

const itsOwn = ''

const effortOptions = [{ value: itsOwn, label: theModelsOwnEffort }, ...reasoningEfforts.map((effort) => ({ value: effort, label: effort }))]

type LevelModel = { model: string; reasoningEffort: ReasoningEffort | typeof itsOwn }

export function LevelModelForm({ workspaceId, mapped, name, onSaved }: { workspaceId: string; mapped: MappedModel; name: string; onSaved: () => void }) {
  const form = useForm<LevelModel>({ defaultValues: { model: mapped.model, reasoningEffort: mapped.reasoningEffort ?? itsOwn } })
  const mapping = useMappingALevel()
  const id = `mapping-${mapped.vendor}-${mapped.level}`
  const save = form.handleSubmit(({ model, reasoningEffort }) =>
    mapping.mutate(
      {
        params: { path: { workspaceId, vendor: mapped.vendor, level: mapped.level } },
        body: { model: model.trim(), reasoningEffort: reasoningEffort === itsOwn ? null : reasoningEffort },
      },
      { onSuccess: onSaved },
    ),
  )

  return (
    <form aria-label={name} onSubmit={save} className="flex flex-col gap-3">
      <Field id={`${id}-model`} label="Model" className="flex flex-col gap-1" autoComplete="off" spellCheck={false} {...form.register('model')} />
      <Controller
        control={form.control}
        name="reasoningEffort"
        render={({ field }) => (
          <Field id={`${id}-effort`} label="Reasoning effort" className="flex flex-col gap-1">
            <Dropdown options={effortOptions} value={field.value} onValueChange={field.onChange} />
          </Field>
        )}
      />
      {mapping.isError && <Problem error={mapping.error} fallback="The mapping couldn’t be changed." />}
      <Button type="submit" variant="outline" className="self-start" disabled={mapping.isPending}>
        Save {name}
      </Button>
    </form>
  )
}
