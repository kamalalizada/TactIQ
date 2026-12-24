import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'

import { clubApi } from '@/api/endpoints'
import { Shell } from '@/components/Shell'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { PositionBadge } from '@/components/ui/Badge'
import { StatStrip } from '@/components/ui/StatStrip'
import { BOARD_GOAL_LABELS } from '@/lib/board'
import { money, signedMoney } from '@/lib/money'
import { moraleLabel, moraleTone, TONE_TEXT } from '@/lib/spirit'
import type {
  BoardState,
  BudgetAnswer,
  BudgetPoint,
  ClubFinances,
  ClubRecords,
  Contract,
  Ledger,
  Prospect,
  Sponsor,
  SponsorDeal,
  Stadium,
  StaffPost,
  StaffRole,
} from '@/types'
import { PlayerAvatar } from '@/components/ui/PlayerAvatar'

/**
 * The manager's office: what the club earns and pays each week, what the
 * board expects and how it feels about him, and the contracts to see to
 * before players leave for nothing.
 */
export function ClubPage() {
  const { seasonId = '' } = useParams()

  const office = useQuery({
    queryKey: ['club', seasonId],
    queryFn: () => clubApi.get(seasonId),
  })

  if (office.isPending) {
    return (
      <Shell>
        <Spinner />
      </Shell>
    )
  }

  if (office.isError) {
    return (
      <Shell>
        <ErrorNote error={office.error} />
      </Shell>
    )
  }

  const { teamName, finances, board, contracts, academy } = office.data

  if (board.sackedBy && !teamName) {
    return (
      <Shell>
        <section className="glass-card border-loss/30">
          <h2 className="text-lg font-bold">İşdən çıxarıldınız</h2>
          <p className="mt-1 text-sm text-muted">
            {board.sackedBy} idarə heyəti sizinlə yolları ayırdı. Save davam edir: yeni klub seçin və
            onun idarə heyəti ilə yenidən başlayın.
          </p>
          <Link
            to={`/seasons/${seasonId}/pick-team`}
            className="mt-4 inline-block rounded-[5px] bg-chalk px-5 py-2.5 text-sm font-semibold text-[#0a0e13] hover:bg-white"
          >
            Yeni klub seç
          </Link>
        </section>
      </Shell>
    )
  }

  if (!teamName || !finances) {
    return (
      <Shell>
        <EmptyNote>Klubun idarəsi yalnız menecer rejimində var.</EmptyNote>
      </Shell>
    )
  }

  return (
    <Shell>
      <header className="mb-5">
        <h2 className="page-title">{teamName}</h2>
        <p className="mt-0.5 text-sm text-muted">
          Maliyyə, idarə heyətinin hədəfi və oyunçu müqavilələri.
        </p>
      </header>

      <StatStrip
        items={[
          { label: 'Büdcə', value: money(finances.budget), tone: 'win', sub: 'Transfer üçün qalan' },
          {
            label: 'Həftəlik balans',
            value: signedMoney(finances.weeklyNet),
            tone: finances.weeklyNet >= 0 ? 'win' : 'loss',
            sub: 'Gəlir maaşlardan sonra, bilet xaric',
          },
          {
            label: 'Bilet gəliri',
            value: money(finances.gateThisSeason),
            sub: `${finances.homeMatchesPaid} ev oyunu`,
          },
          {
            label: 'Etimad',
            value: `${Math.round(board.confidence)}%`,
            tone: board.confidence >= 60 ? 'win' : board.confidence >= 35 ? 'draw' : 'loss',
            sub: BOARD_GOAL_LABELS[board.goal],
          },
          {
            label: 'Liqada yer',
            value: board.currentRank ? `${board.currentRank}` : '–',
            tone: 'accent',
            sub: `${board.leagueSize} klub · hədəf 1–${board.targetRank}`,
          },
        ]}
      />

      <div className="mb-5 grid grid-cols-1 gap-4 md:grid-cols-2">
        <FinancesCard finances={finances} />
        <BoardCard seasonId={seasonId} board={board} />
        {finances.stadium && <StadiumCard seasonId={seasonId} stadium={finances.stadium} />}
        {finances.sponsor && <SponsorCard seasonId={seasonId} sponsor={finances.sponsor} />}
        {finances.staff && finances.staff.length > 0 && (
          <StaffCard seasonId={seasonId} staff={finances.staff} bill={finances.staffBill ?? 0} />
        )}
        {finances.thisSeason && (
          <LedgerCard thisSeason={finances.thisSeason} lastSeason={finances.lastSeason ?? null} />
        )}
        {finances.budgetHistory && finances.budgetHistory.length >= 2 && (
          <BudgetChartCard points={finances.budgetHistory} />
        )}
        <RecordsCard seasonId={seasonId} />
      </div>

      {academy && academy.length > 0 && <AcademyCard seasonId={seasonId} prospects={academy} />}

      <ContractsCard seasonId={seasonId} contracts={contracts} />
    </Shell>
  )
}

