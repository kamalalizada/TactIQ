import { Modal } from '@/components/ui/Modal'
import { BOARD_GOAL_LABELS } from '@/lib/board'
import { money } from '@/lib/money'
import type {
  BoardVerdict,
  Development,
  Released,
  Retirement,
  SeasonRecord,
  SeasonRollover,
  YearResult,
  YearReview,
  YearStar,
} from '@/types'

/**
 * What a year did, shown as the next one begins.
 *
 * This is the one moment a manager sees his squad change without having chosen
 * it: a defender has retired, a nineteen-year-old has grown into the side, and
 * the player he built the team around has started to slow down. Reading it is
 * how he decides what the summer needs to be about.
 */
export function RolloverModal({
  summary,
  onClose,
}: {
  summary: SeasonRollover | null
  onClose: () => void
}) {
  if (!summary) return null

  const won = summary.records.filter((record) => record.userWon)

  return (
    <Modal
      open
      wide
      title={`${summary.year}. mövsüm bitdi`}
      onClose={onClose}
      footer={
        <button
          type="button"
          onClick={onClose}
          className="rounded-[5px] bg-chalk px-5 py-2 text-sm font-semibold text-[#0a0e13] transition-colors hover:bg-white"
        >
          {summary.nextYear}. mövsümə başla
        </button>
      }
    >
      {won.length > 0 && (
        <p className="mb-4 rounded-lg border border-win/30 bg-win/10 px-4 py-3 text-sm font-semibold text-win">
          🏆 {won.map((record) => record.competitionName).join(', ')} çempionusunuz!
        </p>
      )}

      {summary.review && <YearReviewCard review={summary.review} />}

      {summary.board && <BoardVerdictNote verdict={summary.board} />}

      <section className="mb-5">
        <h3 className="mb-2 card-title">Yekun cədvəllər</h3>
        <ul className="space-y-1">
          {summary.records.map((record) => (
            <li key={record.competitionName}>
              <FinalTableRow record={record} />
            </li>
          ))}
        </ul>
      </section>

      <div className="grid grid-cols-1 gap-5 sm:grid-cols-2">
        <Column
          title="İrəli gedənlər"
          empty="Bu mövsüm heç kim irəliləmədi."
          items={summary.improved}
          render={(player) => <DevelopmentRow player={player} />}
        />

        <Column
          title="Geri gedənlər"
          empty="Heç kim geriləmədi."
          items={summary.declined}
          render={(player) => <DevelopmentRow player={player} />}
        />
      </div>

      {summary.released && summary.released.length > 0 && (
        <section className="mt-5">
          <h3 className="mb-2 card-title">Müqaviləsi bitib gedənlər</h3>
          <ul className="space-y-1">
            {summary.released.map((player) => (
              <li key={player.name}>
                <ReleasedRow player={player} />
              </li>
            ))}
          </ul>
        </section>
      )}

      {summary.retired.length > 0 && (
        <section className="mt-5">
          <h3 className="mb-2 card-title">Karyerasını bitirənlər</h3>
          <ul className="space-y-1">
            {summary.retired.map((player) => (
              <li key={player.name}>
                <RetirementRow player={player} />
              </li>
            ))}
          </ul>
        </section>
      )}
    </Modal>
  )
}

function FinalTableRow({ record }: { record: SeasonRecord }) {
  return (
    <div
      className={`flex flex-wrap items-center gap-x-2 gap-y-0.5 rounded-lg border px-3 py-2 text-sm ${
        record.userWon ? 'border-win/30 bg-win/10' : 'border-line'
      }`}
    >
      <span className="font-medium">{record.competitionName}</span>
      <span className="text-muted">{record.championTeamName ?? '—'}</span>

      {record.userRank !== null && (
        <span className="ml-auto text-muted">
          Siz <span className="font-bold text-ink">{record.userRank}.</span> yer
          {record.userPoints !== null && ` · ${record.userPoints} xal`}
        </span>
      )}

      {record.userBudget !== null && (
        <span className="w-20 text-right text-[0.7rem] text-muted">
          {money(record.userBudget)}
        </span>
      )}
    </div>
  )
}

function DevelopmentRow({ player }: { player: Development }) {
  const delta = player.after - player.before
  const rising = delta > 0

  return (
    <div className="flex items-center gap-2 rounded-lg border border-line px-3 py-1.5 text-sm">
      <span className="min-w-0 flex-1 truncate">{player.name}</span>
      <span className="shrink-0 text-[0.7rem] text-muted">{player.age} yaş</span>
      <span className="shrink-0 text-muted">{player.before}</span>
      <span aria-hidden className="shrink-0 text-muted">
        →
      </span>
      <span className={`shrink-0 font-bold ${rising ? 'text-win' : 'text-loss'}`}>
        {player.after}
      </span>
      <span className={`w-8 shrink-0 text-right text-[0.7rem] ${rising ? 'text-win' : 'text-loss'}`}>
        {rising ? '+' : ''}
        {delta}
      </span>
    </div>
  )
}

function RetirementRow({ player }: { player: Retirement }) {
  return (
    <div className="flex flex-wrap items-center gap-x-2 gap-y-0.5 rounded-lg border border-line px-3 py-1.5 text-sm">
      <span className="font-medium">{player.name}</span>
      <span className="text-[0.7rem] text-muted">
        {player.age} yaş · {player.overall} OVR
      </span>

      {player.replacedBy && (
        <span className="ml-auto text-[0.7rem] text-muted">
          Akademiyadan <span className="text-ink">{player.replacedBy}</span>
        </span>
      )}
    </div>
  )
}

