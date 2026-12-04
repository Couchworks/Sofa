import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { installationSettingsOf, listed, possessive } from './words'

export function MissingGrants({ account, accountType, missing }: { account: string; accountType: string; missing: string[] }) {
  return (
    <Alert variant="destructive">
      <AlertTitle>The installation hasn’t granted {listed(missing)}.</AlertTitle>
      <AlertDescription>
        <p>
          Sofa’s GitHub App asks for them, and without them Sofa learns no Previews. Add any the App lacks in its settings on GitHub, then the account’s owner
          accepts them in{' '}
          <a className="underline underline-offset-4" href={installationSettingsOf(account, accountType)}>
            {possessive(account)} installation settings
          </a>
          .
        </p>
      </AlertDescription>
    </Alert>
  )
}