function FinancesCard({ finances }: { finances: ClubFinances }) {
  const rows: [string, string, string?][] = [
    ['Büdcə', money(finances.budget), finances.budget < 0 ? 'text-loss' : undefined],
    ['Həftəlik gəlir', money(finances.weeklyIncome)],
    ['Həftəlik maaş fondu', money(finances.wageBill)],
    [
      'Həftəlik balans',
      signedMoney(finances.weeklyNet),
      finances.weeklyNet < 0 ? 'text-loss' : 'text-win',
    ],
    [
      `Bilet gəliri (${finances.homeMatchesPaid} ev oyunu)`,
      money(finances.gateThisSeason),
      finances.gateThisSeason > 0 ? 'text-win' : undefined,
    ],
  ]
  if (finances.lastGate !== null && finances.lastGateOpponent)
    rows.push([`Son ev oyunu: ${finances.lastGateOpponent}`, money(finances.lastGate)])

  return (
    <section className="glass-card">
      <h3 className="mb-2.5 card-title">Maliyyə</h3>
      <dl className="space-y-1.5 text-sm">
        {rows.map(([label, value, tone]) => (
          <div key={label} className="flex justify-between gap-3">
            <dt className="text-muted">{label}</dt>
            <dd className={`font-bold tabular-nums ${tone ?? ''}`}>{value}</dd>
          </div>
        ))}
      </dl>
      <p className="mt-3 text-[0.7rem] text-muted">
        Hər oynanılan həftə gəlir büdcəyə əlavə olunur, maaşlar çıxılır. Gəlirin dörddə biri isə
        ev oyunlarında biletdən gəlir: qalib gələn komandanın stadionu dolur, güclü rəqib gələndə
        daha da dolur, Avropa gecəsi baha satılır. Mükafat pulları bunun üstünə gəlir. Büdcə
        mənfiyə düşsə, transfer etmək olmur və idarə heyəti narazı qalır.
      </p>
    </section>
  )
}

/**
 * The club's records in this save: what the manager's seasons, and those
 * before him, set. A record broken this week shows this week.
 */
function RecordsCard({ seasonId }: { seasonId: string }) {
  const records = useQuery({
    queryKey: ['club-records', seasonId],
    queryFn: () => clubApi.records(seasonId),
  })
  if (!records.data) return null

  const rows = recordRows(records.data)

  return (
    <section className="glass-card">
      <h3 className="mb-2.5 card-title">Klubun rekordları</h3>
      {rows.length === 0 ? (
        <p className="text-sm text-muted">Hələ rekord yoxdur: ilk matçlardan sonra burada görünəcək.</p>
      ) : (
        <dl className="space-y-2 text-sm">
          {rows.map(([label, value, detail]) => (
            <div key={label} className="flex justify-between gap-3">
              <dt className="text-muted">{label}</dt>
              <dd className="text-right">
                <span className="font-bold tabular-nums">{value}</span>
                <span className="block text-[0.7rem] text-muted">{detail}</span>
              </dd>
            </div>
          ))}
        </dl>
      )}
      <p className="mt-3 text-[0.7rem] text-muted">Bu karyera ərzində, bütün yarışlarda.</p>
    </section>
  )
}

function recordRows(r: ClubRecords): [string, string, string][] {
  const rows: [string, string, string][] = []
  if (r.biggestWin)
    rows.push([
      'Ən böyük qələbə',
      `${r.biggestWin.goalsFor}–${r.biggestWin.goalsAgainst}`,
      `${r.biggestWin.opponent} ilə, ${r.biggestWin.year}. mövsüm`,
    ])
  if (r.heaviestDefeat)
    rows.push([
      'Ən ağır məğlubiyyət',
      `${r.heaviestDefeat.goalsFor}–${r.heaviestDefeat.goalsAgainst}`,
      `${r.heaviestDefeat.opponent} ilə, ${r.heaviestDefeat.year}. mövsüm`,
    ])
  if (r.topScorer)
    rows.push([
      'Mövsümdə ən çox qol',
      `${r.topScorer.goals} qol`,
      `${r.topScorer.name}, ${r.topScorer.year}. mövsüm`,
    ])
  if (r.recordSigning)
    rows.push([
      'Ən baha alış',
      money(r.recordSigning.fee),
      `${r.recordSigning.playerName}, ${r.recordSigning.otherClub} klubundan, ${r.recordSigning.year}. mövsüm`,
    ])
  if (r.recordSale)
    rows.push([
      'Ən baha satış',
      money(r.recordSale.fee),
      `${r.recordSale.playerName}, ${r.recordSale.otherClub} klubuna, ${r.recordSale.year}. mövsüm`,
    ])
  return rows
}

