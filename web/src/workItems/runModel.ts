import type { components } from '@/api/schema'

type RunDetails = components['schemas']['RunDetails']

export function modelAndVendorOf({ vendor, model }: Pick<RunDetails, 'vendor' | 'model'>) {
  return `${model ?? 'its model'} from ${vendor ?? 'its vendor'}`
}

export const agentOfEachVendor: Record<NonNullable<RunDetails['vendor']>, string> = { Anthropic: 'Claude Code', OpenAI: 'Codex' }
