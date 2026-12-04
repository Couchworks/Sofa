export function listed(items: string[]) {
  return items.length < 2 ? items.join('') : `${items.slice(0, -1).join(', ')} and ${items[items.length - 1]}`
}

export function possessive(name: string) {
  return name.endsWith('s') ? `${name}’` : `${name}’s`
}

export function installationSettingsOf(account: string, accountType: string) {
  return accountType === 'Organization' ? `https://github.com/organizations/${account}/settings/installations` : 'https://github.com/settings/installations'
}
