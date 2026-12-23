import { InjuryKind, type Player } from '@/types'

/** Each injury as the manager is told it. Mirrors `Simulation/InjuryRules.cs`. */
export const INJURY_LABELS: Record<InjuryKind, string> = {
  [InjuryKind.None]: 'Zədə',
  [InjuryKind.Knock]: 'Zərbə',
  [InjuryKind.Muscle]: 'Əzələ zədəsi',
  [InjuryKind.Ligament]: 'Bağ zədəsi',
  [InjuryKind.Fracture]: 'Sınıq',
}

/** "Əzələ zədəsi · 3 həftə": spells are counted in weeks, whatever is played in them. */
export function injuryText(player: Pick<Player, 'injury' | 'matchesInjured'>): string {
  return `${INJURY_LABELS[player.injury ?? InjuryKind.None]} · ${player.matchesInjured} həftə`
}
