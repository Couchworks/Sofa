export function LabelList({ names }: { names: string[] }) {
  return (
    <ul>
      {names.map((name) => (
        <LabelItem key={name} name={name} />
      ))}
      <li>See https://docs.example.dev//labels for more.</li>
    </ul>
  )
}

/* One label, as a list item. */
function LabelItem({ name }: { name: string }) {
  return <li>{name}</li>
}
