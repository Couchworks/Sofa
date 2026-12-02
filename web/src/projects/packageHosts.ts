export function hostsOf(oneALine: string) {
  return oneALine
    .split('\n')
    .map((host) => host.trim())
    .filter((host) => host !== '')
}
