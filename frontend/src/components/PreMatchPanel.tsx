import { useState } from 'react'
import { Link } from 'react-router-dom'

import { ErrorNote } from '@/components/States'
import { Icon } from '@/components/ui/Icon'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { COMPETITION_TONE } from '@/lib/competitionTone'
import { injuryText } from '@/lib/injury'
import { WEEKDAYS } from '@/components/portal/NextMatchHero'
import {
  ROLE_LABELS,
  TacticalStyle,
  type Match,
  type OpponentReport,
  type Player,
  type Team,
} from '@/types'

const STYLES = [
  { value: TacticalStyle.Defensive, label: 'Müdafiə', hint: 'Geridə sıx dayanır, əks-hücuma oynayır.' },
  { value: TacticalStyle.Balanced, label: 'Balanslı', hint: 'Nə risk, nə ehtiyat: adi plan.' },
  { value: TacticalStyle.Attacking, label: 'Hücum', hint: 'Daha çox adam irəli gedir, arxa açılır.' },
] as const

const SPEEDS = [1, 2, 4] as const

/** Condition below which a starter is worth a second look before kick-off. */
const TIRED_BELOW = 75

export interface KickOffChoice {
  style: TacticalStyle
  speedMultiplier: number
  /** Whether this match stops for the manager's decisive moments. */
  decisiveMoments: boolean
}

/**
 * The dressing room before kick-off: who plays whom, the manager's eleven as
 * it stands with each man's condition, who is missing, how both sides come
 * into it, and the plan to start with. Everything here is read from data the
 * game already keeps; the only thing decided here is the opening style.
 */
