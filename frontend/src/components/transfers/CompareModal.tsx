import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'

import { seasonApi } from '@/api/endpoints'
import { Modal } from '@/components/ui/Modal'
import { money } from '@/lib/money'
import { ESTIMATE_NOTE, shownRating } from '@/lib/scouting'
import { Position, ROLE_LABELS, type MarketPlayer, type Player } from '@/types'

type Row = { label: string; theirs: number; ours: number; text?: [string, string]; lowerIsBetter?: boolean }

const OUTFIELD: [keyof Player & keyof MarketPlayer, string][] = [
  ['pace', 'Sürət'],
  ['shooting', 'Zərbə'],
  ['passing', 'Ötürmə'],
  ['dribbling', 'Driblinq'],
  ['defending', 'Müdafiə'],
  ['physical', 'Fizika'],
]

/**
 * A player on the market beside one of the manager's own in the same
 * position: is he an upgrade, and at what wage. The manager's best player in
 * that role is picked first, since he is the one a signing would replace.
 */
export function CompareModal({
  seasonId,
  target,
  onClose,
}: {
  seasonId: string
  target: MarketPlayer | null
  onClose: () => void
}) {
  const season = useQuery({ queryKey: ['season', seasonId], queryFn: () => seasonApi.get(seasonId) })
  const teams = useQuery({ queryKey: ['teams', seasonId], queryFn: () => seasonApi.teams(seasonId) })
  const squad = teams.data?.find((t) => t.id === season.data?.userTeamId)?.players ?? []

  const [chosenId, setChosenId] = useState<string | null>(null)

  if (!target) return null

  const samePosition = squad
    .filter((p) => p.position === target.position)
    .sort((a, b) => Number(b.role === target.role) - Number(a.role === target.role) || b.overall - a.overall)
  const ours = samePosition.find((p) => p.id === chosenId) ?? samePosition[0]

  return (
    <Modal open title="Oyunçu müqayisəsi" onClose={onClose} wide>
      {!ours ? (
        <p className="text-sm text-muted">Heyətinizdə bu mövqedə oyunçu yoxdur.</p>
      ) : (
        <>
          <div className="mb-4 flex items-center justify-between gap-3 text-sm">
            <div>
              <p className="font-semibold">{target.name}</p>
              <p className="text-[0.7rem] text-muted">
                {target.teamName} · {ROLE_LABELS[target.role]}
              </p>
            </div>
            <span className="text-muted">vs</span>
            <div className="text-right">
              <select
                value={ours.id}
                onChange={(e) => setChosenId(e.target.value)}
                className="rounded-md border border-line bg-bg px-2 py-1 text-sm font-semibold"
                aria-label="Müqayisə ediləcək oyunçunuz"
              >
                {samePosition.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.name} ({p.overall})
                  </option>
                ))}
              </select>
              <p className="mt-0.5 text-[0.7rem] text-muted">Sizin heyət · {ROLE_LABELS[ours.role]}</p>
            </div>
          </div>

          <table className="w-full text-sm">
            <tbody>
              {rows(target, ours).map((row) => (
                <CompareRow key={row.label} row={row} />
              ))}
            </tbody>
          </table>

          {target.isEstimate && <p className="mt-3 text-[0.7rem] text-draw">{ESTIMATE_NOTE}.</p>}
          <p className="mt-3 text-[0.7rem] text-muted">
            Yaşıl rəqəm üstün olan tərəfdir. Maaş sütununda solda onun sizin klubda alacağı maaş göstərilir.
          </p>
        </>
      )}
    </Modal>
  )
}

function rows(target: MarketPlayer, ours: Player): Row[] {
  const result: Row[] = [
    {
      label: 'Reytinq',
      theirs: target.overall,
      ours: ours.overall,
      text: [shownRating(target), String(ours.overall)],
    },
    { label: 'Yaş', theirs: target.age, ours: ours.age, lowerIsBetter: true },
  ]

  // A keeper is rated on his own six; the outfield ones say nothing about him.
  if (target.position !== Position.GK)
    for (const [key, label] of OUTFIELD)
      result.push({ label, theirs: target[key] as number, ours: ours[key] as number })

  result.push({
    label: 'Maaş / həftə',
    theirs: target.wageAtYourClub,
    ours: ours.wage ?? 0,
    text: [money(target.wageAtYourClub), money(ours.wage ?? 0)],
    lowerIsBetter: true,
  })

  return result
}

function CompareRow({ row }: { row: Row }) {
  const better = (a: number, b: number) => (row.lowerIsBetter ? a < b : a > b)
  const tone = (a: number, b: number) => (better(a, b) ? 'text-win font-bold' : 'text-ink')
  const [left, right] = row.text ?? [String(row.theirs), String(row.ours)]

  return (
    <tr className="border-t border-line/40">
      <td className={`py-1.5 text-left tabular-nums ${tone(row.theirs, row.ours)}`}>{left}</td>
      <td className="py-1.5 text-center text-[0.7rem] text-muted uppercase">{row.label}</td>
      <td className={`py-1.5 text-right tabular-nums ${tone(row.ours, row.theirs)}`}>{right}</td>
    </tr>
  )
}
