// Reserved addresses are seed/test configuration, not working contact channels.
export function publicContactEmail(value?: string | null): string | null {
  const email = value?.trim()
  if (!email || /@(?:[^@]+\.)?invalid$|@(?:[^@]+\.)?example$|@example\.(?:com|net|org)$/i.test(email)) return null
  return email
}
