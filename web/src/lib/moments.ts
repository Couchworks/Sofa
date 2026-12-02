const moments = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' })
const days = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' })

export function momentOf(at: string) {
  return moments.format(new Date(at))
}

export function dayOf(at: string) {
  return days.format(new Date(at))
}
