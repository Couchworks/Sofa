export function AgentLevel({ level }: { level: string }) {
  return <span>{level === 'Hard' ? 'Opus' : level}</span>
}
