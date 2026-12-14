import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState } from '../components/DataStates'
import { useUnsavedForm } from '../components/useUnsavedForm'
import { DonationLookup } from '../donations/DonationLookup'
import { FormError } from './shared'

interface Grant { programmeId: number; title: string; permissions: number }
interface Access { id: number; fullName: string; siteWide: boolean; grants: Grant[] }
const permissions = [['Content', 1], ['Recruitment', 2], ['Finance', 4], ['Payment Settings', 8]] as const

export function ProjectAccessPage() {
  const { userId } = useParams()
  const result = useResource<Access>('/api/admin/project-workspaces/access/' + userId)
  return <section><Link to="/admin/users">← Members</Link><DataState {...result} />
    {result.data && <AccessForm key={result.data.id} initial={result.data} />}
  </section>
}

function AccessForm({ initial }: { initial: Access }) {
  const [siteWide, setSiteWide] = useState(initial.siteWide)
  const [grants, setGrants] = useState(initial.grants)
  const [selected, setSelected] = useState('')
  const [busy, setBusy] = useState(false)
  const [saved, setSaved] = useState(false)
  const [error, setError] = useState<unknown>()
  const unsaved = useUnsavedForm()
  const project = useResource<{ id: number; title: string }>(selected ? '/api/admin/programmes/' + selected : null)
  function trackChange() { unsaved.onChange(); setSaved(false) }
  return <form className="completion-panel editor-form" ref={unsaved.ref} onSubmit={async event => {
    event.preventDefault()
    setBusy(true); setError(null)
    try {
      await request('/api/admin/project-workspaces/access/' + initial.id, {
        method: 'PUT',
        body: JSON.stringify({ siteWide, grants: Object.fromEntries((siteWide ? [] : grants).filter(grant => grant.permissions > 0).map(grant => [grant.programmeId, grant.permissions])) }),
      })
      unsaved.markSaved(); setSaved(true)
    } catch (failure) { setError(failure) }
    finally { setBusy(false) }
  }}>
    <h2>Project Access for {initial.fullName}</h2>
    <label>Access level<select value={siteWide ? 'site' : 'project'} onChange={event => { setSiteWide(event.target.value === 'site'); trackChange() }}>
      <option value="site">All Site Settings and Projects</option><option value="project">Selected Projects</option>
    </select></label>
    {!siteWide && <>
      <DonationLookup kind="programmes" label="Find a project" selectedId={selected} onChange={setSelected} />
      <button className="button" type="button" disabled={!project.data || grants.some(row => row.programmeId === project.data?.id)} onClick={() => {
        if (!project.data) return
        setGrants(grants.concat({ programmeId: project.data.id, title: project.data.title, permissions: 0 }))
        setSelected(''); trackChange()
      }}>Add Project</button>
      {grants.map(grant => <fieldset key={grant.programmeId}>
        <legend>{grant.title}</legend>
        {permissions.map(([label, bit]) => <label key={bit} className="checkbox-label">
          <input type="checkbox" checked={Boolean(grant.permissions & bit)} onChange={event => {
            const mask = event.target.checked ? grant.permissions | bit : grant.permissions & ~bit
            setGrants(grants.map(row => row.programmeId === grant.programmeId ? { ...row, permissions: mask } : row)); trackChange()
          }} />{label}
        </label>)}
        <button className="button" type="button" onClick={() => { setGrants(grants.filter(row => row.programmeId !== grant.programmeId)); trackChange() }}>Remove Project</button>
      </fieldset>)}
    </>}
    <FormError error={error} />
    {saved && <p role="status">Project access saved.</p>}
    <button className="button button-primary" disabled={busy}>Save Access</button>
  </form>
}