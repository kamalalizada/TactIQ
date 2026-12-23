import { useState, type ReactNode } from 'react'

import { NotificationBell } from '@/components/NotificationBell'
import { SearchBox } from '@/components/SearchBox'
import { Sidebar } from '@/components/Sidebar'
import { Icon } from '@/components/ui/Icon'

export function Shell({
  children,
  /** The dashboard runs edge to edge; ordinary pages stay narrower. */
  wide,
}: {
  children: ReactNode
  wide?: boolean
}) {
  const [menuOpen, setMenuOpen] = useState(false)

  return (
    <div className="min-h-screen lg:grid lg:grid-cols-[15rem_1fr]">
      <aside className="sticky top-0 hidden h-screen lg:block">
        <Sidebar />
      </aside>

      {/* Below desktop width the rail slides in over the content. */}
      {menuOpen && (
        <div
          className="fixed inset-0 z-40 bg-black/70 backdrop-blur-[2px] lg:hidden"
          onClick={() => setMenuOpen(false)}
        >
          <aside
            className="h-full w-64 animate-[fade-in_0.15s_ease-out]"
            onClick={(event) => event.stopPropagation()}
          >
            <Sidebar onNavigate={() => setMenuOpen(false)} />
          </aside>
        </div>
      )}

      <div className="min-w-0">
        <header className="sticky top-0 z-30 flex h-16 items-center gap-3 border-b border-line/80 bg-bg/80 px-4 backdrop-blur-md sm:px-6">
          <button
            type="button"
            aria-label="Menyu"
            className="flex size-10 items-center justify-center rounded-xl border border-line bg-raised/60 text-ink lg:hidden"
            onClick={() => setMenuOpen(true)}
          >
            <Icon name="menu" />
          </button>

          <SearchBox />

          <div className="ml-auto flex items-center gap-2">
            <NotificationBell />
          </div>
        </header>

        <main
          className={`mx-auto animate-rise px-4 py-6 sm:px-6 ${wide ? 'max-w-[110rem]' : 'max-w-6xl'}`}
        >
          {children}
        </main>
      </div>
    </div>
  )
}
