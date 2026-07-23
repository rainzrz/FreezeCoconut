// Concatena classNames ignorando falsy. Simples, sem dependência extra.
export function cn(...parts: Array<string | false | null | undefined>): string {
  return parts.filter(Boolean).join(" ");
}
