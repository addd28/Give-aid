import { useEffect,useRef,useState } from 'react'
import type { FormEvent } from 'react'
import { Link,useLocation,useNavigate } from 'react-router-dom'
import { ArrowLeft,CalendarDays,FileText,HeartHandshake,Save } from 'lucide-react'
import { useUnsavedForm } from '../components/useUnsavedForm'
import { request,ApiError } from '../api/request'
import type { Programme } from '../shared/website'
import { money,programmeStatuses } from '../shared/website'
import { CoverImagePicker,CoverPreview } from './CoverImagePicker'
import type { CoverImageSelection } from './CoverImagePicker'
import { ProgrammeParentPicker } from './ProgrammeParentPicker'
import { CampaignRichEditor } from './CampaignRichEditor'
import { CampaignArticle } from './CampaignArticle'
import { legacyArticleHtml } from './articleSchema'
import { AdminCampaignExtrasToggle } from '../completion/Accountability'
import { BudgetPlanEditor } from '../completion/BudgetPlanEditor'
import { BudgetPlanTimeline } from '../completion/BudgetPlanTimeline'
import { parseBudgetPlanJson, type FundAllocationPlan } from '../completion/budgetPlan'
import './programme-editor.css'

function localDate(value?:string|null){if(!value)return '';const date=new Date(value);return new Date(date.getTime()-date.getTimezoneOffset()*60000).toISOString().slice(0,-1)}
export function ProgrammeEditorForm({row:initialRow,reload}:{row?:Programme;reload?:()=>void}) {
  const [row,setRow]=useState(initialRow),unsaved=useUnsavedForm(),navigate=useNavigate()
  const { state } = useLocation()
  const [cover,setCover]=useState<CoverImageSelection>({file:null,url:row?.coverImageUrl || null})
  const [article,setArticle]=useState({html:row?.bodyHtml || legacyArticleHtml(row?.description || ''),text:row?.description || ''})
  const [budgetPlan,setBudgetPlan]=useState<FundAllocationPlan|null>(()=>parseBudgetPlanJson(row?.budgetPlanJson))
  const [targetGoalDraft,setTargetGoalDraft]=useState(row?.targetAmount || '')
  const [publicationStatus,setPublicationStatus]=useState(row?.status || 'Draft')
  const [acceptsDonations,setAcceptsDonations]=useState(row?.acceptsDonations || false),[showFunding,setShowFunding]=useState(row?.acceptsDonations || false)
  const [slug,setSlug]=useState(row?.slug || ''),[slugEdited,setSlugEdited]=useState(false)
  const [busy,setBusy]=useState(false),[uploading,setUploading]=useState(false),[error,setError]=useState(''),[notice,setNotice]=useState('')
  const [fields,setFields]=useState<Record<string,string>>({}),[preview,setPreview]=useState<{title:string;summary:string}|null>(null),[mobile,setMobile]=useState(false)
  const errorPanel=useRef<HTMLDivElement>(null),previewPanel=useRef<HTMLElement>(null)
  useEffect(()=>{if(error)errorPanel.current?.focus()},[error])
  function field(name:string){return fields[name]?<small className="field-error">{fields[name]}</small>:null}
  async function refreshSettings(){
    if(!row)return
    try{
      const latest=await request<Programme>(`/api/admin/programmes/${row.id}`)
      const keys:Array<keyof Programme>=['title','description','summary','bodyHtml','slug','coverImageUrl','ngoId','causeId','location','startsAtUtc','endsAtUtc','acceptsDonations','donationOpensAtUtc','donationClosesAtUtc','targetAmount','currency','status']
      if(keys.every(key=>latest[key]===row[key]))setRow(latest)
      else setNotice("This campaign changed while you were editing. Your draft is still available. Review the latest version before saving.")
    }catch(e){setError((e as Error).message)}
  }
  async function submit(event:FormEvent<HTMLFormElement>){
    event.preventDefault();if(busy||uploading)return
    setError('');setNotice('');setFields({})
    const form=new FormData(event.currentTarget),payload:Record<string,unknown>=Object.fromEntries(form.entries())
    const intent=(event.nativeEvent as SubmitEvent).submitter?.getAttribute('value')
    const nextStatus=intent==='publish'?(publicationStatus==='Draft'?'Upcoming':publicationStatus):intent==='draft'?'Draft':publicationStatus
    payload.status=nextStatus;payload.bodyHtml=article.html;payload.description=article.text
    if(!['title','slug','summary','description','ngoId','causeId','startsAtUtc','endsAtUtc'].every(name=>String(payload[name] || '').trim())){setError("Enter a title, summary, article body, and all required campaign settings.");return}
    try{for(const name of ['startsAtUtc','endsAtUtc','donationOpensAtUtc','donationClosesAtUtc'])payload[name]=payload[name]?new Date(String(payload[name])).toISOString():null}catch{setError("Enter a valid date and time.");return}
    if(String(payload.endsAtUtc)<String(payload.startsAtUtc)){setError("The end time must follow the start time.");return}
    if(Boolean(payload.donationOpensAtUtc)!==Boolean(payload.donationClosesAtUtc)||(payload.donationOpensAtUtc&&String(payload.donationClosesAtUtc)<=String(payload.donationOpensAtUtc))){setShowFunding(true);setError("Enter the opening and closing times. The closing time must follow the opening time.");return}
    payload.ngoId=Number(payload.ngoId);payload.causeId=Number(payload.causeId);payload.acceptsDonations=form.has('acceptsDonations')&&nextStatus!=='Cancelled';payload.targetAmount=payload.targetAmount || null
    if(payload.acceptsDonations&&(!payload.targetAmount||!payload.donationOpensAtUtc||!payload.donationClosesAtUtc)){setShowFunding(true);setError("Set a fundraising goal and schedule to accept donations.");return}
    if(budgetPlan && budgetPlan.items.length > 0){
      if(budgetPlan.items.some(item=>!item.title.trim())){setError("Enter a purpose title for every Use of Funds timeline item.");return}
      const totalPct=budgetPlan.items.reduce((sum,item)=>sum+(Number(item.percentage)||0),0)
      if(totalPct>100.05){setError("Planned Use of Funds percentages cannot exceed 100%.");return}
    }
    payload.budgetPlanJson=budgetPlan && budgetPlan.items.length > 0 ? JSON.stringify(budgetPlan) : ''
    payload.coverImageUrl=cover.url;payload.currency=row?.currency || 'USD';if(row)payload.rowVersion=row.rowVersion
    let body:string|FormData=JSON.stringify(payload)
    if(cover.file){body=new FormData();for(const [name,value]of Object.entries(payload))body.set(name,value==null?'':String(value));body.set('coverFile',cover.file)}
    setBusy(true)
    try{
      const saved=await request<Programme>(`/api/admin/programmes${row?`/${row.id}`:''}${cover.file?'/with-cover':''}`,{method:row?'PUT':'POST',body})
      unsaved.markSaved();setCover({file:null,url:saved.coverImageUrl || null});setPublicationStatus(saved.status);setNotice(saved.status==='Draft'?"Draft saved.":"Campaign saved.")
      if(!row)navigate(`/admin/programmes/${saved.id}/edit`,{replace:true,state});else setRow(saved)
    }catch(e){if(e instanceof ApiError){const mapped:Record<string,string>={};for(const [key,value]of Object.entries(e.fields))mapped[key.split('.').at(-1)!.toLowerCase()]=value.join(' ');setFields(mapped)}setError((e as Error).message)}finally{setBusy(false)}
  }
  function showPreview(){const form=unsaved.ref.current;if(!form)return;const data=new FormData(form);setPreview({title:String(data.get('title') || ''),summary:String(data.get('summary') || '')});requestAnimationFrame(()=>previewPanel.current?.focus())}
  return <div className="programme-editor-page"><Link className="programme-back" to={{ pathname: '/admin/programmes', search: state?.campaignListSearch }}><ArrowLeft size={16}/>Campaign List</Link>
    <div className="programme-editor-heading"><div><h2>{row?"Edit Campaign":"Create Campaign"}</h2><p>Write the public article in English. Campaign settings are below.</p></div>{row&&!['Draft','Cancelled'].includes(row.status)&&<Link className="button" to={`/programmes/${row.slug}`} target="_blank" rel="noreferrer">View Public Page ↗</Link>}</div>
    {notice&&<p role="status" className="data-message">{notice}</p>}
    <form ref={unsaved.ref} onChange={unsaved.onChange} className="editor-form programme-editor" onSubmit={submit} aria-busy={busy} onInvalidCapture={event=>{if(event.target instanceof HTMLInputElement&&['targetAmount','donationOpensAtUtc','donationClosesAtUtc'].includes(event.target.name)){setShowFunding(true);setError("Check the goal and dates in the fundraising settings.")}}}>
      {error&&<div ref={errorPanel} tabIndex={-1} role="alert" className="form-error programme-save-error">{error}{reload&&<button type="button" onClick={()=>{if(window.confirm("Discard unsaved changes and reload?"))reload()}}>Reload Data</button>}</div>}
      <fieldset disabled={busy} className="programme-edit-fields"><div className="programme-editor-main">
        <section className="programme-edit-panel" aria-label="Campaign Content"><header><span className="programme-panel-icon"><FileText size={19}/></span><div><h3>Campaign Article</h3><p>The title and summary appear in listings. The article appears on the campaign page.</p></div></header>
          <label>Campaign Title *<input name="title" required maxLength={200} defaultValue={row?.title} placeholder="Enter a title…" onChange={e=>{if(!row&&!slugEdited)setSlug(e.target.value.normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/[đĐ]/g,'d').toLowerCase().replace(/[^a-z0-9]+/g,'-').slice(0,220).replace(/^-|-$/g,''))}}/>{field('title')}</label>
          <label>Summary *<textarea name="summary" required maxLength={1000} rows={3} defaultValue={row?.summary || row?.description.slice(0,240) || ''} placeholder="Summarize the goal and who will benefit…"/>{field('summary')}</label>
          <div><h3 className="article-field-label">Article Body *</h3><CampaignRichEditor initialHtml={row?.bodyHtml} legacy={row?.description || ''} disabled={busy} onUploading={setUploading} onChange={value=>{setArticle(value);unsaved.onChange()}}/>{field('bodyhtml')}{field('description')}</div>
          <BudgetPlanEditor value={budgetPlan} currency={row?.currency || 'USD'} suggestedBudget={targetGoalDraft} disabled={busy} onChange={next=>{setBudgetPlan(next);unsaved.onChange()}} />
        </section>
        <div className="programme-settings-group" role="group" aria-label="Campaign Settings"><section className="programme-edit-panel"><h3>Campaign Settings</h3><label>Page URL<div className="programme-slug-input"><span>/programmes/</span><input name="slug" required pattern="[a-z0-9]+(-[a-z0-9]+)*" maxLength={220} value={slug} onChange={e=>{setSlug(e.target.value);setSlugEdited(true)}}/></div>{field('slug')}</label><div className="programme-field-row"><ProgrammeParentPicker kind="ngos" currentId={row?.ngoId} currentName={row?.ngoName} disabled={busy} onChange={unsaved.onChange}/><ProgrammeParentPicker kind="causes" currentId={row?.causeId} currentName={row?.causeName} disabled={busy} onChange={unsaved.onChange}/></div></section>
          <section className="programme-edit-panel" aria-labelledby="programme-schedule-title"><header><span className="programme-panel-icon"><CalendarDays size={19}/></span><div><h3 id="programme-schedule-title">Activity Schedule</h3><p>Times use your local time zone.</p></div></header><label>Location<input name="location" maxLength={300} defaultValue={row?.location || ''}/></label><div className="programme-field-row"><label>Start Date<input name="startsAtUtc" type="datetime-local" step="0.001" required defaultValue={localDate(row?.startsAtUtc)}/></label><label>End Date<input name="endsAtUtc" type="datetime-local" step="0.001" required defaultValue={localDate(row?.endsAtUtc)}/>{field('endsatutc')}</label></div></section>
          <section className="programme-edit-panel" aria-labelledby="programme-funding-title"><header><span className="programme-panel-icon"><HeartHandshake size={19}/></span><div><h3 id="programme-funding-title">Donate</h3><p>These settings control the donation button and fundraising progress.</p></div></header><label className="programme-funding-toggle"><span><strong>Accept Donations</strong><small>{publicationStatus==='Cancelled'?"Canceled campaigns cannot accept donations.":acceptsDonations?"Accept donations during the fundraising period.":"Donations are off. The settings remain saved."}</small></span><input type="checkbox" name="acceptsDonations" checked={acceptsDonations} disabled={publicationStatus==='Cancelled'} onChange={e=>{setAcceptsDonations(e.target.checked);setShowFunding(e.target.checked)}}/></label>{!acceptsDonations&&<button className="programme-config-toggle" type="button" aria-expanded={showFunding} onClick={()=>setShowFunding(v=>!v)}>{showFunding?"Hide Fundraising Settings":"Show Fundraising Settings"}<span>{showFunding?'−':'+'}</span></button>}
          <div className="programme-funding-fields" hidden={!acceptsDonations&&!showFunding}><label>Fundraising Goal ({row?.currency || 'USD'})<input name="targetAmount" inputMode="decimal" required={acceptsDonations} pattern="[0-9]+([.][0-9]{1,2})?" maxLength={19} defaultValue={row?.targetAmount || ''} onChange={e=>setTargetGoalDraft(e.target.value)}/>{field('targetamount')}</label><div className="programme-field-row"><label>Fundraising Opens<input name="donationOpensAtUtc" type="datetime-local" step="0.001" required={acceptsDonations} defaultValue={localDate(row?.donationOpensAtUtc)}/></label><label>Fundraising Closes<input name="donationClosesAtUtc" type="datetime-local" step="0.001" required={acceptsDonations} defaultValue={localDate(row?.donationClosesAtUtc)}/>{field('donationclosesatutc')}</label></div></div></section>
        </div>
      </div><aside className="programme-editor-aside"><section className="programme-edit-panel programme-cover-panel"><h3>Cover Image</h3><CoverImagePicker value={cover} disabled={busy} onChange={value=>{setCover(value);unsaved.onChange()}}/></section><section className="programme-edit-panel programme-publish-panel"><h3>Save &amp; Publish</h3><label>Status<select name="status" value={publicationStatus} onChange={e=>{setPublicationStatus(e.target.value);if(e.target.value==='Cancelled'){setAcceptsDonations(false);setShowFunding(false)}}}>{Object.entries(programmeStatuses).map(([v,l])=><option key={v} value={v}>{l}</option>)}</select></label><p className="programme-visibility-note" data-private={['Draft','Cancelled'].includes(publicationStatus)}>{publicationStatus==='Draft'?"Only authorized administrators can view drafts and their images.":publicationStatus==='Cancelled'?"Hide the campaign and stop accepting donations.":"Visible while its organization and cause are active."}</p>
        {row&&<dl className="programme-saved-stats"><div><dt>Amount Raised</dt><dd>{money(row.raisedAmount,row.currency)}</dd></div><div><dt>Successful Donations</dt><dd>{row.successfulDonationCount ?? 0}</dd></div></dl>}
        <button type="submit" value={publicationStatus==='Cancelled'?'save':!row||row.status==='Draft'?'draft':'save'} className="button button-primary programme-save" disabled={busy||uploading}><Save size={16}/>{busy?"Saving…":publicationStatus==='Cancelled'?"Hide Campaign":!row||row.status==='Draft'?"Save Draft":"Save Changes"}</button>
        <button type="button" className="button" disabled={busy||uploading} onClick={showPreview}>Preview</button>
        {publicationStatus!=='Cancelled'&&(!row||row.status==='Draft'||publicationStatus==='Draft')&&<button type="submit" value="publish" className="button button-outline" disabled={busy||uploading}>Publish</button>}
        {uploading&&<p role="status">Wait for image uploads to finish before saving.</p>}
      </section></aside></fieldset>
    </form>
    <section className="programme-settings-continuation" aria-label="Payment Recipient & Partners"><h3>Payment Recipient &amp; Partners</h3>{row?<AdminCampaignExtrasToggle programme={row} reload={()=>{void refreshSettings()}}/>:<p>Save a draft to configure payments and add partners.</p>}</section>
    {preview&&<section className="programme-preview" tabIndex={-1} ref={previewPanel} aria-label="Preview Article"><div className="programme-preview-toolbar"><h2>Admin Preview</h2><button type="button" className="button" aria-pressed={!mobile} onClick={()=>setMobile(false)}>Desktop</button><button type="button" className="button" aria-pressed={mobile} onClick={()=>setMobile(true)}>Phone</button><button type="button" className="button" onClick={()=>setPreview(null)}>Close Preview</button></div><article className="programme-preview-article" data-mobile={mobile} lang="en-US"><p className="eyebrow">CAMPAIGN PREVIEW</p><h1>{preview.title}</h1><p className="page-description">{preview.summary}</p>{(cover.file||cover.url)&&<div className="programme-preview-cover"><CoverPreview selection={cover}/></div>}<CampaignArticle html={article.html} legacy={article.text}/>{budgetPlan && budgetPlan.items.length > 0 && <BudgetPlanTimeline plan={budgetPlan} compact />}<p className="field-hint">Donation controls and reports appear on the public campaign page when the campaign is eligible.</p></article></section>}
  </div>
}
