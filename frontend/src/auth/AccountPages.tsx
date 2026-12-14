import { useUiText } from '../locales/ui'
import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, Navigate, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Eye, EyeOff, Sprout } from 'lucide-react'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState } from '../components/DataStates'
import type { AuthSession, UserProfile } from '../shared/accounts'
import { setSession, updateSessionUser, useSession } from './session'
import { initials, shortDate } from '../workspace/types'
import { StatusBadge } from '../components/StatusBadge'
import './auth.css'

export function SessionExpiry() {
  const session = useSession()
  useEffect(() => {
    if (!session) return
    const timeout = setTimeout(() => setSession(null), Math.max(0, Date.parse(session.expiresAtUtc) - Date.now()))
    return () => clearTimeout(timeout)
  }, [session])
  return null
}

export function RequireAuth({ admin = false }: { admin?: boolean }) {
  const t = useUiText()
  const session = useSession()
  const location = useLocation()
  if (!session || !Number.isFinite(Date.parse(session.expiresAtUtc)) || Date.parse(session.expiresAtUtc) <= Date.now()) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  if (admin && session.user.role !== 'Admin') return <section className="page-width content-page"><h1>{t("Access denied")}</h1><p>{t("This area is for administrators.")}</p><Link to="/user">{t("Go to My Account")}</Link></section>
  return <Outlet />
}

function PersonalFields({ user, authStyle = false }: { user?: UserProfile; authStyle?: boolean }) {
  const t = useUiText()
  const fields = <>
    <label>{t("Full Name")}<input name="fullName" required maxLength={150} autoComplete="name" defaultValue={user?.fullName} /></label>
    <label>{t("Phone Number")}<input name="phone" type="tel" maxLength={25} pattern="[0-9+(). \-]*" autoComplete="tel" defaultValue={user?.phone || ''} /></label>
    <label>{t("Occupation")}<input name="occupation" maxLength={100} autoComplete="organization-title" defaultValue={user?.occupation || ''} /></label>
    <label>{t("Organization")}<input name="organizationName" maxLength={150} autoComplete="organization" defaultValue={user?.organizationName || ''} /></label>
  </>
  return authStyle ? <div className="auth-field-grid">{fields}</div> : fields
}

export function AuthPage({ register = false }: { register?: boolean }) {
  const t = useUiText()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [showConfirmPassword, setShowConfirmPassword] = useState(false)
  const navigate = useNavigate()
  const location = useLocation()
  const session = useSession()
  const from = (location.state as { from?: string } | null)?.from

  function destination(role: 'Admin' | 'User') {
    const requested = from && (/^\/(user|admin)(\/|$)/.test(from) || /^\/volunteers\/\d+$/.test(from)) ? from : null
    if (role === 'Admin' && (!requested || /^\/user\/?$|^\/user\/profile\/?$/.test(requested))) return '/admin'
    return requested || '/user/profile'
  }

  if (session && Date.parse(session.expiresAtUtc) > Date.now()) return <Navigate to={destination(session.user.role)} replace />

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError('')
    const form = new FormData(event.currentTarget)
    const values = Object.fromEntries(form.entries())
    if (register && values.password !== values.confirmPassword) { setError(t("The passwords do not match.")); return }
    if (register && !String(values.fullName).trim()) { setError(t("Please enter your full name.")); return }
    delete values.confirmPassword
    setBusy(true)
    try {
      const result = await request<AuthSession>(`/api/auth/${register ? 'register' : 'login'}`, { method: 'POST', body: JSON.stringify(values) })
      setSession(result)
      navigate(destination(result.user.role), { replace: true })
    } catch (failure) { setError((failure as Error).message) } finally { setBusy(false) }
  }

  return (
    <section lang="en-US" className="auth-page">
      <div className={`auth-card ${register ? 'auth-card--register' : ''}`}>
        <header className="auth-header">
          <span className="auth-mark" aria-hidden="true">
            <Sprout size={18} strokeWidth={1.8} />
          </span>
          <h1>{register ? t("Start your journey") : t("Welcome back")}</h1>
          <p className="page-description">
            {register ? t("Create an account to get involved in your community.") : t("Sign in to manage your profile and activities.")}
          </p>
        </header>

        <form className="editor-form account-form auth-editor-form" onSubmit={submit}>
          {register && <PersonalFields authStyle />}

          <label>
            Email
            <input name="email" type="email" required maxLength={254} autoComplete="email" />
          </label>

          {register ? (
            <>
              <div className="auth-field-grid">
                <label>
                  {t("Password")}
                  <span className="auth-password-wrap">
                    <input
                      name="password"
                      type={showPassword ? 'text' : 'password'}
                      required
                      minLength={12}
                      maxLength={128}
                      autoComplete="new-password"
                    />
                    <button
                      type="button"
                      className="auth-password-toggle"
                      aria-label={showPassword ? 'Hide password' : 'Show password'}
                      onClick={() => setShowPassword(value => !value)}
                    >
                      {showPassword ? <EyeOff size={16} aria-hidden="true" /> : <Eye size={16} aria-hidden="true" />}
                    </button>
                  </span>
                </label>
                <label>
                  {t("Confirm Password")}
                  <span className="auth-password-wrap">
                    <input
                      name="confirmPassword"
                      type={showConfirmPassword ? 'text' : 'password'}
                      required
                      minLength={12}
                      maxLength={128}
                      autoComplete="new-password"
                    />
                    <button
                      type="button"
                      className="auth-password-toggle"
                      aria-label={showConfirmPassword ? 'Hide confirm password' : 'Show confirm password'}
                      onClick={() => setShowConfirmPassword(value => !value)}
                    >
                      {showConfirmPassword ? <EyeOff size={16} aria-hidden="true" /> : <Eye size={16} aria-hidden="true" />}
                    </button>
                  </span>
                </label>
              </div>
              <p className="field-hint">{t("Use a password with 12 to 128 characters.")}</p>
            </>
          ) : (
            <label>
              {t("Password")}
              <span className="auth-password-wrap">
                <input
                  name="password"
                  type={showPassword ? 'text' : 'password'}
                  required
                  maxLength={128}
                  autoComplete="current-password"
                />
                <button
                  type="button"
                  className="auth-password-toggle"
                  aria-label={showPassword ? 'Hide password' : 'Show password'}
                  onClick={() => setShowPassword(value => !value)}
                >
                  {showPassword ? <EyeOff size={16} aria-hidden="true" /> : <Eye size={16} aria-hidden="true" />}
                </button>
              </span>
            </label>
          )}

          {error && <p role="alert" className="form-error">{error}</p>}

          <button className="button button-primary auth-submit-btn" disabled={busy}>
            {busy ? t("Processing…") : register ? t("Create Account") : t("Sign In")}
          </button>

          <p className="auth-footer">
            {register ? t("Already have an account? ") : t("New to Give-AID? ")}
            <Link to={register ? '/login' : '/register'} state={location.state}>
              {register ? t("Sign In") : t("Register")}
            </Link>
          </p>
        </form>
      </div>
    </section>
  )
}

