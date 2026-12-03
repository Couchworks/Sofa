import { toast } from 'sonner'

export function confirming<Args extends unknown[]>(confirmation: string, then?: (...args: Args) => unknown) {
  return (...args: Args) => {
    void then?.(...args)
    toast.success(confirmation)
  }
}
