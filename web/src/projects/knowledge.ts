import type { components } from '@/api/schema'

type Project = components['schemas']['ProjectDetails']

export type KnowledgeForm = { repository: string; decisionsFolder: string; glossaryFile: string }

const defaultDecisionsFolder = 'docs/adr/'
const defaultGlossaryFile = 'CONTEXT.md'

export function knowledgeFormOf(project: Project): KnowledgeForm {
  return {
    repository: project.knowledge?.repository ?? project.code.repositories[0] ?? '',
    decisionsFolder: project.knowledge?.decisionsFolder ?? defaultDecisionsFolder,
    glossaryFile: project.knowledge?.glossaryFile ?? defaultGlossaryFile,
  }
}

export function knowledgeSent(form: KnowledgeForm) {
  return {
    keeps: true,
    repository: form.repository.trim() || null,
    decisionsFolder: form.decisionsFolder.trim() || null,
    glossaryFile: form.glossaryFile.trim() || null,
  }
}