const LEDGER_IN: [keyof Ledger, string][] = [
  ['income', 'Televiziya'],
  ['gate', 'Bilet'],
  ['prizes', 'Mükafatlar'],
  ['sales', 'Oyunçu satışı'],
  ['boardGrants', 'İdarə heyətinin pulu'],
  ['sponsor', 'Sponsor'],
]

const LEDGER_OUT: [keyof Ledger, string][] = [
  ['wages', 'Maaşlar'],
  ['purchases', 'Oyunçu alışı'],
  ['building', 'Tikinti'],
  ['scouting', 'Skautlar'],
  ['staff', 'Texniki heyət'],
]

/**
 * The season's books: where the money came from and where it went, beside
 * the season before, so the manager sees whether the club is living within
 * its means and not only what the budget says today.
 */
/**
 * The budget at the end of each week of the year: one line, a hover
 * crosshair with the week's figure, and a zero line when the club has been
 * in debt. A hidden table carries the same figures for screen readers.
 */
function BudgetChartCard({ points }: { points: BudgetPoint[] }) {
  const [hover, setHover] = useState<number | null>(null)
  const width = 480
  const height = 160
  const pad = { top: 12, right: 12, bottom: 22, left: 12 }

  const budgets = points.map((p) => p.budget)
  const low = Math.min(0, ...budgets)
  const high = Math.max(...budgets)
  const span = high - low || 1
  const firstWeek = points[0].week
  const weekSpan = points[points.length - 1].week - firstWeek || 1
  const x = (week: number) => pad.left + ((week - firstWeek) / weekSpan) * (width - pad.left - pad.right)
  const y = (budget: number) => pad.top + (1 - (budget - low) / span) * (height - pad.top - pad.bottom)
  const path = points.map((p, i) => `${i === 0 ? 'M' : 'L'}${x(p.week).toFixed(1)},${y(p.budget).toFixed(1)}`).join(' ')

  const last = points[points.length - 1]
  const change = last.budget - points[0].budget
  const shown = hover === null ? null : points[hover]

  const onMove = (event: React.MouseEvent<SVGRectElement>) => {
    const box = event.currentTarget.getBoundingClientRect()
    const week = firstWeek + ((event.clientX - box.left) / box.width) * weekSpan
    let nearest = 0
    points.forEach((p, i) => {
      if (Math.abs(p.week - week) < Math.abs(points[nearest].week - week)) nearest = i
    })
    setHover(nearest)
  }

  return (
    <section className="glass-card md:col-span-2">
      <div className="mb-2 flex flex-wrap items-baseline justify-between gap-2">
        <h3 className="card-title">Büdcə həftələr üzrə</h3>
        <p className="text-xs text-muted">
          {shown ? (
            <>
              {shown.week}. həftə: <span className="font-semibold text-ink">{money(shown.budget)}</span>
            </>
          ) : (
            <>
              İlin əvvəlindən: <span className={change < 0 ? 'text-loss' : 'text-win'}>{signedMoney(change)}</span>
            </>
          )}
        </p>
      </div>
      <svg viewBox={`0 0 ${width} ${height}`} className="h-40 w-full" role="img" aria-label="Büdcənin həftələr üzrə dəyişməsi">
        {low < 0 && (
          <line x1={pad.left} x2={width - pad.right} y1={y(0)} y2={y(0)} className="stroke-line" strokeDasharray="3 3" />
        )}
        <line x1={pad.left} x2={width - pad.right} y1={height - pad.bottom} y2={height - pad.bottom} className="stroke-line/60" />
        <path d={path} fill="none" className="stroke-accent" strokeWidth={2} strokeLinejoin="round" strokeLinecap="round" />
        <circle cx={x(last.week)} cy={y(last.budget)} r={4} className="fill-accent" />
        {shown && (
          <>
            <line x1={x(shown.week)} x2={x(shown.week)} y1={pad.top} y2={height - pad.bottom} className="stroke-muted/50" />
            <circle cx={x(shown.week)} cy={y(shown.budget)} r={5} className="fill-accent stroke-bg" strokeWidth={2} />
          </>
        )}
        <text x={pad.left} y={height - 6} className="fill-muted text-[10px]">
          {firstWeek}. həftə
        </text>
        <text x={width - pad.right} y={height - 6} textAnchor="end" className="fill-muted text-[10px]">
          {last.week}. həftə
        </text>
        <rect
          x={pad.left}
          y={0}
          width={width - pad.left - pad.right}
          height={height}
          fill="transparent"
          onMouseMove={onMove}
          onMouseLeave={() => setHover(null)}
        />
      </svg>
      <table className="sr-only">
        <caption>Büdcə həftələr üzrə</caption>
        <thead>
          <tr>
            <th>Həftə</th>
            <th>Büdcə</th>
          </tr>
        </thead>
        <tbody>
          {points.map((p) => (
            <tr key={p.week}>
              <td>{p.week}</td>
              <td>{money(p.budget)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}

function LedgerCard({ thisSeason, lastSeason }: { thisSeason: Ledger; lastSeason: Ledger | null }) {
  const cell = (l: Ledger | null, key: keyof Ledger) => (l ? money(l[key]) : '—')
  const row = (label: string, key: keyof Ledger, tone = '') => (
    <tr key={key}>
      <td className="py-0.5 text-muted">{label}</td>
      <td className={`py-0.5 text-right font-bold tabular-nums ${tone}`}>{cell(thisSeason, key)}</td>
      <td className="py-0.5 text-right tabular-nums text-muted">{cell(lastSeason, key)}</td>
    </tr>
  )
  const balanceTone = (l: Ledger | null) => (!l ? 'text-muted' : l.balance < 0 ? 'text-loss' : 'text-win')

  return (
    <section className="glass-card">
      <h3 className="mb-2.5 card-title">Mövsümün hesabı</h3>
      <table className="w-full text-sm">
        <thead>
          <tr className="text-[0.7rem] uppercase text-muted">
            <th className="pb-1 text-left font-medium" />
            <th className="pb-1 text-right font-medium">Bu mövsüm</th>
            <th className="pb-1 text-right font-medium">Keçən mövsüm</th>
          </tr>
        </thead>
        <tbody>
          <tr>
            <td colSpan={3} className="pt-1 text-[0.7rem] font-semibold uppercase text-win">Gələn</td>
          </tr>
          {LEDGER_IN.map(([key, label]) => row(label, key))}
          {row('Cəmi gələn', 'totalIn', 'text-win')}
          <tr>
            <td colSpan={3} className="pt-2 text-[0.7rem] font-semibold uppercase text-loss">Gedən</td>
          </tr>
          {LEDGER_OUT.map(([key, label]) => row(label, key))}
          {row('Cəmi gedən', 'totalOut', 'text-loss')}
          <tr className="border-t border-line/60">
            <td className="pt-1.5 font-semibold">Balans</td>
            <td className={`pt-1.5 text-right font-bold tabular-nums ${balanceTone(thisSeason)}`}>
              {signedMoney(thisSeason.balance)}
            </td>
            <td className={`pt-1.5 text-right tabular-nums ${balanceTone(lastSeason)}`}>
              {lastSeason ? signedMoney(lastSeason.balance) : '—'}
            </td>
          </tr>
        </tbody>
      </table>
      <p className="mt-3 text-[0.7rem] text-muted">
        Hesab hər mövsüm keçidində bağlanır və yenisi açılır. Yayda edilən alış-satış yeni mövsümün
        hesabına düşür.
      </p>
    </section>
  )
}

/**
 * A stand is money now for a bigger gate later: the card says what the next
 * one costs, what it brings a season, and so how long it takes to pay back.
 */
/**
 * The backroom: three posts, each ordinary, good or excellent, with what a
 * level costs a week and what it does. Changing one takes effect at once.
 */
function StaffCard({ seasonId, staff, bill }: { seasonId: string; staff: StaffPost[]; bill: number }) {
  const queryClient = useQueryClient()
  const change = useMutation({
    mutationFn: ({ role, level }: { role: StaffRole; level: number }) =>
      clubApi.setStaff(seasonId, role, level),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['club', seasonId] }),
  })

  return (
    <section className="glass-card">
      <div className="mb-2.5 flex items-baseline justify-between gap-3">
        <h3 className="card-title">Texniki heyət</h3>
        <span className="text-xs text-muted">Həftəlik: {money(bill)}</span>
      </div>
      <ul className="space-y-3">
        {staff.map((post) => {
          const current = post.levels.find((l) => l.level === post.level)
          return (
            <li key={post.role}>
              <div className="flex items-center justify-between gap-3">
                <span className="text-sm font-medium">{post.title}</span>
                <div className="flex gap-1">
                  {post.levels.map((l) => (
                    <button
                      key={l.level}
                      type="button"
                      title={`${l.effect} Həftəlik ${money(l.weeklyCost)}.${
                        l.upFront ? ` İndi ödənir: ${money(l.upFront)} (ilin keçən həftələri üçün).` : ''
                      }`}
                      disabled={change.isPending || l.level === post.level}
                      onClick={() => change.mutate({ role: post.role, level: l.level })}
                      className={`rounded-md px-2 py-0.5 text-xs font-semibold transition ${
                        l.level === post.level
                          ? 'bg-chalk text-[#0a0e13]'
                          : 'bg-white/5 text-muted hover:bg-white/10 hover:text-ink'
                      }`}
                    >
                      {l.name}
                    </button>
                  ))}
                </div>
              </div>
              <p className="mt-0.5 text-xs text-muted">
                {current?.effect}
                {current && current.weeklyCost > 0 && ` Həftəlik ${money(current.weeklyCost)}.`}
              </p>
            </li>
          )
        })}
      </ul>
      {change.isError && (
        <div className="mt-3">
          <ErrorNote error={change.error} />
        </div>
      )}
    </section>
  )
}

/**
 * The shirt sponsor. While the offers are open the manager picks one of
 * three deals; after that the card says which was signed and what it has
 * paid this season.
 */
function AcademyCard({ seasonId, prospects }: { seasonId: string; prospects: Prospect[] }) {
  const queryClient = useQueryClient()
  const decide = useMutation({
    mutationFn: ({ id, sign }: { id: string; sign: boolean }) =>
      sign ? clubApi.signProspect(seasonId, id) : clubApi.releaseProspect(seasonId, id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['club', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['season', seasonId] })
    },
  })

  return (
    <section className="glass-card mb-5">
      <div className="mb-2.5 flex items-baseline justify-between gap-3">
        <h3 className="card-title">Gənclər akademiyası</h3>
        <span className="text-xs text-muted">Bu yay {prospects.length} gənc</span>
      </div>
      <p className="mb-3 text-xs text-muted">
        Akademiyadan gələn gənclər növbəti yaya qədər qərarınızı gözləyir. Heyətə götürülən gənc 3 illik ilk
        müqaviləsini imzalayır.
      </p>

      <ul className="space-y-2">
        {prospects.map((boy) => (
          <li key={boy.id} className="flex flex-wrap items-center justify-between gap-3 rounded-md bg-white/5 p-2.5">
            <div className="flex min-w-0 items-center gap-2.5">
              <PositionBadge position={boy.position} />
              <div className="min-w-0">
                <p className="truncate text-sm font-medium">{boy.name}</p>
                <p className="text-xs text-muted">
                  {boy.age} yaş · {boy.nationality} · Reytinq {boy.overall} · Həftəlik {money(boy.wage)}
                </p>
                <p className="text-[0.7rem] text-muted">
                  Sürət {boy.pace} · Zərbə {boy.shooting} · Ötürmə {boy.passing} · Driblinq {boy.dribbling} ·
                  Müdafiə {boy.defending} · Fizika {boy.physical}
                </p>
              </div>
            </div>
            <div className="flex gap-2">
              <button
                type="button"
                disabled={decide.isPending}
                onClick={() => decide.mutate({ id: boy.id, sign: true })}
                className="rounded-md bg-chalk px-2.5 py-1 text-xs font-semibold text-[#0a0e13] transition hover:brightness-110 disabled:opacity-50"
              >
                Heyətə götür
              </button>
              <button
                type="button"
                disabled={decide.isPending}
                onClick={() => decide.mutate({ id: boy.id, sign: false })}
                className="rounded-md bg-white/10 px-2.5 py-1 text-xs font-semibold transition hover:bg-white/15 disabled:opacity-50"
              >
                Burax
              </button>
            </div>
          </li>
        ))}
      </ul>

      {decide.isError && (
        <div className="mt-3">
          <ErrorNote error={decide.error} />
        </div>
      )}
    </section>
  )
}

function SponsorCard({ seasonId, sponsor }: { seasonId: string; sponsor: Sponsor }) {
  const queryClient = useQueryClient()
  const sign = useMutation({
    mutationFn: (deal: SponsorDeal) => clubApi.signSponsor(seasonId, deal),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['club', seasonId] }),
  })
  const signed = sponsor.offers.find((o) => o.deal === sponsor.deal)

  return (
    <section className="glass-card">
      <div className="mb-2.5 flex items-baseline justify-between gap-3">
        <h3 className="card-title">Sponsor</h3>
        <span className="text-xs text-muted">Bu mövsüm: {money(sponsor.earnedThisSeason)}</span>
      </div>

      {sponsor.isOpen ? (
        <>
          <p className="mb-3 text-xs text-muted">
            Üç təklif var. Seçim bir mövsümlükdür. {sponsor.deadline}. həftənin sonuna qədər seçməsəniz, sabit məbləğ
            avtomatik imzalanır.
          </p>
          <ul className="space-y-2">
            {sponsor.offers.map((offer) => (
              <li key={offer.deal} className="rounded-md bg-white/5 p-2.5">
                <div className="flex items-center justify-between gap-3">
                  <span className="text-sm font-medium">{offer.title}</span>
                  <button
                    type="button"
                    disabled={sign.isPending}
                    onClick={() => sign.mutate(offer.deal)}
                    className="rounded-md bg-chalk px-2.5 py-1 text-xs font-semibold text-[#0a0e13] transition hover:brightness-110 disabled:opacity-50"
                  >
                    İmzala · {money(offer.signingFee)}
                  </button>
                </div>
                <p className="mt-1 text-xs text-muted">{offer.description}</p>
              </li>
            ))}
          </ul>
        </>
      ) : (
        <div>
          <p className="text-sm font-medium">{sponsor.title}</p>
          {signed && <p className="mt-0.5 text-xs text-muted">{signed.description}</p>}
        </div>
      )}

      {sign.isError && (
        <div className="mt-3">
          <ErrorNote error={sign.error} />
        </div>
      )}
    </section>
  )
}

