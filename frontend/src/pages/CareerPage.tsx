import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useParams } from 'react-router-dom'

import { careerApi } from '@/api/endpoints'
import { JobOffers } from '@/components/career/JobOffers'
import { RolloverModal } from '@/components/career/RolloverModal'
import { Shell } from '@/components/Shell'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { awardLine, scorerLine, shelves, TROPHY_ICON } from '@/lib/history'
import { money } from '@/lib/money'
import type { Achievement, ManagerSpell, SeasonRecord, SeasonRollover } from '@/types'
import { Icon } from '@/components/ui/Icon'

/**
 * A manager's record: what he has won, where he finished, and the chance to
 * close the year and start the next one.
 */
export function CareerPage() {
  const { seasonId = '' } = useParams()
  const queryClient = useQueryClient()

  const [rollover, setRollover] = useState<SeasonRollover | null>(null)

  const career = useQuery({
    queryKey: ['career', seasonId],
    queryFn: () => careerApi.get(seasonId),
  })

  const advance = useMutation({
    mutationFn: () => careerApi.nextSeason(seasonId),
    onSuccess: (summary) => {
      setRollover(summary)

      // A new season changes everything the app has cached about this save.
      queryClient.invalidateQueries()
    },
  })

  if (career.isPending) {
    return (
      <Shell wide>
        <Spinner />
      </Shell>
    )
  }

  if (career.isError) {
    return (
      <Shell wide>
        <h2 className="page-title mb-6">Karyera</h2>
        <ErrorNote error={career.error} />
      </Shell>
    )
  }

  const data = career.data!
  const byYear = groupByYear(data.history)
  const honours = data.honours ?? []
  const cups = honours.length - data.titlesWon

  return (
    <Shell wide>
      <header className="mb-5 flex flex-wrap items-end justify-between gap-4">
        <div>
          <h2 className="page-title">Karyera</h2>
          <p className="mt-0.5 text-sm text-muted">
            {data.userTeamName ?? 'Klub seçilməyib'} · {data.currentYear}. mövsüm
          </p>
        </div>

        <button
          type="button"
          disabled={!data.canAdvance || advance.isPending}
          onClick={() => advance.mutate()}
          title={data.canAdvance ? undefined : 'Mövsüm bitmədən keçmək olmaz'}
          className="rounded-[5px] bg-chalk px-5 py-2.5 text-sm font-semibold text-[#0a0e13] transition-colors hover:bg-white disabled:cursor-not-allowed disabled:bg-white/5 disabled:text-muted"
        >
          {advance.isPending ? 'Keçirilir…' : 'Növbəti mövsüm'}
        </button>
      </header>

      {advance.isError && (
        <div className="mb-4">
          <ErrorNote error={advance.error} />
        </div>
      )}

      <div className="mb-5 grid grid-cols-2 gap-2.5 sm:grid-cols-5">
        <Stat label="Mövsüm" value={String(data.currentYear)} />
        <Stat label="Reputasiya" value={data.reputation > 0 ? String(data.reputation) : '—'} />
        <Stat label="Çempionluq" value={String(data.titlesWon)} accent={data.titlesWon > 0} />
        <Stat label="Kubok" value={String(cups)} accent={cups > 0} />
        <Stat
          label="Oynanılan il"
          value={String(data.history.length > 0 ? data.currentYear - 1 : 0)}
        />
      </div>

      {(data.jobOffers?.length ?? 0) > 0 && (
        <div className="mb-5">
          <JobOffers seasonId={seasonId} offers={data.jobOffers!} reputation={data.reputation} />
        </div>
      )}

      {(data.spells?.length ?? 0) > 0 && <ManagerRecord spells={data.spells!} />}

      {honours.length > 0 && <TrophyCabinet honours={honours} />}

      {(data.achievements?.length ?? 0) > 0 && <Achievements items={data.achievements!} />}

      {data.history.length === 0 ? (
        <EmptyNote>
          Hələ bitmiş mövsüm yoxdur. İlk mövsümü bitirəndə nəticələr burada görünəcək.
        </EmptyNote>
      ) : (
        <ul className="space-y-4">
          {byYear.map(([year, records]) => (
            <li key={year}>
              <YearCard year={year} records={records} />
            </li>
          ))}
        </ul>
      )}

      <RolloverModal summary={rollover} onClose={() => setRollover(null)} />
    </Shell>
  )
}

