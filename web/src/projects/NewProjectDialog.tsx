import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { NewProjectForm } from './NewProjectForm'

export function NewProjectDialog({ workspaceId, open, onOpenChange }: { workspaceId: string; open: boolean; onOpenChange: (open: boolean) => void }) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[90svh] overflow-y-auto sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>New Project</DialogTitle>
          <DialogDescription>
            Its key names its Work Items, such as DEMO-1, and never changes. It starts with milestone 1&apos;s Flow and its Triager, Lead and Builder.
          </DialogDescription>
        </DialogHeader>
        <NewProjectForm workspaceId={workspaceId} onCreated={() => onOpenChange(false)} />
      </DialogContent>
    </Dialog>
  )
}