export function PreMatchPanel({
  match,
  seasonId,
  own,
  ownRecent,
  report,
  pending,
  error,
  momentsByDefault = true,
  onStart,
}: {
  match: Match
  seasonId: string
  own: Team | undefined
  /** The club's last results, newest first, from its side. */
  ownRecent: ('W' | 'D' | 'L')[]
  /** The scout's report, when it is about this match. */
  report: OpponentReport | undefined
  pending: boolean
  error: unknown
  /** The save's own setting for decisive moments, which this match starts from. */
  momentsByDefault?: boolean
  onStart: (choice: KickOffChoice) => void
}) {
  const [style, setStyle] = useState<TacticalStyle>(TacticalStyle.Balanced)
  const [speed, setSpeed] = useState<number>(1)
  const [moments, setMoments] = useState<boolean>(momentsByDefault)

  const ownIsHome = own ? match.homeTeamId === own.id : true
  const starters = (own?.players ?? [])
    .filter((p) => p.isStarter)
    .sort((a, b) => a.position - b.position || a.lineupSlot - b.lineupSlot)
  const missing = (own?.players ?? []).filter((p) => !p.isAvailable)
  const unfitStarters = starters.filter((p) => !p.isAvailable)
  const tired = starters.filter((p) => p.isAvailable && p.condition < TIRED_BELOW)

  return (
    <div className="space-y-5">
      <Billboard match={match} ownIsHome={ownIsHome} />

      <div className="grid gap-5 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)_19rem]">
        <section className="rounded-[6px] border border-line bg-panel p-4">
          <header className="mb-3 flex items-baseline justify-between gap-2">
            <h3 className="card-title">Sizin on bir</h3>
            <span className="kicker">{own?.formation}</span>
          </header>

          {unfitStarters.length > 0 && (
            <p className="mb-3 rounded-[4px] border border-loss/40 bg-loss/10 px-3 py-2 text-xs text-loss">
              İlk 11-də oynaya bilməyən {unfitStarters.length} oyunçu var. Kompüter onu ehtiyatdan
              biri ilə əvəz edəcək; özünüz seçmək istəyirsinizsə, heyəti dəyişin.
            </p>
          )}

          <ul className="divide-y divide-line/50">
            {starters.map((player) => (
              <StarterRow key={player.id} player={player} />
            ))}
          </ul>

          {tired.length > 0 && (
            <p className="mt-3 text-xs text-draw">
              {tired.map((p) => p.name).join(', ')}: kondisiya {TIRED_BELOW}%-dən aşağıdır, matçda
              tez yorulacaq.
            </p>
          )}

          {missing.length > 0 && (
            <div className="mt-4">
              <p className="kicker mb-1.5">Oynaya bilməyənlər</p>
              <ul className="space-y-1 text-xs">
                {missing.map((p) => (
                  <li key={p.id} className="flex justify-between gap-2">
                    <span className="truncate">{p.name}</span>
                    <span className="shrink-0 text-muted">
                      {p.matchesInjured > 0 ? injuryText(p) : `Cəza · ${p.matchesSuspended} matç`}
                    </span>
                  </li>
                ))}
              </ul>
            </div>
          )}

          <Link to={`/seasons/${seasonId}/squad`} className="btn-ghost mt-4 w-full gap-2">
            <Icon name="pitch" size={15} />
            Heyəti dəyiş
          </Link>
        </section>

        <section className="rounded-[6px] border border-line bg-panel p-4">
          <header className="mb-3 flex items-baseline justify-between gap-2">
            <h3 className="card-title">Rəqib</h3>
            {report && <span className="kicker">{report.formation}</span>}
          </header>

          <FormLine label={own?.name ?? 'Siz'} results={ownRecent} />
          {report && (
            <FormLine
              label={report.teamName}
              results={report.recent.map((r) => r.outcome)}
            />
          )}

          {report ? (
            <>
              {report.meetingsWon + report.meetingsDrawn + report.meetingsLost > 0 && (
                <p className="mt-3 text-xs text-muted">
                  Bu mövsüm aranızda: <span className="text-win">{report.meetingsWon}Q</span>{' '}
                  <span className="text-draw">{report.meetingsDrawn}H</span>{' '}
                  <span className="text-loss">{report.meetingsLost}M</span>
                </p>
              )}

              {report.scorers.length > 0 && (
                <p className="mt-3 text-xs text-muted">
                  Bombardiri:{' '}
                  <span className="font-semibold text-ink">
                    {report.scorers[0].name} ({report.scorers[0].goals})
                  </span>
                </p>
              )}

              {report.absent.length > 0 && (
                <p className="mt-1.5 text-xs text-muted">
                  Oynamayacaq:{' '}
                  <span className="text-ink">{report.absent.map((p) => p.name).join(', ')}</span>
                </p>
              )}

              {report.notes.length > 0 && (
                <ul className="mt-4 space-y-2">
                  {report.notes.slice(0, 3).map((note) => (
                    <li key={note} className="tile px-3 py-2 text-xs leading-relaxed">
                      {note}
                    </li>
                  ))}
                </ul>
              )}

              <Link to={`/seasons/${seasonId}/opponent`} className="btn-ghost mt-4 w-full gap-2">
                <Icon name="eye" size={15} />
                Tam hesabat
              </Link>
            </>
          ) : (
            <p className="mt-3 text-xs text-muted">
              Skautun hesabatı növbəti matç üçündür; bu matç üçün hələ hazır deyil.
            </p>
          )}
        </section>

        <aside className="rounded-[6px] border border-line bg-panel p-4">
          <h3 className="card-title mb-3">Başlanğıc planı</h3>

          <p className="label">Oyun tərzi</p>
          <div className="grid grid-cols-3 gap-1.5">
            {STYLES.map((option) => (
              <button
                key={option.value}
                type="button"
                aria-pressed={style === option.value}
                onClick={() => setStyle(option.value)}
                className={`rounded-[4px] border px-2 py-2 text-xs font-semibold transition-colors ${
                  style === option.value
                    ? 'border-accent bg-accent/10 text-ink'
                    : 'border-line text-muted hover:text-ink'
                }`}
              >
                {option.label}
              </button>
            ))}
          </div>
          <p className="mt-1.5 text-xs text-muted">{STYLES.find((s) => s.value === style)?.hint}</p>

          <p className="label mt-4">Sürət</p>
          <div className="grid grid-cols-3 gap-1.5">
            {SPEEDS.map((value) => (
              <button
                key={value}
                type="button"
                aria-pressed={speed === value}
                onClick={() => setSpeed(value)}
                className={`rounded-[4px] border px-2 py-2 text-xs font-semibold transition-colors ${
                  speed === value
                    ? 'border-accent bg-accent/10 text-ink'
                    : 'border-line text-muted hover:text-ink'
                }`}
              >
                {value}x
              </button>
            ))}
          </div>

          <p className="label mt-4">Həlledici anlar</p>
          <div className="grid grid-cols-2 gap-1.5">
            {[true, false].map((value) => (
              <button
                key={String(value)}
                type="button"
                aria-pressed={moments === value}
                onClick={() => setMoments(value)}
                className={`rounded-[4px] border px-2 py-2 text-xs font-semibold transition-colors ${
                  moments === value
                    ? 'border-accent bg-accent/10 text-ink'
                    : 'border-line text-muted hover:text-ink'
                }`}
              >
                {value ? 'Açıq' : 'Bağlı'}
              </button>
            ))}
          </div>
          <p className="mt-1.5 text-xs text-muted">
            {moments
              ? 'Böyük fürsətlərdə və penaltilərdə zərbəni siz vurursunuz, rəqibin penaltisində qapıçını siz idarə edirsiniz.'
              : 'Bütün zərbələri oyun özü oynayır.'}
          </p>

          <p className="mt-4 text-xs leading-relaxed text-muted">
            Matç dəqiqə-dəqiqə oynanılır. İstənilən an taktikanı dəyişə, oyunçu əvəz edə və sürəti
            tənzimləyə bilərsiniz. Rəqibin skamyasını kompüter idarə edir.
          </p>

          {error ? (
            <div className="mt-3">
              <ErrorNote error={error} />
            </div>
          ) : null}

          <button
            type="button"
            className="gradient-btn mt-4 w-full"
            disabled={pending || !own}
            onClick={() => onStart({ style, speedMultiplier: speed, decisiveMoments: moments })}
          >
            <Icon name="play" size={14} />
            {pending ? 'Başlayır…' : 'Matçı başlat'}
          </button>
        </aside>
      </div>
    </div>
  )
}

