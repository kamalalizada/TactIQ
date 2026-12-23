import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { z } from 'zod'

import { authApi } from '@/api/endpoints'
import { ErrorNote } from '@/components/States'
import { auth } from '@/lib/auth'

// Mirrors the backend rule: six characters, nothing else required.
const schema = z.object({
  email: z.string().min(1, 'E-poçt ünvanını yazın').email('E-poçt ünvanı düzgün deyil'),
  password: z.string().min(6, 'Parol ən azı 6 simvol olmalıdır'),
})

type FormValues = z.infer<typeof schema>
type Mode = 'login' | 'register'

export function LoginPage() {
  const navigate = useNavigate()
  const [mode, setMode] = useState<Mode>('login')
  const [showPassword, setShowPassword] = useState(false)

  const form = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { email: '', password: '' },
  })

  const submit = useMutation({
    mutationFn: (values: FormValues) =>
      mode === 'login'
        ? authApi.login(values.email, values.password)
        : authApi.register(values.email, values.password),
    onSuccess: (result) => {
      auth.save(result.token, result.email)
      navigate('/', { replace: true })
    },
  })

  const guest = useMutation({
    mutationFn: () => authApi.guest(),
    onSuccess: (result) => {
      auth.saveGuest(result.token)
      navigate('/', { replace: true })
    },
  })

  return (
    <div className="grid min-h-screen lg:grid-cols-2">
      {/* Brand panel: the lines of a pitch drawn faintly, rather than a stock photo. */}
      <aside className="relative hidden flex-col justify-between overflow-hidden border-r border-line bg-[#0c1018] px-14 py-12 lg:flex">
        <svg
          aria-hidden
          viewBox="0 0 600 900"
          preserveAspectRatio="xMidYMid slice"
          className="absolute inset-0 h-full w-full text-violet opacity-[0.09]"
          fill="none"
          stroke="currentColor"
          strokeWidth="2"
        >
          <rect x="40" y="40" width="520" height="820" />
          <line x1="40" y1="450" x2="560" y2="450" />
          <circle cx="300" cy="450" r="90" />
          <circle cx="300" cy="450" r="4" fill="currentColor" />
          <rect x="160" y="40" width="280" height="150" />
          <rect x="230" y="40" width="140" height="55" />
          <path d="M240 190a70 70 0 0 0 120 0" />
          <rect x="160" y="710" width="280" height="150" />
          <rect x="230" y="805" width="140" height="55" />
          <path d="M240 710a70 70 0 0 1 120 0" />
        </svg>
        <div
          aria-hidden
          className="absolute inset-0 bg-[radial-gradient(ellipse_at_30%_20%,rgba(107,125,255,0.16),transparent_60%)]"
        />

        <Brand size="lg" />

        <div className="relative">
          <p className="kicker text-violet">Futbol menecerliyi simulyasiyası</p>
          <h1 className="mt-3 font-pitch text-6xl leading-[0.95] font-extrabold uppercase">
            İdarə et.
            <br />
            Simulyasiya et.
            <br />
            <span className="text-violet">Qazan.</span>
          </h1>
          <p className="mt-6 max-w-sm text-sm leading-relaxed text-muted">
            Real komandalar və real oyunçularla: heyət, taktika, canlı matçlar, transferlər və
            Avropa gecələri.
          </p>
        </div>

        <p className="relative text-xs text-muted">18 liqa · 318 klub · bir karyera</p>
      </aside>

      <main className="flex items-center justify-center px-4 py-10">
        <div className="w-full max-w-sm animate-rise">
          <div className="mb-8 flex flex-col items-center gap-2 lg:hidden">
            <Brand size="md" />
            <p className="text-sm text-muted">İdarə et. Simulyasiya et. Qazan.</p>
          </div>

          <div className="card mb-4 p-6">
            <button
              type="button"
              className="btn-primary w-full"
              onClick={() => guest.mutate()}
              disabled={guest.isPending}
            >
              {guest.isPending ? 'Hazırlanır…' : 'Qonaq kimi oyna'}
            </button>
            <p className="mt-2.5 text-center text-xs text-muted">
              Qeydiyyat lazım deyil. Son girişindən 7 gün sonra karyeran silinir.
            </p>
            {guest.isError && (
              <div className="mt-3">
                <ErrorNote error={guest.error} />
              </div>
            )}
          </div>

          <form
            className="card p-6"
            onSubmit={form.handleSubmit((values) => submit.mutate(values))}
            noValidate
          >
            <div className="mb-6 flex border-b border-line">
              {(['login', 'register'] as const).map((value) => (
                <button
                  key={value}
                  type="button"
                  onClick={() => {
                    setMode(value)
                    submit.reset()
                  }}
                  aria-pressed={mode === value}
                  className={`flex-1 border-b-2 pb-2.5 text-sm font-medium transition-colors ${
                    mode === value
                      ? 'border-accent text-accent'
                      : 'border-transparent text-muted hover:text-ink'
                  }`}
                >
                  {value === 'login' ? 'Daxil ol' : 'Qeydiyyat'}
                </button>
              ))}
            </div>

            <div className="space-y-4">
              <div>
                <label className="mb-1.5 block text-xs text-muted" htmlFor="email">
                  E-poçt ünvanı
                </label>
                <input
                  id="email"
                  type="email"
                  autoComplete="email"
                  className="field"
                  placeholder="sen@example.com"
                  aria-invalid={Boolean(form.formState.errors.email)}
                  {...form.register('email')}
                />
                <FieldError message={form.formState.errors.email?.message} />
              </div>

              <div>
                <label className="mb-1.5 block text-xs text-muted" htmlFor="password">
                  Parol
                </label>
                <div className="relative">
                  <input
                    id="password"
                    type={showPassword ? 'text' : 'password'}
                    autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
                    className="field pr-10"
                    placeholder="••••••••"
                    aria-invalid={Boolean(form.formState.errors.password)}
                    {...form.register('password')}
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((shown) => !shown)}
                    aria-label={showPassword ? 'Parolu gizlət' : 'Parolu göstər'}
                    className="absolute inset-y-0 right-0 px-3 text-muted transition-colors hover:text-ink"
                  >
                    {showPassword ? '◡' : '◉'}
                  </button>
                </div>
                <FieldError message={form.formState.errors.password?.message} />
              </div>

              {submit.isError && <ErrorNote error={submit.error} />}

              <button type="submit" className="btn-primary w-full" disabled={submit.isPending}>
                {submit.isPending ? 'Gözləyin…' : 'Davam et'}
              </button>
            </div>

            <p className="mt-5 text-center text-xs text-muted">
              {mode === 'login' ? 'Hesabın yoxdur? ' : 'Artıq qeydiyyatdan keçmisən? '}
              <button
                type="button"
                className="font-medium text-accent hover:underline"
                onClick={() => {
                  setMode(mode === 'login' ? 'register' : 'login')
                  submit.reset()
                }}
              >
                {mode === 'login' ? 'Qeydiyyatdan keç' : 'Daxil ol'}
              </button>
            </p>
          </form>
        </div>
      </main>
    </div>
  )
}

function FieldError({ message }: { message?: string }) {
  if (!message) return null
  return <p className="mt-1 text-xs text-loss">{message}</p>
}

function Brand({ size }: { size: 'md' | 'lg' }) {
  const big = size === 'lg'
  return (
    <div className="relative flex items-center gap-3">
      <span
        aria-hidden
        className={`flex items-center justify-center rounded-xl bg-violet font-pitch font-extrabold text-white italic ${
          big ? 'size-11 text-2xl' : 'size-9 text-xl'
        }`}
      >
        T
      </span>
      <span
        className={`font-pitch leading-none font-extrabold tracking-[0.02em] italic ${
          big ? 'text-[2.2rem]' : 'text-[1.9rem]'
        }`}
      >
        TACT<span className="text-violet">IQ</span>
      </span>
    </div>
  )
}