function Column<T>({
  title,
  empty,
  items,
  render,
}: {
  title: string
  empty: string
  items: T[]
  render: (item: T) => React.ReactNode
}) {
  return (
    <section>
      <h3 className="mb-2 card-title">{title}</h3>

      {items.length === 0 ? (
        <p className="text-sm text-muted">{empty}</p>
      ) : (
        <ul className="space-y-1">
          {items.map((item, index) => (
            <li key={index}>{render(item)}</li>
          ))}
        </ul>
      )}
    </section>
  )
}

/** The manager's year at a glance: the record, the results that stood out, his best players and milestones. */
function YearReviewCard({ review }: { review: YearReview }) {
  return (
    <section className="mb-5 rounded-lg border border-line/60 bg-bg/40 p-4">
      <h3 className="mb-1 card-title">İliniz: {review.clubName}</h3>
      <p className="mb-3 text-sm text-muted">
        {review.played} matç · {review.won} qələbə · {review.drawn} heç-heçə · {review.lost} məğlubiyyət · qollar{' '}
        {review.goalsFor}–{review.goalsAgainst}
      </p>

      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <ReviewLine label="Ən yaxşı qələbə" empty="Qələbə olmadı.">
          {review.bestWin && <ResultText result={review.bestWin} />}
        </ReviewLine>
        <ReviewLine label="Ən ağır məğlubiyyət" empty="Məğlubiyyət olmadı.">
          {review.worstDefeat && <ResultText result={review.worstDefeat} />}
        </ReviewLine>
        <ReviewLine label="İlin oyunçusu" empty="Kifayət qədər oynayan yoxdur.">
          {review.playerOfTheYear && <StarText star={review.playerOfTheYear} />}
        </ReviewLine>
        <ReviewLine label="Bombardir" empty="Qol vuran olmadı.">
          {review.topScorer && <StarText star={review.topScorer} />}
        </ReviewLine>
      </div>

      {review.achievements.length > 0 && (
        <div className="mt-3">
          <p className="mb-1 text-xs font-semibold uppercase text-muted">Bu il qazanılan nailiyyətlər</p>
          <ul className="flex flex-wrap gap-2">
            {review.achievements.map((a) => (
              <li
                key={a.kind}
                title={a.description}
                className="rounded border border-win/30 bg-win/10 px-2 py-0.5 text-xs font-medium text-win"
              >
                ◆ {a.title}
              </li>
            ))}
          </ul>
        </div>
      )}
    </section>
  )
}

function ReviewLine({ label, empty, children }: { label: string; empty: string; children: React.ReactNode }) {
  return (
    <div>
      <p className="text-xs text-muted">{label}</p>
      <div className="text-sm">{children || <span className="text-muted">{empty}</span>}</div>
    </div>
  )
}

function ResultText({ result }: { result: YearResult }) {
  return (
    <>
      <span className="font-semibold tabular-nums">
        {result.goalsFor}–{result.goalsAgainst}
      </span>{' '}
      · {result.opponentName} ilə {result.home ? 'evdə' : 'səfərdə'}
      <span className="text-muted">
        {' '}
        · {result.competitionName}, {result.week}. həftə
      </span>
    </>
  )
}

function StarText({ star }: { star: YearStar }) {
  return (
    <>
      <span className="font-semibold">{star.name}</span>
      <span className="text-muted">
        {' '}
        · {star.appearances} matç · {star.goals} qol · {star.assists} ötürmə
        {star.averageRating !== null && ` · orta reytinq ${star.averageRating.toFixed(2)}`}
      </span>
    </>
  )
}

/** What the board made of the year: the goal, the finish, and whether the manager stays. */
function BoardVerdictNote({ verdict }: { verdict: BoardVerdict }) {
  const tone = verdict.dismissed
    ? 'border-loss/30 bg-loss/10 text-loss'
    : verdict.met
      ? 'border-win/30 bg-win/10 text-win'
      : 'border-draw/30 bg-draw/10 text-draw'

  return (
    <section className={`mb-4 rounded-lg border px-4 py-3 text-sm ${tone}`}>
      <p className="font-semibold">
        {verdict.dismissed
          ? `${verdict.clubName} idarə heyəti sizi işdən çıxardı.`
          : verdict.met
            ? 'İdarə heyəti razıdır: hədəfə çatdınız.'
            : 'Hədəfə çatmadınız, amma idarə heyəti sizə bir şans da verir.'}
      </p>
      <p className="mt-1 text-ink/80">
        Hədəf: {BOARD_GOAL_LABELS[verdict.goal]} (1–{verdict.targetRank})
        {verdict.finishedRank !== null && ` · Tutduğunuz yer: ${verdict.finishedRank}`}
        {` · Etimad: ${verdict.confidence}/100`}
      </p>
      {!verdict.dismissed && verdict.nextTargetRank > 0 && (
        <p className="mt-1 text-ink/80">
          Yeni mövsümün hədəfi: {BOARD_GOAL_LABELS[verdict.nextGoal]} (1–{verdict.nextTargetRank})
        </p>
      )}
      {verdict.dismissed && (
        <p className="mt-1 text-ink/80">Save davam edir: "Klub" bölməsindən yeni klub seçin.</p>
      )}
    </section>
  )
}

function ReleasedRow({ player }: { player: Released }) {
  return (
    <div className="flex flex-wrap items-center gap-x-2 gap-y-0.5 rounded-lg border border-line px-3 py-1.5 text-sm">
      <span className="font-medium">{player.name}</span>
      <span className="text-[0.7rem] text-muted">
        {player.age} yaş · {player.overall}
      </span>
      <span className="ml-auto text-muted">
        {player.toTeamName ? `→ ${player.toTeamName} (pulsuz)` : 'Karyerasını bitirdi'}
      </span>
    </div>
  )
}
