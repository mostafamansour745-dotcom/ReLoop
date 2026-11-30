interface ExternalProblemLinkProps {
  url: string | null;
}

export function ExternalProblemLink({ url }: ExternalProblemLinkProps) {
  if (!url) {
    return null;
  }

  return (
    <a href={url} target="_blank" rel="noopener noreferrer" className="problem-link">
      Open Problem ↗
    </a>
  );
}