/** His record in charge, club by club, every competition, and the whole career summed. */
function ManagerRecord({ spells }: { spells: ManagerSpell[] }) {
  const total = spells.reduce(
    (sum, s) => ({
      played: sum.played + s.played,
      won: sum.won + s.won,
      drawn: sum.drawn + s.drawn,
      lost: sum.lost + s.lost,
      goalsFor: sum.goalsFor + s.goalsFor,
      goalsAgainst: sum.goalsAgainst + s.goalsAgainst,
    }),
    { played: 0, won: 0, drawn: 0, lost: 0, goalsFor: 0, goalsAgainst: 0 },
  )
  const rate = (won: number, played: number) => (played > 0 ? `${Math.round((won / played) * 100)}%` : '—')
  const years = (s: ManagerSpell) =>
    s.toYear === null ? `${s.fromYear}–indi` : s.toYear === s.fromYear ? `${s.fromYear}` : `${s.fromYear}–${s.toYear}`

  return (
    <section className="glass-card mb-5">
      <h3 className="mb-2.5 card-title">Menecer statistikası</h3>
      <div className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead>
            <tr className="text-left text-[0.7rem] text-muted">
              <th className="py-1.5 pr-3 font-medium">Klub</th>
              <th className="py-1.5 pr-3 font-medium">Mövsüm</th>
              <th className="py-1.5 pr-3 text-right font-medium">O</th>
              <th className="py-1.5 pr-3 text-right font-medium">Q</th>
              <th className="py-1.5 pr-3 text-right font-medium">H</th>
              <th className="py-1.5 pr-3 text-right font-medium">M</th>
              <th className="py-1.5 pr-3 text-right font-medium">Qollar</th>
              <th className="py-1.5 text-right font-medium">Qələbə %</th>
            </tr>
          </thead>
          <tbody>
            {spells.map((s) => (
              <tr key={`${s.teamName}-${s.fromYear}`} className="border-t border-line">
                <td className="py-2 pr-3 font-medium">{s.teamName}</td>
                <td className="py-2 pr-3 text-muted">{years(s)}</td>
                <td className="py-2 pr-3 text-right tabular-nums">{s.played}</td>
                <td className="py-2 pr-3 text-right tabular-nums text-win">{s.won}</td>
                <td className="py-2 pr-3 text-right tabular-nums">{s.drawn}</td>
                <td className="py-2 pr-3 text-right tabular-nums text-loss">{s.lost}</td>
                <td className="py-2 pr-3 text-right tabular-nums">
                  {s.goalsFor}–{s.goalsAgainst}
                </td>
                <td className="py-2 text-right font-semibold tabular-nums">{rate(s.won, s.played)}</td>
              </tr>
            ))}
            {spells.length > 1 && (
              <tr className="border-t border-line/60 font-semibold">
                <td className="py-2 pr-3">Cəmi</td>
                <td className="py-2 pr-3" />
                <td className="py-2 pr-3 text-right tabular-nums">{total.played}</td>
                <td className="py-2 pr-3 text-right tabular-nums text-win">{total.won}</td>
                <td className="py-2 pr-3 text-right tabular-nums">{total.drawn}</td>
                <td className="py-2 pr-3 text-right tabular-nums text-loss">{total.lost}</td>
                <td className="py-2 pr-3 text-right tabular-nums">
                  {total.goalsFor}–{total.goalsAgainst}
                </td>
                <td className="py-2 text-right tabular-nums">{rate(total.won, total.played)}</td>
              </tr>
            )}
          </tbody>
        </table>
      </div>
      <p className="mt-2 text-[0.7rem] text-muted">
        Bütün yarışlarda, penaltilər seriyası heç-heçə sayılır. O: oyun, Q: qələbə, H: heç-heçə, M: məğlubiyyət.
      </p>
    </section>
  )
}

/** The history comes back newest first; this keeps each year's leagues together. */
function groupByYear(history: SeasonRecord[]): [number, SeasonRecord[]][] {
  const years = new Map<number, SeasonRecord[]>()

  for (const record of history) {
    const existing = years.get(record.year)
    if (existing) existing.push(record)
    else years.set(record.year, [record])
  }

  return [...years.entries()].sort((a, b) => b[0] - a[0])
}

