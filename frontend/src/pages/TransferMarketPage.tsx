import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'

import { loanApi, scoutingApi, transferApi } from '@/api/endpoints'
import { Shell } from '@/components/Shell'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { CompareModal } from '@/components/transfers/CompareModal'
import { LoanOutcome, useLoanRefresh } from '@/components/transfers/LoanPanel'
import { OfferModal } from '@/components/transfers/OfferModal'
import { ScoutingPanel } from '@/components/transfers/ScoutingPanel'
import { WindowBanner } from '@/components/transfers/WindowBanner'
import { PositionBadge } from '@/components/ui/Badge'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { money } from '@/lib/money'
import { ESTIMATE_NOTE, shownRating } from '@/lib/scouting'
import {
  OfferStatus,
  Position,
  ROLE_LABELS,
  type LoanResult,
  type MarketPlayer,
  type MarketQuery,
  type TransferOffer,
} from '@/types'
import { PlayerAvatar } from '@/components/ui/PlayerAvatar'

const POSITION_FILTERS: { label: string; value: Position | undefined }[] = [
  { label: 'Hamısı', value: undefined },
  { label: 'Qapıçı', value: Position.GK },
  { label: 'Müdafiə', value: Position.DEF },
  { label: 'Yarımmüdafiə', value: Position.MID },
  { label: 'Hücum', value: Position.FWD },
]