export function ProfilePage() {
  const t = useUiText()
  const result = useResource<UserProfile>('/api/auth/me')
  return <><h2>{t("My Profile")}</h2><p className="profile-page-intro">{t("Keep your contact details up to date so Give-AID can support your participation.")}</p><DataState {...result} />{result.data && <ProfileForm key={result.data.rowVersion} user={result.data} reload={result.retry} />}</>
}

function ProfileForm({ user: initialUser, reload }: { user: UserProfile; reload: () => void }) {
  const t = useUiText()
  const [user, setUser] = useState(initialUser)
  const [version, setVersion] = useState(user.rowVersion)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [saved, setSaved] = useState(false)
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError(''); setSaved(false)
    const values = Object.fromEntries(new FormData(event.currentTarget).entries())
    if (!String(values.fullName).trim()) { setError(t("Please enter your full name.")); return }
    setBusy(true)
    try {
      const profile = await request<UserProfile>('/api/auth/me', { method: 'PUT', body: JSON.stringify({ ...values, rowVersion: version }) })
      setVersion(profile.rowVersion); setUser(profile); updateSessionUser(profile); setSaved(true)
    } catch (failure) { setError((failure as Error).message) } finally { setBusy(false) }
  }
  return <div className="member-profile-card"><header className="member-profile-identity"><span className="account-avatar account-avatar--large" aria-hidden="true">{initials(user.fullName)}</span><div><h3>{user.fullName}</h3><p>{user.email}</p><small>{t("Member since ")}{shortDate(user.createdAtUtc)}</small></div><StatusBadge status={user.isActive ? 'Approved' : 'Closed'}>{user.isActive ? t("Active") : t("Deactivated")}</StatusBadge></header><form className="editor-form profile-form member-profile-form" onSubmit={submit}><div className="profile-form-heading"><h3>{t("Personal Information")}</h3><p>{t("Only your full name is required. Add contact details to help coordinate your participation.")}</p></div><div className="profile-fields"><PersonalFields user={user} /></div>{error && <div role="alert" className="form-error">{error} <button type="button" onClick={reload}>{t("Reload Profile")}</button></div>}{saved && <p role="status" className="profile-success">{t("Profile saved.")}</p>}<div className="form-actions"><span>{t("Sign-in email: ")}{user.email}</span><button className="button button-primary" disabled={busy}>{busy ? t("Saving…") : t("Save Profile")}</button></div></form></div>
}