function StadiumCard({ seasonId, stadium }: { seasonId: string; stadium: Stadium }) {
  const queryClient = useQueryClient()
  const build = useMutation({
    mutationFn: () => clubApi.buildStand(seasonId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['club', seasonId] }),
  })

  const building = stadium.weeksLeft > 0
  const payback =
    stadium.nextCost !== null && stadium.seasonGain > 0
      ? Math.round((stadium.nextCost / stadium.seasonGain) * 10) / 10
      : null

  return (
    <section className="glass-card">
      <h3 className="mb-2.5 card-title">Stadion</h3>
      <dl className="space-y-1.5 text-sm">
        <div className="flex justify-between gap-3">
          <dt className="text-muted">Tikilmiş tribuna</dt>
          <dd className="font-bold tabular-nums">
            {stadium.stands} / {stadium.maxStands}
          </dd>
        </div>
        <div className="flex justify-between gap-3">
          <dt className="text-muted">Tutum</dt>
          <dd className="font-bold tabular-nums">
            {stadium.extraCapacityPercent > 0 ? `+${stadium.extraCapacityPercent}%` : 'başlanğıcdakı kimi'}
          </dd>
        </div>
        {building && (
          <div className="flex justify-between gap-3">
            <dt className="text-muted">Tikinti</dt>
            <dd className="font-bold text-draw tabular-nums">{stadium.weeksLeft} həftə qalıb</dd>
          </div>
        )}
        {stadium.nextCost !== null && !building && (
          <>
            <div className="flex justify-between gap-3">
              <dt className="text-muted">Növbəti tribuna</dt>
              <dd className="font-bold tabular-nums">{money(stadium.nextCost)}</dd>
            </div>
            <div className="flex justify-between gap-3">
              <dt className="text-muted">Mövsümə əlavə gəlir</dt>
              <dd className="font-bold text-win tabular-nums">+{money(stadium.seasonGain)}</dd>
            </div>
          </>
        )}
      </dl>

      {stadium.nextCost !== null && !building && (
        <button
          type="button"
          disabled={stadium.blocked !== null || build.isPending}
          onClick={() => build.mutate()}
          className="mt-3 w-full rounded bg-chalk px-3 py-1.5 text-sm font-semibold text-[#0a0e13] hover:bg-white disabled:cursor-not-allowed disabled:bg-white/5 disabled:text-muted"
        >
          Tribuna tik ({money(stadium.nextCost)})
        </button>
      )}
      {stadium.blocked && !building && stadium.nextCost !== null && (
        <p className="mt-1.5 text-xs text-loss">{stadium.blocked}</p>
      )}
      {build.isError && <ErrorNote error={build.error} />}

      <p className="mt-3 text-[0.7rem] text-muted">
        Hər tribuna stadionu 10% böyüdür, ev oyunlarının bilet gəliri də o qədər artır. Tikinti{' '}
        12 həftə çəkir, pul dərhal büdcədən çıxır.
        {payback !== null && ` Bu tribuna adi tamaşaçı ilə təxminən ${payback} mövsümə özünü ödəyir; kubok və Avropa oyunları bunu qısaldır.`}
      </p>
    </section>
  )
}

