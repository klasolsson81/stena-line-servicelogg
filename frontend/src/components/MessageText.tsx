export interface Message {
  title: string;
  detail?: string;
}

export function MessageText({ message }: { message: Message }) {
  return (
    <p>
      <strong className="block">{message.title}</strong> {message.detail}
    </p>
  );
}