function YearCard({ year, records }: { year: number; records: SeasonRecord[] }) {
  const titles = records.filter((record) => record.userWon)
  // The manager's own league leads the year; the rest follow by name.
  const ordered = [...records].sort(
    (a, b) =>
      Number(b.userRank !== null) - Number(a.userRank !== null) ||
      a.competitionName.localeCompare(b.competitionName),
  )

  return (
    <section className="glass-card">
      <div className="mb-2.5 flex items-center justify-between gap-3">
        <h3 className="card-title">{year}. mövsüm</h3>
        {titles.length > 0 && (
          <span className="rounded border border-win/30 bg-win/15 px-2 py-0.5 text-[0.65rem] font-semibold text-win">
            <Icon name="cup" size={12} className="inline align-[-2px]" /> {titles.length === 1 ? 'Çempion' : `${titles.length} kubok`}
          </span>
        )}
      </div>

      <ul className="space-y-1">
        {ordered.map((record) => (
          <li
            key={record.competitionName}
            className={`flex flex-wrap items-center gap-x-2 gap-y-0.5 rounded-lg border px-3 py-2 text-sm ${
              record.userWon ? 'border-win/30 bg-win/10' : 'border-line'
            }`}
          >
            <span className="font-medium">{record.competitionName}</span>
            <span className="text-muted">{record.championTeamName ?? '—'}</span>
            {scorerLine(record) && (
              <span className="text-[0.7rem] text-muted">· Bombardir: {scorerLine(record)}</span>
            )}
            {record.userRank !== null &&
              awardLine(record.playerOfSeasonName, record.playerOfSeasonTeamName, record.playerOfSeasonRating) && (
                <span className="text-[0.7rem] text-muted">
                  · Mövsümün oyunçusu:{' '}
                  {awardLine(record.playerOfSeasonName, record.playerOfSeasonTeamName, record.playerOfSeasonRating)}
                </span>
              )}

            {record.userRank !== null ? (
              <span className="ml-auto text-muted">
                <span className="font-bold text-ink">{record.userRank}.</span> yer
                {record.userPoints !== null && ` · ${record.userPoints} xal`}
              </span>
            ) : (
              <span className="ml-auto text-[0.7rem] text-muted">İştirak etməmisiniz</span>
            )}

            {record.userRank !== null && record.userBudget !== null && (
              <span className="w-20 text-right text-[0.7rem] text-muted">
                {money(record.userBudget)}
              </span>
            )}
          </li>
        ))}
      </ul>
    </section>
  )
}

/** Everything the managed club has won, one shelf per competition. */
function TrophyCabinet({ honours }: { honours: SeasonRecord[] }) {
  return (
    <section className="glass-card mb-5">
      <h3 className="mb-2.5 card-title">Kubok vitrini</h3>
      <ul className="grid grid-cols-1 gap-2 sm:grid-cols-2 lg:grid-cols-3">
        {shelves(honours).map((shelf) => (
          <li
            key={shelf.name}
            className="flex items-center gap-3 rounded-lg border border-win/30 bg-win/10 px-3 py-2"
          >
            <span className="text-xl" aria-hidden>
              {TROPHY_ICON[shelf.kind]}
            </span>
            <div className="min-w-0">
              <div className="truncate text-sm font-medium">
                {shelf.name}
                {shelf.years.length > 1 && <span className="ml-1.5 text-win">×{shelf.years.length}</span>}
              </div>
              <div className="text-[0.7rem] text-muted">{shelf.years.join(', ')}. mövsüm</div>
            </div>
          </li>
        ))}
      </ul>
    </section>
  )
}

/** The manager's milestones: those earned bright, with their year; the rest still to win. */
function Achievements({ items }: { items: Achievement[] }) {
  const earned = items.filter((a) => a.year !== null).length
  return (
    <section className="glass-card mb-5">
      <div className="mb-2.5 flex items-baseline justify-between gap-3">
        <h3 className="card-title">Nailiyyətlər</h3>
        <span className="text-xs text-muted">
          {earned} / {items.length}
        </span>
      </div>
      <ul className="grid grid-cols-1 gap-2 sm:grid-cols-2 lg:grid-cols-3">
        {items.map((a) => (
          <li
            key={a.kind}
            className={`rounded-lg border px-3 py-2 ${
              a.year !== null ? 'border-win/30 bg-win/10' : 'border-line bg-white/[0.02] opacity-60'
            }`}
          >
            <div className="flex items-baseline justify-between gap-2">
              <span className="text-sm font-medium">{a.title}</span>
              {a.year !== null && <span className="text-[0.7rem] text-win">{a.year}. mövsüm</span>}
            </div>
            <div className="text-[0.7rem] text-muted">{a.description}</div>
          </li>
        ))}
      </ul>
    </section>
  )
}

function Stat({ label, value, accent }: { label: string; value: string; accent?: boolean }) {
  return (
    <div className="glass-card">
      <div className="text-[0.7rem] text-muted">{label}</div>
      <div className={`text-2xl font-pitch font-black ${accent ? 'text-win' : ''}`}>{value}</div>
    </div>
  )
}
