import { useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { Textarea } from '@/components/Textarea'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { Markdown } from './Markdown'
import { useAnswering } from './queries'

type Answer = { answer: string }

type Props = { workspaceId: string; projectKey: string; workItem: WorkItem; wait: Wait }

type WorkItem = components['schemas']['WorkItemDetails']

type Wait = components['schemas']['WaitDetails']

export function AnswerTheQuestion({ workspaceId, projectKey, workItem, wait }: Props) {
  const form = useForm<Answer>({ defaultValues: { answer: '' } })
  const answer = useWatch({ control: form.control, name: 'answer' })
  const answering = useAnswering()
  const question = workItem.questions.find((asked) => asked.id === wait.waitId)
  const answerTheQuestion = form.handleSubmit((values) =>
    answering.mutate({
      params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key, questionId: wait.waitId } },
      body: { answer: values.answer.trim() },
    }),
  )

  return (
    <form aria-label={`Answer ${workItem.key}'s Question`} className="flex flex-col gap-2" onSubmit={answerTheQuestion}>
      <Markdown>{question?.text ?? wait.why}</Markdown>
      <Field id={`answer-${wait.waitId}`} label="Your answer" className="contents">
        <Textarea {...form.register('answer')} />
      </Field>
      <p className="text-muted-foreground text-xs">A new {question?.phase ?? ''} Run reads it. Answering here also settles the Question on the issue.</p>
      <div>
        <Button type="submit" disabled={answer.trim().length === 0 || answering.isPending}>
          Answer
        </Button>
      </div>
      {answering.isError && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(answering.error, 'The answer couldn’t be given.')}
        </p>
      )}
    </form>
  )
}
