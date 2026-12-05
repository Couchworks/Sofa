import type { components } from '@/api/schema'
import { ChoiceMenu } from './ChoiceMenu'
import { useChoosingTheValidationMode } from './queries'
import { validationModes } from './words'

type WorkItem = components['schemas']['WorkItemDetails']
type ValidationMode = components['schemas']['ValidationMode']

const theProjects = 'the Project’s'

export function ValidationModeMenu({ workspaceId, projectKey, workItem }: { workspaceId: string; projectKey: string; workItem: WorkItem }) {
  const choosing = useChoosingTheValidationMode()
  const validation = workItem.validation
  if (!validation) return null

  const named = `${validation.mode}${validation.modeChosenForTheRequest ? '' : ', as its Project'}`
  if (workItem.state === 'Done') return <span className="text-muted-foreground">{named}</span>
  return (
    <ChoiceMenu
      named={named}
      whatItChanges="change the Validation mode"
      explanation="How its work reaches the main branch; a change applies at once, as does a sofa:gated or sofa:autonomous label on its issue."
      value={validation.modeChosenForTheRequest ? validation.mode : theProjects}
      choices={[[theProjects, 'As its Project'], ...Object.entries(validationModes)]}
      disabled={choosing.isPending}
      onChoose={(mode) =>
        choosing.mutate({
          params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } },
          body: { mode: mode === theProjects ? null : (mode as ValidationMode) },
        })
      }
    />
  )
}
