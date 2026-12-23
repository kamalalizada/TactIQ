import { useQuery } from '@tanstack/react-query'
import { NavLink } from 'react-router-dom'

import { newsApi } from '@/api/endpoints'
import { Icon, type IconName } from '@/components/ui/Icon'
import { auth } from '@/lib/auth'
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

  return (
    <div className="flex h-full flex-col border-r border-line bg-[#0c1018]">
      <div className="flex items-center gap-2.5 px-5 pt-6 pb-5">
        <span
          aria-hidden
          className="flex size-8 items-center justify-center rounded-lg bg-violet font-pitch text-lg font-extrabold text-white italic"
        >
          T
        </span>
        <span className="font-pitch text-[1.6rem] leading-none font-extrabold tracking-[0.02em] italic">
          TACT<span className="text-violet">IQ</span>
        </span>
      </div>

      <nav aria-label="Əsas menyu" className="scroll-list flex-1 space-y-5 px-3 pb-4">
        {GROUPS.map((group) => (
          <div key={group.title}>
            <p className="kicker px-3 pb-1.5 text-[0.62rem] text-muted/70">{group.title}</p>
            <div className="space-y-0.5">
              {group.items.map((item) => {
                const disabled = item.needsSeason && !activeSeasonId

                if (disabled) {
                  return (
                    <span
                      key={item.label}
                      aria-disabled
                      className="flex cursor-not-allowed items-center gap-3 rounded-xl px-3 py-2 text-sm text-muted/35"
                    >
                      <Icon name={item.icon} size={17} />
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
                      `group relative flex items-center gap-3 rounded-xl px-3 py-2 text-sm transition-colors duration-150 ${
                        isActive
                          ? 'bg-raised font-semibold text-ink'
                          : 'text-muted hover:bg-white/[0.04] hover:text-ink'
                      }`
                    }
                  >
                    {({ isActive }) => (
                      <>
                        {isActive && (
                          <span
                            aria-hidden
                            className="absolute top-2 bottom-2 -left-3 w-[3px] rounded-r-full bg-violet"
                          />
                        )}
                        <Icon
                          name={item.icon}
                          size={17}
                          className={isActive ? 'text-violet' : 'text-muted/80 group-hover:text-ink'}
                        />
                        {item.label}
                        {item.showsUnread && unread > 0 && (
                          <span
                            aria-label={`${unread} oxunmamış xəbər`}
                            className="ml-auto min-w-5 rounded-full bg-violet px-1.5 py-0.5 text-center text-[0.65rem] leading-none font-bold text-white"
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

      <div className="border-t border-line p-3">
        <div className="flex items-center gap-3 rounded-xl bg-raised/60 px-3 py-2.5">
          <span className="flex size-8 shrink-0 items-center justify-center rounded-full bg-violet/20 text-xs font-bold text-violet">
            {(auth.email ?? 'Qonaq').charAt(0).toUpperCase()}
          </span>
          <div className="min-w-0 flex-1">
            <p className="text-sm font-semibold">Menecer</p>
            <p className="truncate text-[0.7rem] text-muted">{auth.email ?? 'Qonaq'}</p>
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
              className="flex size-8 shrink-0 items-center justify-center rounded-lg text-muted transition-colors hover:bg-white/5 hover:text-ink"
            >
              <Icon name="logout" size={16} />
            </button>
          )}
        </div>
      </div>
    </div>
  )
}
