import { useQuery } from '@tanstack/react-query'
import { NavLink } from 'react-router-dom'

import { newsApi, seasonApi, transferApi } from '@/api/endpoints'
import { Icon, type IconName } from '@/components/ui/Icon'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { auth } from '@/lib/auth'
import { money } from '@/lib/money'
import { useActiveSeason } from '@/lib/useActiveSeason'

type Item = {
  label: string
  icon: IconName
  to: (seasonId?: string) => string
  needsSeason?: boolean
  /** Matches the path exactly, so a parent route is not lit on its children. */
  end?: boolean
  /** Shows the count of unread news beside the label. */
  showsUnread?: boolean
}

/** The menu in the groups a manager thinks in: the week, the club, the competitions, the career. */
const GROUPS: { title: string; items: Item[] }[] = [
  {
    title: 'Oyun',
    items: [
      { label: 'İdarə Paneli', icon: 'dashboard', to: (id) => (id ? `/seasons/${id}` : '/'), needsSeason: true, end: true },
      { label: 'Xəbərlər', icon: 'news', to: (id) => `/seasons/${id}/news`, needsSeason: true, showsUnread: true },
    ],
  },
  {
    title: 'Klub',
    items: [
      { label: 'Heyət', icon: 'squad', to: (id) => `/seasons/${id}/squad`, needsSeason: true },
      { label: 'Klub', icon: 'club', to: (id) => `/seasons/${id}/club`, needsSeason: true },
      { label: 'Transfer', icon: 'transfer', to: (id) => `/seasons/${id}/transfers`, needsSeason: true },
    ],
  },
  {
    title: 'Yarışlar',
    items: [
      { label: 'Liqa', icon: 'table', to: (id) => `/seasons/${id}/table`, needsSeason: true },
      // Older saves see their post-season cup here; the page falls back to it.
      { label: 'Avropa', icon: 'europe', to: (id) => `/seasons/${id}/europe`, needsSeason: true },
      { label: 'Kubok', icon: 'cup', to: (id) => `/seasons/${id}/cups`, needsSeason: true },
      { label: 'Statistika', icon: 'stats', to: (id) => `/seasons/${id}/statistics`, needsSeason: true },
      { label: 'Komandalar', icon: 'teams', to: (id) => `/seasons/${id}/teams`, needsSeason: true },
    ],
  },
  {
    title: 'Karyera',
    items: [
      { label: 'Karyera', icon: 'career', to: (id) => `/seasons/${id}/career`, needsSeason: true },
      { label: 'Tarix', icon: 'history', to: (id) => `/seasons/${id}/history`, needsSeason: true },
      { label: 'Ayarlar', icon: 'settings', to: (id) => `/seasons/${id}/settings`, needsSeason: true },
      { label: 'Mövsümlər', icon: 'seasons', to: () => '/', end: true },
    ],
  },
]