function Billboard({ match, ownIsHome }: { match: Match; ownIsHome: boolean }) {
  return (
    <section className="rounded-[6px] border border-line/80 bg-[#0b1218] px-5 py-5 sm:px-7">
      <div className="flex flex-wrap items-center justify-between gap-3 font-mono text-[0.64rem] tracking-[0.14em] text-muted uppercase">
        <span className="flex items-center gap-2.5">
          <span aria-hidden className={`size-2 ${COMPETITION_TONE[match.kind] ?? 'bg-chalk'}`} />
          <span className="text-ink">{match.competitionName}</span>
          <span aria-hidden className="text-line">/</span>
          Həftə {match.weekNumber}
        </span>
        <span>
          {WEEKDAYS[(match.day || 6) - 1]} · {ownIsHome ? 'Ev oyunu' : 'Səfər oyunu'}
        </span>
      </div>

      <div className="mt-5 grid grid-cols-[minmax(0,1fr)_auto_minmax(0,1fr)] items-center gap-4">
        <div className="flex min-w-0 items-center justify-end gap-4 text-right">
          <p className="truncate font-pitch text-2xl font-black uppercase sm:text-3xl">
            {match.homeTeamName}
          </p>
          <TeamCrest name={match.homeTeamName} logoUrl={match.homeTeamLogoUrl} size="lg" />
        </div>
        <p className="font-pitch text-3xl leading-none font-black text-transparent [-webkit-text-stroke:1.5px_var(--color-muted)]">
          VS
        </p>
        <div className="flex min-w-0 items-center gap-4">
          <TeamCrest name={match.awayTeamName} logoUrl={match.awayTeamLogoUrl} size="lg" />
          <p className="truncate font-pitch text-2xl font-black uppercase sm:text-3xl">
            {match.awayTeamName}
          </p>
        </div>
      </div>
    </section>
  )
}

function StarterRow({ player }: { player: Player }) {
  const role = player.lineupRole ?? player.role
  const tone =
    player.condition >= 85 ? 'bg-win' : player.condition >= TIRED_BELOW ? 'bg-draw' : 'bg-loss'

  return (
    <li className={`flex items-center gap-3 py-1.5 ${player.isAvailable ? '' : 'opacity-50'}`}>
      <span className="w-9 shrink-0 font-mono text-[0.64rem] text-muted">{ROLE_LABELS[role]}</span>
      <span className="min-w-0 flex-1 truncate text-sm">
        {player.name}
        {!player.isAvailable && <span className="ml-1.5 text-xs text-loss">oynamır</span>}
      </span>
      <span className="w-6 shrink-0 text-right text-xs font-semibold tabular-nums">{player.overall}</span>
      <span className="flex w-20 shrink-0 items-center gap-1.5" title={`Kondisiya ${player.condition}%`}>
        <span className="h-1 flex-1 overflow-hidden rounded-full bg-bg">
          <span className={`block h-full ${tone}`} style={{ width: `${player.condition}%` }} />
        </span>
        <span className="w-6 text-right text-[0.64rem] text-muted tabular-nums">{player.condition}</span>
      </span>
    </li>
  )
}

const OUTCOME_STYLE: Record<'W' | 'D' | 'L', { label: string; className: string }> = {
  W: { label: 'Q', className: 'bg-win/20 text-win' },
  D: { label: 'H', className: 'bg-draw/20 text-draw' },
  L: { label: 'M', className: 'bg-loss/20 text-loss' },
}

/** The last five results, oldest on the left as a form guide reads. */
function FormLine({ label, results }: { label: string; results: ('W' | 'D' | 'L')[] }) {
  const shown = results.slice(0, 5).reverse()

  return (
    <div className="flex items-center justify-between gap-3 py-1">
      <span className="min-w-0 truncate text-sm">{label}</span>
      {shown.length === 0 ? (
        <span className="text-xs text-muted">hələ oyun yoxdur</span>
      ) : (
        <span className="flex shrink-0 gap-1">
          {shown.map((outcome, index) => (
            <span
              key={index}
              className={`flex size-5 items-center justify-center rounded-[3px] text-[0.6rem] font-bold ${OUTCOME_STYLE[outcome].className}`}
            >
              {OUTCOME_STYLE[outcome].label}
            </span>
          ))}
        </span>
      )}
    </div>
  )
}