function BoardCard({ seasonId, board }: { seasonId: string; board: BoardState }) {
  const tone = board.confidence >= 60 ? 'bg-win' : board.confidence >= 30 ? 'bg-draw' : 'bg-loss'
  const onTarget = board.currentRank !== null && board.currentRank <= board.targetRank

  const queryClient = useQueryClient()
  const [answer, setAnswer] = useState<BudgetAnswer | null>(null)
  const ask = useMutation({
    mutationFn: () => clubApi.askForBudget(seasonId),
    onSuccess: (a) => {
      setAnswer(a)
      queryClient.invalidateQueries({ queryKey: ['club', seasonId] })
    },
  })

  return (
    <section className="glass-card">
      <h3 className="mb-2.5 card-title">İdarə heyəti</h3>
      <p className="text-sm">
        <span className="text-muted">Mövsüm hədəfi: </span>
        <span className="font-bold">{BOARD_GOAL_LABELS[board.goal]}</span>
      </p>
      {board.targetRank > 0 && (
        <p className="mt-1 text-sm text-muted">
          Lazım olan yer: 1–{board.targetRank}
          {board.currentRank !== null && (
            <>
              {' · '}İndiki yer:{' '}
              <span className={`font-bold ${onTarget ? 'text-win' : 'text-loss'}`}>
                {board.currentRank}
              </span>{' '}
              / {board.leagueSize}
            </>
          )}
        </p>
      )}

      <div className="mt-3">
        <div className="mb-1 flex justify-between text-xs">
          <span className="text-muted">Etimad</span>
          <span className="font-bold tabular-nums">{board.confidence}/100</span>
        </div>
        <div className="h-2 overflow-hidden rounded-full bg-white/10">
          <div className={`h-full ${tone}`} style={{ width: `${board.confidence}%` }} />
        </div>
      </div>

      <p className="mt-3 text-[0.7rem] text-muted">
        8-ci həftədən sonra idarə heyəti hər liqa turundan sonra cədvələ baxır: hədəfdə olsanız etimad
        bir az qalxır, hədəfdən bir yer aşağıda olsanız dəyişmir, daha aşağıda olsanız düşür. Qazanılan kubok
        etimadı artırır: ölkə kuboku +15, Avropa kubokları +20-dən +30-a qədər. Etimad 0-a düşsə
        və ya mövsüm sonunda 20-dən aşağı olsa, işdən çıxarılırsınız.
      </p>

      <div className="mt-3 border-t border-line/60 pt-3">
        <button
          type="button"
          disabled={!!board.budgetAskBlocked || ask.isPending}
          onClick={() => ask.mutate()}
          className="w-full rounded bg-chalk px-3 py-1.5 text-sm font-semibold text-[#0a0e13] hover:bg-white disabled:cursor-not-allowed disabled:bg-white/5 disabled:text-muted"
        >
          Transfer büdcəsi istə
        </button>
        {answer ? (
          <p className={`mt-1.5 text-xs ${answer.granted ? 'text-win' : 'text-loss'}`}>
            {answer.message}
            {answer.granted && ` Büdcəyə ${money(answer.amount)} əlavə olundu.`}
            {answer.confidenceChange !== 0 && ` Etimad ${answer.confidenceChange}.`}
          </p>
        ) : (
          board.budgetAskBlocked && <p className="mt-1.5 text-xs text-muted">{board.budgetAskBlocked}</p>
        )}
        {ask.isError && <ErrorNote error={ask.error} />}
        <p className="mt-1.5 text-[0.7rem] text-muted">
          Mövsümün hər yarısında bir dəfə. Etimad ən azı 60-dırsa və büdcə mənfidə deyilsə, idarə
          heyəti pul ayırır (80 və yuxarı olanda iki qat çox), amma istək etimadı 2 azaldır; rədd
          etsə, 5.
        </p>
      </div>
    </section>
  )
}

