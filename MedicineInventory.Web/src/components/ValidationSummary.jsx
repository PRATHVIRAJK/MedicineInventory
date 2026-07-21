export default function ValidationSummary({ errors }) {
  if (!errors) return null;

  const messages = Object.values(errors).flat();
  if (messages.length === 0) return null;

  return (
    <div className="text-danger mb-3">
      <ul className="mb-0">
        {messages.map((message, index) => (
          <li key={index}>{message}</li>
        ))}
      </ul>
    </div>
  );
}
