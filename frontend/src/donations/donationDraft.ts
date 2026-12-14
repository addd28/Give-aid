export type DonationTarget = { kind: 'programme' | 'cause'; id: number; name: string }
export type DonationDraft = {
  source: string; target: DonationTarget | null; kind: DonationTarget['kind']; amount: string;
  donorName: string; donorEmail: string; message: string; isAnonymous: boolean;
  dirty: boolean; intent: string; attempted: boolean;
}
// One tab, memory only. Never persist contact details or payment card fields.
let saved: { owner: string; draft: DonationDraft } | null = null
export function readDonationDraft(owner: string) { return saved?.owner === owner ? saved.draft : null }
export function saveDonationDraft(owner: string, draft: DonationDraft) { saved = { owner, draft } }
export function clearDonationDraft() { saved = null }
