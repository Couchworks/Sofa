const moments = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' })
const days = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' })

export function momentOf(at: string) {
  return moments.format(new Date(at))
}

export function dayOf(at: string) {
  return days.format(new Date(at))
}

const ago = new Intl.RelativeTimeFormat(undefined, { numeric: 'auto' })

export function sinceOf(at: string, now = Date.now()) {
  const minutes = Math.round((now - Date.parse(at)) / 60_000)
  if (minutes < 60) return ago.format(-minutes, 'minute')
  if (minutes < 60 * 24) return ago.format(-Math.round(minutes / 60), 'hour')
  return ago.format(-Math.round(minutes / 60 / 24), 'day')
}