function ContractsCard({ seasonId, contracts }: { seasonId: string; contracts: Contract[] }) {
  const queryClient = useQueryClient()
  const [years, setYears] = useState<Record<string, number>>({})

  const renew = useMutation({
    mutationFn: ({ playerId, length }: { playerId: string; length: number }) =>
      clubApi.renew(seasonId, playerId, length),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['club', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['team'] })
    },
  })

  const expiring = contracts.filter((c) => c.contractYears <= 1).length

  return (
    <section className="glass-card">
      <div className="mb-2.5 flex flex-wrap items-end justify-between gap-2">
        <h3 className="card-title">Müqavilələr</h3>
        <p className="text-xs text-muted">
          {expiring > 0
            ? `${expiring} oyunçunun müqaviləsi bu mövsüm bitir. Yeniləməsəniz, mövsüm sonunda pulsuz gedəcəklər.`
            : 'Bu mövsüm heç kimin müqaviləsi bitmir.'}
        </p>
      </div>

      {renew.isError && <ErrorNote error={renew.error} />}

      <div className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="text-xs text-muted uppercase">
            <tr>
              <th className="px-3 py-2 text-left font-medium">Oyunçu</th>
              <th className="px-2 py-2 text-left font-medium">Mövqe</th>
              <th className="px-2 py-2 text-right font-medium">Yaş</th>
              <th className="px-2 py-2 text-right font-medium">Reytinq</th>
              <th className="px-2 py-2 text-left font-medium">Əhval</th>
              <th className="px-2 py-2 text-right font-medium">Maaş / həftə</th>
              <th className="px-2 py-2 text-right font-medium">Müqavilə</th>
              <th className="px-3 py-2 text-right font-medium">Yeniləmə</th>
            </tr>
          </thead>
          <tbody>
            {contracts.map((c) => {
              // A new deal must run past the one he is on.
              const lengths = Array.from({ length: c.maxYears }, (_, i) => i + 1).filter(
                (n) => n + 1 > c.contractYears,
              )
              const preferred = Math.min(3, c.maxYears)
              const length =
                years[c.playerId] ?? (lengths.includes(preferred) ? preferred : lengths[0])
              const lastYear = c.contractYears <= 1

              return (
                <tr
                  key={c.playerId}
                  className={`border-t border-line/60 ${lastYear ? 'bg-loss/5' : ''}`}
                >
                  <td className="px-3 py-2 font-medium">
                    <span className="flex items-center gap-2.5">
                      <PlayerAvatar name={c.name} position={c.position} size="xs" />
                      {c.name}
                    </span>
                  </td>
                  <td className="px-2 py-2">
                    <PositionBadge position={c.position} />
                  </td>
                  <td className="px-2 py-2 text-right tabular-nums">{c.age}</td>
                  <td className="px-2 py-2 text-right font-bold tabular-nums">{c.overall}</td>
                  <td className={`px-2 py-2 text-xs ${TONE_TEXT[moraleTone(c.morale)]}`}>
                    {moraleLabel(c.morale)}
                  </td>
                  <td className="px-2 py-2 text-right tabular-nums">{money(c.wage)}</td>
                  <td
                    className={`px-2 py-2 text-right tabular-nums ${lastYear ? 'font-bold text-loss' : ''}`}
                  >
                    {lastYear ? 'Son ili' : `${c.contractYears} il`}
                  </td>
                  <td className="px-3 py-2">
                    {lengths.length === 0 ? (
                      <span className="block text-right text-xs text-muted">—</span>
                    ) : c.willTalk ? (
                      <div className="flex items-center justify-end gap-1.5">
                        <span className="text-[0.7rem] text-muted" title="İstədiyi həftəlik maaş">
                          {money(c.demand)}
                        </span>
                        <select
                          aria-label={`${c.name} üçün müqavilə müddəti`}
                          value={length}
                          onChange={(e) =>
                            setYears((y) => ({ ...y, [c.playerId]: Number(e.target.value) }))
                          }
                          className="rounded border border-line bg-panel px-1 py-0.5 text-xs"
                        >
                          {lengths.map((n) => (
                            <option key={n} value={n}>
                              +{n} il
                            </option>
                          ))}
                        </select>
                        <button
                          type="button"
                          disabled={renew.isPending}
                          onClick={() => renew.mutate({ playerId: c.playerId, length })}
                          className="rounded bg-chalk px-2 py-0.5 text-xs font-semibold text-[#0a0e13] hover:bg-white disabled:cursor-not-allowed disabled:bg-white/5 disabled:text-muted"
                        >
                          Yenilə
                        </button>
                      </div>
                    ) : (
                      <span
                        className="block text-right text-xs text-loss"
                        title={
                          c.transferRequested
                            ? 'Klubdan getmək istəyir: yeni müqavilə imzalamır'
                            : 'Əhvalı çox pisdir: yeni müqavilə istəmir'
                        }
                      >
                        {c.transferRequested ? 'Getmək istəyir' : 'Danışmır'}
                      </span>
                    )}
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
      <p className="mt-3 text-[0.7rem] text-muted">
        Müqavilə indiki mövsümdən sonra seçdiyiniz qədər il uzanır. Əhvalı 50-dən aşağı olan oyunçu
        15% artıq maaş istəyir, 35-dən aşağı olan isə ümumiyyətlə danışmır. 34 yaşdan böyüklər yalnız
        1 illik müqavilə imzalayır.
      </p>
    </section>
  )
}
