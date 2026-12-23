/** A rating as the manager sees it: "≈78" while it is only his estimate. */
export function shownRating(player: { overall: number; isEstimate?: boolean }): string {
  return player.isEstimate ? `≈${player.overall}` : String(player.overall)
}

/** Shown under an estimated rating, so nobody mistakes it for a scout's report. */
export const ESTIMATE_NOTE = 'Təxmini reytinq: skaut göndərilməyib'
