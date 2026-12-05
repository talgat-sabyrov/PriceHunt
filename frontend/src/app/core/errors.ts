// SignalR wraps hub errors in a long prefix, the actual message comes after "HubException: "
export function readableError(err: unknown): string {
  const message = err instanceof Error ? err.message : String(err ?? 'Unknown error');
  const marker = 'HubException: ';
  const idx = message.indexOf(marker);
  if (idx >= 0) return message.substring(idx + marker.length);
  if (message.includes('Failed to fetch') || message.includes('Failed to complete negotiation')) {
    return 'Can\'t reach the server. Is the backend running?';
  }
  return message;
}
