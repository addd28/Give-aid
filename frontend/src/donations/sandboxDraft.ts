export interface SandboxDraft { amount: string; donorName: string; donorEmail: string; message: string; anonymous: boolean; intent: string; attempted: boolean; dirty: boolean }
const drafts = new Map<string, SandboxDraft>()
export function readSandboxDraft(key: string) { return drafts.get(key) }
export function saveSandboxDraft(key: string, draft: SandboxDraft) { drafts.set(key,draft) }
export function clearSandboxDrafts() { drafts.clear() }