export function TransferMarketPage() {
  const { seasonId = '' } = useParams()
  const queryClient = useQueryClient()

  const [filters, setFilters] = useState<MarketQuery>({ take: 60 })
  const [search, setSearch] = useState('')
  const [bidding, setBidding] = useState<MarketPlayer | null>(null)
  const [comparing, setComparing] = useState<MarketPlayer | null>(null)
  const [outcome, setOutcome] = useState<TransferOffer | null>(null)

  const window = useQuery({
    queryKey: ['transfer-window', seasonId],
    queryFn: () => transferApi.window(seasonId),
  })

  const market = useQuery({
    queryKey: ['transfer-market', seasonId, filters],
    queryFn: () => transferApi.market(seasonId, filters),
  })

  const offer = useMutation({
    mutationFn: (amount: number) =>
      transferApi.makeOffer(seasonId, { playerId: bidding!.id, amount }),
    onSuccess: (result) => {
      setBidding(null)
      setOutcome(result)

      // A signing changes the budget, the squad and the market all at once.
      queryClient.invalidateQueries({ queryKey: ['transfer-window', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['transfer-market', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['transfer-offers', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['teams', seasonId] })
    },
  })

  const refreshLoans = useLoanRefresh(seasonId)
  const [loanResult, setLoanResult] = useState<LoanResult | null>(null)

  const borrow = useMutation({
    mutationFn: (playerId: string) => loanApi.borrow(seasonId, playerId),
    onSuccess: (result) => {
      setLoanResult(result)
      if (result.agreed) refreshLoans()
    },
    onError: (error) => setLoanResult({ agreed: false, message: (error as Error).message }),
  })

  const shortlist = useQuery({
    queryKey: ['shortlist', seasonId],
    queryFn: () => transferApi.shortlist(seasonId),
  })
  const [watchError, setWatchError] = useState<string | null>(null)

  const watch = useMutation({
    mutationFn: ({ playerId, on }: { playerId: string; on: boolean }) =>
      transferApi.setShortlisted(seasonId, playerId, on),
    onSuccess: (ids) => {
      setWatchError(null)
      queryClient.setQueryData(['shortlist', seasonId], ids)
      queryClient.invalidateQueries({ queryKey: ['transfer-market', seasonId] })
    },
    onError: (error) => setWatchError((error as Error).message),
  })

  const [scoutError, setScoutError] = useState<string | null>(null)

  const scout = useMutation({
    mutationFn: (playerId: string) => scoutingApi.send(seasonId, playerId),
    onSuccess: () => {
      setScoutError(null)
      queryClient.invalidateQueries({ queryKey: ['transfer-market', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['scouting', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['transfer-window', seasonId] })
    },
    onError: (error) => setScoutError((error as Error).message),
  })

  const apply = (next: Partial<MarketQuery>) => setFilters((old) => ({ ...old, ...next }))

  if (window.isPending) {
    return (
      <Shell wide>
        <Spinner />
      </Shell>
    )
  }

  if (window.isError) {
    return (
      <Shell wide>
        <h2 className="page-title mb-6">Transfer bazarı</h2>
        <ErrorNote error={window.error} />
        <p className="mt-3 text-sm text-muted">
          Transfer üçün idarə etdiyiniz klub olmalıdır.{' '}
          <Link to={`/seasons/${seasonId}`} className="text-accent hover:underline">
            İdarə panelinə qayıt
          </Link>
        </p>
      </Shell>
    )
  }

  const state = window.data!

  return (
    <Shell wide>
      <header className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <h2 className="page-title">Transfer bazarı</h2>
        <Link
          to={`/seasons/${seasonId}/transfers/offers`}
          className="rounded-lg border border-line px-4 py-2 text-sm text-muted transition-colors hover:text-ink"
        >
          Təkliflər
        </Link>
      </header>

      <WindowBanner state={state} />

      {outcome && <OfferOutcome offer={outcome} onDismiss={() => setOutcome(null)} />}
      {loanResult && <LoanOutcome result={loanResult} onDismiss={() => setLoanResult(null)} />}
      {watchError && (
        <LoanOutcome result={{ agreed: false, message: watchError }} onDismiss={() => setWatchError(null)} />
      )}
      {scoutError && (
        <LoanOutcome result={{ agreed: false, message: scoutError }} onDismiss={() => setScoutError(null)} />
      )}

      <ScoutingPanel seasonId={seasonId} />

      <div className="mb-4 flex flex-wrap items-end gap-3">
        <div className="flex flex-wrap gap-1.5">
          {POSITION_FILTERS.map((option) => (
            <button
              key={option.label}
              type="button"
              onClick={() => apply({ position: option.value })}
              className={`rounded-lg border px-3 py-1.5 text-sm transition-colors ${
                filters.position === option.value
                  ? 'border-violet bg-violet/15 text-ink'
                  : 'border-line text-muted hover:text-ink'
              }`}
            >
              {option.label}
            </button>
          ))}
          <button
            type="button"
            aria-pressed={Boolean(filters.shortlisted)}
            onClick={() => apply({ shortlisted: filters.shortlisted ? undefined : true })}
            className={`flex items-center gap-1.5 rounded-lg border px-3 py-1.5 text-sm transition-colors ${
              filters.shortlisted
                ? 'border-violet bg-violet/15 text-ink'
                : 'border-line text-muted hover:text-ink'
            }`}
          >
            <Star filled={Boolean(filters.shortlisted)} />
            İzlədiklərim
            {(shortlist.data?.length ?? 0) > 0 && (
              <span className="font-mono text-xs text-muted">{shortlist.data!.length}</span>
            )}
          </button>
        </div>

        <form
          className="min-w-44 flex-1"
          onSubmit={(event) => {
            event.preventDefault()
            apply({ search: search.trim() || undefined })
          }}
        >
          <input
            type="search"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            onBlur={() => apply({ search: search.trim() || undefined })}
            placeholder="Oyunçu adı"
            className="w-full rounded-lg border border-line bg-panel px-3 py-2 text-sm outline-none placeholder:text-muted/60 focus:border-violet"
          />
        </form>

        <NumberFilter
          label="Min reytinq"
          value={filters.minOverall}
          onChange={(value) => apply({ minOverall: value })}
        />
        <NumberFilter
          label="Maks yaş"
          value={filters.maxAge}
          onChange={(value) => apply({ maxAge: value })}
        />

        <button
          type="button"
          onClick={() => apply({ maxPrice: filters.maxPrice ? undefined : state.budget })}
          className={`rounded-lg border px-3 py-2 text-sm transition-colors ${
            filters.maxPrice
              ? 'border-violet bg-violet/15 text-ink'
              : 'border-line text-muted hover:text-ink'
          }`}
        >
          Büdcəmə uyğun
        </button>
      </div>

      {market.isPending && <Spinner />}
      {market.isError && <ErrorNote error={market.error} />}

      {market.data?.length === 0 && (
        <EmptyNote>
          {filters.shortlisted
            ? 'İzləmə siyahınızda bu şərtlərə uyğun oyunçu yoxdur. Oyunçunun kartındakı ulduzla onu siyahıya əlavə edin.'
            : 'Bu şərtlərə uyğun oyunçu tapılmadı.'}
        </EmptyNote>
      )}

      {market.data && market.data.length > 0 && (
        <ul className="grid grid-cols-1 gap-2.5 md:grid-cols-2 xl:grid-cols-3">
          {market.data.map((player) => (
            <li key={player.id}>
              <MarketCard
                player={player}
                canBid={state.isOpen}
                onBid={() => setBidding(player)}
                onBorrow={() => borrow.mutate(player.id)}
                borrowing={borrow.isPending && borrow.variables === player.id}
                onScout={() => scout.mutate(player.id)}
                scouting={scout.isPending && scout.variables === player.id}
                onCompare={() => setComparing(player)}
                onWatch={() => watch.mutate({ playerId: player.id, on: !player.isShortlisted })}
                watching={watch.isPending && watch.variables?.playerId === player.id}
              />
            </li>
          ))}
        </ul>
      )}

      <CompareModal seasonId={seasonId} target={comparing} onClose={() => setComparing(null)} />

      <OfferModal
        player={bidding}
        budget={state.budget}
        onClose={() => setBidding(null)}
        onSubmit={(amount) => offer.mutate(amount)}
        pending={offer.isPending}
        error={offer.error}
      />
    </Shell>
  )
}

function MarketCard({
  player,
  canBid,
  onBid,
  onBorrow,
  borrowing,
  onScout,
  scouting,
  onCompare,
  onWatch,
  watching,
}: {
  player: MarketPlayer
  canBid: boolean
  onBid: () => void
  onBorrow: () => void
  borrowing: boolean
  onScout: () => void
  scouting: boolean
  onCompare: () => void
  onWatch: () => void
  watching: boolean
}) {
  // Only a young player can be asked for on loan; his club answers when asked.
  const canBorrow = canBid && player.loanBlock === null
  // A player already bid for, or one his club will not sell, is shown with the
  // reason rather than hidden: a manager wants to know who is out of reach.
  const blocked = player.hasPendingOffer
    ? 'Təklifiniz gözləyir'
    : !canBid
      ? 'Pəncərə bağlıdır'
      : player.unavailable

  return (
    <article className="glass-card flex h-full flex-col gap-3">
      <div className="flex items-start gap-3">
        <span className="relative">
          <PlayerAvatar name={player.name} position={player.position} size="lg" />
          <span className="absolute -right-1 -bottom-1">
            <TeamCrest name={player.teamName} logoUrl={player.teamLogoUrl} size="xs" />
          </span>
        </span>

        <div className="min-w-0 flex-1">
          <p className="truncate font-semibold">{player.name}</p>
          <div className="mt-1 flex flex-wrap items-center gap-1.5 text-[0.7rem] text-muted">
            <PositionBadge position={player.position} />
            <span className="rounded border border-line px-1 tracking-wide">
              {ROLE_LABELS[player.role]}
            </span>
            <span>{player.age} yaş</span>
          </div>
          <p className="mt-0.5 truncate text-[0.7rem] text-muted">{player.teamName}</p>
          <button
            type="button"
            onClick={onCompare}
            className="mt-1 text-[0.7rem] text-accent hover:underline"
          >
            Heyətimlə müqayisə et
          </button>
        </div>

        <button
          type="button"
          onClick={onWatch}
          disabled={watching}
          aria-pressed={Boolean(player.isShortlisted)}
          aria-label={player.isShortlisted ? 'İzləmə siyahısından çıxar' : 'İzləmə siyahısına əlavə et'}
          title={player.isShortlisted ? 'İzləmə siyahısından çıxar' : 'İzləmə siyahısına əlavə et'}
          className={`shrink-0 rounded-[4px] p-1 transition-colors disabled:opacity-50 ${
            player.isShortlisted ? 'text-draw' : 'text-muted hover:text-ink'
          }`}
        >
          <Star filled={Boolean(player.isShortlisted)} />
        </button>

        <div className="shrink-0 text-right">
          <div className="text-2xl leading-none font-pitch font-black" title={player.isEstimate ? ESTIMATE_NOTE : undefined}>
            {shownRating(player)}
          </div>
          <div className="text-[0.6rem] tracking-wide text-muted uppercase">
            {player.isEstimate ? 'təxmini' : 'OVR'}
          </div>
        </div>
      </div>

      {player.isEstimate &&
        (player.scoutDueWeek ? (
          <p className="text-[0.7rem] text-muted">Skaut yoldadır · hesabat {player.scoutDueWeek}. həftədə</p>
        ) : (
          <button
            type="button"
            onClick={onScout}
            disabled={scouting}
            className="self-start rounded-md border border-line px-2.5 py-1 text-[0.7rem] text-muted transition-colors hover:text-ink disabled:opacity-50"
          >
            {scouting ? 'Göndərilir…' : 'Skaut göndər'}
          </button>
        ))}

      <div className="mt-auto flex items-center justify-between gap-3 border-t border-line/60 pt-3">
        <div>
          <div className="text-[0.65rem] text-muted">Bazar dəyəri</div>
          <div className="font-bold">{money(player.value)}</div>
          {player.wageAtYourClub > 0 && (
            <div className="text-[0.65rem] text-muted">
              Maaş: {money(player.wageAtYourClub)}/həftə
            </div>
          )}
        </div>

        <div className="flex flex-col items-end gap-1.5">
        <button
          type="button"
          onClick={onBid}
          disabled={Boolean(blocked)}
          title={blocked ?? undefined}
          className="rounded-[5px] bg-chalk px-4 py-2 text-sm font-semibold text-[#0a0e13] transition-colors hover:bg-white disabled:cursor-not-allowed disabled:bg-white/5 disabled:text-muted"
        >
          {blocked ? 'Mümkün deyil' : 'Təklif ver'}
        </button>
        {canBorrow && (
          <button
            type="button"
            onClick={onBorrow}
            disabled={borrowing}
            title="Mövsümün sonunadək, haqqsız; maaşını siz ödəyirsiniz"
            className="rounded-lg border border-violet px-3 py-1 text-xs font-semibold text-ink transition-colors hover:bg-violet/15 disabled:opacity-50"
          >
            {borrowing ? 'Soruşulur…' : 'İcarəyə götür'}
          </button>
        )}
        </div>
      </div>

      {blocked && <p className="text-[0.7rem] text-muted">{blocked}</p>}
    </article>
  )
}

/** What came of a bid, which the selling club answers straight away. */
function OfferOutcome({
  offer,
  onDismiss,
}: {
  offer: TransferOffer
  onDismiss: () => void
}) {
  const signed = offer.status === OfferStatus.Accepted

  return (
    <p
      className={`mb-4 flex flex-wrap items-center gap-2 rounded-lg border px-4 py-3 text-sm ${
        signed ? 'border-win/30 bg-win/10 text-win' : 'border-draw/30 bg-draw/10 text-draw'
      }`}
    >
      <span className="font-semibold">{offer.playerName}</span>
      <span>
        {signed
          ? `${money(offer.amount)} müqabilində komandanıza qoşuldu.`
          : (offer.responseReason ?? 'Təklif rədd edildi.')}
      </span>
      <button
        type="button"
        onClick={onDismiss}
        className="ml-auto text-xs text-muted underline hover:text-ink"
      >
        bağla
      </button>
    </p>
  )
}

function NumberFilter({
  label,
  value,
  onChange,
}: {
  label: string
  value: number | undefined
  onChange: (value: number | undefined) => void
}) {
  return (
    <label className="text-sm">
      <span className="mb-1 block text-[0.7rem] text-muted">{label}</span>
      <input
        type="number"
        value={value ?? ''}
        onChange={(event) => {
          const next = Number(event.target.value)
          onChange(event.target.value === '' || !Number.isFinite(next) ? undefined : next)
        }}
        className="w-24 rounded-lg border border-line bg-panel px-3 py-2 text-sm outline-none focus:border-violet"
      />
    </label>
  )
}

/** The watch-list mark: hollow until the player is on the list. */
function Star({ filled }: { filled: boolean }) {
  return (
    <svg
      aria-hidden
      viewBox="0 0 24 24"
      className="size-4"
      fill={filled ? 'currentColor' : 'none'}
      stroke="currentColor"
      strokeWidth="1.8"
      strokeLinejoin="round"
    >
      <path d="M12 3.5l2.6 5.3 5.9.9-4.25 4.1 1 5.85L12 16.9l-5.25 2.75 1-5.85L3.5 9.7l5.9-.9z" />
    </svg>
  )
}