export function Sidebar({ onNavigate }: { onNavigate?: () => void }) {
  const activeSeasonId = useActiveSeason()

  const unread = useQuery({
    queryKey: ['news-unread', activeSeasonId],
    queryFn: () => newsApi.get(activeSeasonId!, 1),
    enabled: Boolean(activeSeasonId),
    select: (feed) => feed.unread,
  }).data ?? 0

  // The managed club, read from the caches the pages already fill.
  const season = useQuery({
    queryKey: ['season', activeSeasonId],
    queryFn: () => seasonApi.get(activeSeasonId!),
    enabled: Boolean(activeSeasonId),
  }).data
  const club = useQuery({
    queryKey: ['teams', activeSeasonId],
    queryFn: () => seasonApi.teams(activeSeasonId!),
    enabled: Boolean(activeSeasonId && season?.userTeamId),
    select: (teams) => teams.find((team) => team.id === season?.userTeamId),
  }).data
  const budget = useQuery({
    queryKey: ['transfer-window', activeSeasonId],
    queryFn: () => transferApi.window(activeSeasonId!),
    enabled: Boolean(activeSeasonId && season?.userTeamId),
    retry: false,
    select: (state) => state.budget,
  }).data

  return (
    <div className="flex h-full flex-col border-r border-line/80 bg-[#0a0e14]">
      <div className="flex items-center gap-3 px-5 pt-6 pb-6">
        <Mark />
        <span className="leading-none">
          <span className="block font-pitch text-[1.55rem] font-black tracking-[0.03em] uppercase">
            Tact<span className="text-accent">IQ</span>
          </span>
          <span className="mt-1 block font-mono text-[0.56rem] tracking-[0.22em] text-muted uppercase">
            Futbol menecer oyunu
          </span>
        </span>
      </div>

      {club && activeSeasonId && (
        <NavLink
          to={`/seasons/${activeSeasonId}/club`}
          onClick={onNavigate}
          className="group mx-5 mb-5 flex items-center gap-3 border-y border-line/80 py-4"
        >
          <TeamCrest name={club.name} logoUrl={club.logoUrl} size="md" />
          <span className="min-w-0 flex-1">
            <span className="block truncate font-pitch text-[1.05rem] leading-tight font-bold tracking-[0.02em] uppercase transition-colors group-hover:text-accent">
              {club.name}
            </span>
            {budget !== undefined && (
              <span className="mt-0.5 flex items-baseline gap-1.5 font-mono text-[0.62rem] tracking-[0.08em] text-muted uppercase">
                Büdcə
                <span className="font-semibold text-ink">{money(budget)}</span>
              </span>
            )}
          </span>
        </NavLink>
      )}

      <nav aria-label="Əsas menyu" className="scroll-list flex-1 space-y-6 px-3 pb-4">
        {GROUPS.map((group) => (
          <div key={group.title}>
            <p className="px-3 pb-2 font-mono text-[0.58rem] font-medium tracking-[0.2em] text-muted/60 uppercase">
              {group.title}
            </p>
            <div className="space-y-px">
              {group.items.map((item) => {
                const disabled = item.needsSeason && !activeSeasonId

                if (disabled) {
                  return (
                    <span
                      key={item.label}
                      aria-disabled
                      className="flex cursor-not-allowed items-center gap-3 rounded-[4px] px-3 py-[0.45rem] text-[0.84rem] text-muted/35"
                    >
                      <Icon name={item.icon} size={16} />
                      {item.label}
                    </span>
                  )
                }

                return (
                  <NavLink
                    key={item.label}
                    to={item.to(activeSeasonId)}
                    end={item.end}
                    onClick={onNavigate}
                    className={({ isActive }) =>
                      `group relative flex items-center gap-3 rounded-[4px] px-3 py-[0.45rem] text-[0.84rem] transition-colors duration-150 ${
                        isActive
                          ? 'bg-white/[0.05] font-semibold text-ink'
                          : 'text-muted hover:bg-white/[0.03] hover:text-ink'
                      }`
                    }
                  >
                    {({ isActive }) => (
                      <>
                        {isActive && (
                          <span aria-hidden className="absolute inset-y-1.5 -left-3 w-[2px] bg-accent" />
                        )}
                        <Icon
                          name={item.icon}
                          size={16}
                          className={`transition-colors ${isActive ? 'text-accent' : 'text-muted/70 group-hover:text-ink'}`}
                        />
                        {item.label}
                        {item.showsUnread && unread > 0 && (
                          <span
                            aria-label={`${unread} oxunmamış xəbər`}
                            className="ml-auto min-w-5 rounded-[3px] bg-accent/15 px-1.5 py-0.5 text-center font-mono text-[0.62rem] leading-none font-semibold text-accent"
                          >
                            {unread > 99 ? '99+' : unread}
                          </span>
                        )}
                      </>
                    )}
                  </NavLink>
                )
              })}
            </div>
          </div>
        ))}
      </nav>

      <div className="flex items-center gap-3 border-t border-line/80 px-5 py-4">
        <span className="flex size-8 shrink-0 items-center justify-center rounded-full border border-line bg-raised font-pitch text-sm font-bold text-ink">
          {(auth.email ?? 'Qonaq').charAt(0).toUpperCase()}
        </span>
        <div className="min-w-0 flex-1">
          <p className="text-[0.8rem] font-semibold">Menecer</p>
          <p className="truncate font-mono text-[0.62rem] text-muted">{auth.email ?? 'Qonaq'}</p>
        </div>
        {/* A guest has no password, so signing out would lose the save for good. */}
        {auth.email && (
          <button
            type="button"
            aria-label="Çıxış"
            title="Çıxış"
            onClick={() => {
              auth.clear()
              window.location.assign('/login')
            }}
            className="flex size-8 shrink-0 items-center justify-center rounded-[4px] text-muted transition-colors hover:bg-white/5 hover:text-ink"
          >
            <Icon name="logout" size={16} />
          </button>
        )}
      </div>
    </div>
  )
}

/** The TactIQ mark: a pitch seen from above, halfway line and centre spot. */
export function Mark({ className = 'size-9' }: { className?: string }) {
  return (
    <svg aria-hidden viewBox="0 0 36 36" className={`shrink-0 ${className}`} fill="none">
      <rect x="1" y="1" width="34" height="34" rx="5" className="fill-chalk" />
      <rect x="7" y="6" width="22" height="24" rx="1" stroke="#0a0e13" strokeWidth="2" />
      <line x1="7" y1="18" x2="29" y2="18" stroke="#0a0e13" strokeWidth="2" />
      <circle cx="18" cy="18" r="4.5" stroke="#0a0e13" strokeWidth="2" />
      <rect x="13" y="6" width="10" height="4" stroke="#0a0e13" strokeWidth="2" />
      <rect x="13" y="26" width="10" height="4" stroke="#0a0e13" strokeWidth="2" />
    </svg>
  )
}
