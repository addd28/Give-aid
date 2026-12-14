import { act,fireEvent,render,screen,within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach,beforeEach,describe,expect,it,vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import type { AuthSession } from '../shared/accounts'
import { CampaignRichEditor } from './CampaignRichEditor'
import { CampaignArticle } from './CampaignArticle'
import { normalizePastedArticle,legacyArticleHtml } from './articleSchema'
import { uploadArticleImage } from './articleUpload'
import { pasteArticle,setupArticleDom } from '../test/article'
vi.mock('./articleUpload',()=>({uploadArticleImage:vi.fn()}))
const image='/api/media/'+'a'.repeat(32)+'.png'
const paragraph='<h2>Our objective</h2><p>Support <strong>local families</strong>.</p><h3>Delivery plan</h3><ul><li>Prepare supplies</li><li>Deliver supplies</li></ul>'
const session={accessToken:'article-admin',expiresAtUtc:new Date(Date.now()+1800000).toISOString(),user:{id:1,fullName:'Admin',email:'admin@example.invalid',role:'Admin'}} as AuthSession
const original={id:4,ngoId:2,ngoName:'Community NGO',causeId:3,causeName:'Education',title:'Community supplies',slug:'community-supplies',description:'Original plain article.',summary:'Initial summary',bodyHtml:null,coverImageUrl:null,location:'Community center',startsAtUtc:'2026-01-01T00:00:00Z',endsAtUtc:'2099-01-01T00:00:00Z',donationOpensAtUtc:'2020-01-01T00:00:00Z',donationClosesAtUtc:'2099-01-01T00:00:00Z',acceptsDonations:true,status:'Draft',targetAmount:'1000.00',currency:'USD',raisedAmount:'0.00',successfulDonationCount:0,rowVersion:'AAAAAAAAAAE='}
const json=(value:unknown,status=200)=>new Response(JSON.stringify(value),{status,headers:{'Content-Type':'application/json'}})
function mockApi(){let stored={...original} as Record<string,unknown>;const fetcher=vi.fn(async(input:RequestInfo|URL,options?:RequestInit)=>{const url=String(input)
  if(url.endsWith('/api/settings'))return json({siteName:'Give-AID'})
  if(/\/api\/admin\/programmes\/4(?:\/with-cover)?$/.test(url)){
    if(options?.method==='PUT'){const input=options.body instanceof FormData?Object.fromEntries(options.body.entries()):JSON.parse(String(options?.body));stored={...stored,...input,rowVersion:'AAAAAAAAAAI=',acceptsDonations:input.acceptsDonations===true||input.acceptsDonations==='true',...(input.coverFile?{coverImageUrl:image}:{})}}
    return json(stored)
  }
  if(url.endsWith('/api/programmes/community-supplies'))return stored.status==='Draft'?json({title:'Not published'},404):json(stored)
  if(url.endsWith(image))return new Response(new Uint8Array([137,80,78,71]),{headers:{'Content-Type':'image/png'}})
  if(url.includes('/api/admin/ngos?'))return json({items:[{id:2,name:'Community NGO',isActive:true}],totalCount:1})
  if(url.includes('/api/admin/causes?'))return json({items:[{id:3,name:'Education',isActive:true}],totalCount:1})
  if(url.includes('/api/accountability/campaigns/'))return json([])
  if(url.includes('/api/checkout'))return json({recipientName:'Approved recipient',canPay:true,currency:'USD'})
  return json({items:[],totalCount:0,page:1,pageSize:12})
});vi.stubGlobal('fetch',fetcher);return {fetcher,read:()=>stored}}
function visit(path:string){return render(<MemoryRouter initialEntries={[path]}><AppRoutes/></MemoryRouter>)}
beforeEach(()=>{setupArticleDom();vi.stubGlobal('URL',Object.assign(class extends URL{},{createObjectURL:vi.fn(()=>'blob:article-test'),revokeObjectURL:vi.fn()}));vi.mocked(uploadArticleImage).mockReset()})
afterEach(()=>{setSession(null);vi.unstubAllGlobals();vi.restoreAllMocks()})
describe('visual article editing',()=>{
  it('reduces Word/Docs decoration to semantic formatting and strips unsafe paste content',()=>{
    const clean=normalizePastedArticle('<div style="font:22px Arial;color:red"><h2>Heading</h2><p><span style="font-weight:700;font-style:italic">Important</span><a href="javascript:alert(1)">Bad link</a></p><iframe src="https://example.invalid"></iframe><img src="https://example.invalid/track.png"></div>')
    expect(clean).toContain('<h2>Heading</h2>');expect(clean).toContain('<em><strong>Important</strong></em>');expect(clean).not.toMatch(/style=|font=|iframe|javascript:|track.png/)
    expect(legacyArticleHtml('Old heading\nOld paragraph\n\nhttps://example.invalid')).toContain('<h2>Old heading</h2>')
    expect(legacyArticleHtml('<script>literal old text</script>')).toContain('&lt;script&gt;')
  })
  it('renders a defensive public tree without scripts, external images or unsafe links',()=>{
    render(<CampaignArticle html={'<h2 onclick="bad()">Safe heading</h2><p><a href="javascript:alert(1)">Bad link</a><strong>Bold</strong></p><script>steal()</script><iframe></iframe><img src="data:image/png;base64,AAAA">'} legacy=""/>)
    expect(screen.getByRole('heading',{name:'Safe heading'})).not.toHaveAttribute('onclick');expect(screen.queryByRole('link')).not.toBeInTheDocument();expect(document.querySelector('script,iframe,img')).toBeNull()
  })
  it('applies heading and emphasis with the toolbar and supports undo',async()=>{
    const changed=vi.fn();render(<CampaignRichEditor legacy="" onChange={changed} onUploading={()=>{}}/>)
    await pasteArticle('A new heading')
    fireEvent.change(screen.getByLabelText("Paragraph style"),{target:{value:'2'}})
    expect(changed.mock.calls.at(-1)![0].html).toContain('<h2>A new heading</h2>')
    fireEvent.click(screen.getByRole('button',{name:"Undo"}))
    expect(changed.mock.calls.at(-1)![0].html).toBe('<p></p>')
    fireEvent.click(screen.getByRole('button',{name:"Bold"}));fireEvent.click(screen.getByRole('button',{name:"Italic"}))
    expect(screen.getByRole('button',{name:"Bold"})).toHaveAttribute('aria-pressed','true')
    expect(screen.getByRole('button',{name:"Italic"})).toHaveAttribute('aria-pressed','true')
  })
  it('shows upload progress, selects the resulting figure, and edits alt/caption and removes it',async()=>{
    let finish:(url:string)=>void=()=>{}
    vi.mocked(uploadArticleImage).mockImplementation((_file,progress)=>{progress(50);return new Promise(resolve=>{finish=resolve})})
    const changed=vi.fn(),pending=vi.fn();mockApi();render(<CampaignRichEditor legacy="Before image.\n\nAfter image." onChange={changed} onUploading={pending}/>)
    await screen.findByRole('textbox',{name:"Article body"});fireEvent.change(screen.getByLabelText("Upload Inline Image"),{target:{files:[new File(['png'],'a.png',{type:'image/png'})]}})
    expect(await screen.findByText('Uploading image 50%')).toBeInTheDocument();expect(pending).toHaveBeenCalledWith(true)
    await act(async()=>finish(image));fireEvent.change(await screen.findByLabelText("Alternative Text"),{target:{value:'Volunteers prepare supplies'}});fireEvent.change(screen.getByLabelText("Caption"),{target:{value:'Supplies prepared for delivery.'}})
    expect(changed.mock.calls.at(-1)![0].html).toContain('alt="Volunteers prepare supplies"');expect(changed.mock.calls.at(-1)![0].html).toContain('<figcaption>Supplies prepared for delivery.</figcaption>')
    fireEvent.click(screen.getByRole('button',{name:"Remove Image"}));expect(changed.mock.calls.at(-1)![0].html).not.toContain('<figure>');expect(pending).toHaveBeenLastCalledWith(false)
  })
  it('retains the article when an inline image upload fails',async()=>{
    vi.mocked(uploadArticleImage).mockRejectedValue(new Error('Upload failed, try again.'));mockApi();const changed=vi.fn();render(<CampaignRichEditor legacy="Keep this paragraph." onChange={changed} onUploading={()=>{}}/>)
    await screen.findByRole('textbox',{name:"Article body"});fireEvent.change(screen.getByLabelText("Upload Inline Image"),{target:{files:[new File(['png'],'a.png',{type:'image/png'})]}})
    expect(await screen.findByRole('alert')).toHaveTextContent('Upload failed');expect(screen.getByText('Keep this paragraph.')).toBeInTheDocument();expect(changed.mock.calls.at(-1)![0].html).not.toContain('data-article-upload')
  })
  it('saves, remounts, previews desktop/mobile and publishes the same article with cover and summary',async()=>{
    setSession(session);const api=mockApi();vi.mocked(uploadArticleImage).mockResolvedValue(image);let view=visit('/admin/programmes/4/edit')
    fireEvent.change(await screen.findByLabelText(/Summary/),{target:{value:'A short summary for campaign cards.'}})
    await pasteArticle('Our objective. Delivery plan.',paragraph)
    fireEvent.change(screen.getByLabelText("Choose Cover Image"),{target:{files:[new File(['png'],'cover.png',{type:'image/png'})]}})
    fireEvent.change(screen.getByLabelText("Upload Inline Image"),{target:{files:[new File(['png'],'article.png',{type:'image/png'})]}})
    fireEvent.change(await screen.findByLabelText("Caption"),{target:{value:'Supplies ready to deliver.'}})
    fireEvent.click(screen.getByRole('button',{name:"Save Draft"}));await screen.findByText("Draft saved.")
    expect(api.read().summary).toBe('A short summary for campaign cards.');expect(String(api.read().bodyHtml)).toContain('<h2>Our objective</h2>');expect(String(api.read().bodyHtml)).toContain('<figcaption>Supplies ready to deliver.</figcaption>')
    view.unmount();view=visit('/admin/programmes/4/edit');await screen.findByRole('textbox',{name:"Article body"});fireEvent.click(screen.getByRole('button',{name:"Preview"}))
    const preview=screen.getByRole('region',{name:"Preview Article"});expect(within(preview).getByRole('heading',{name:'Our objective'})).toBeInTheDocument();expect(within(preview).getByText('Supplies ready to deliver.')).toBeInTheDocument();fireEvent.click(within(preview).getByRole('button',{name:"Phone"}));expect(preview.querySelector('[data-mobile=true]')).not.toBeNull()
    fireEvent.click(screen.getByRole('button',{name:"Publish"}));await screen.findByText("Campaign saved.");expect(api.read().status).toBe('Upcoming')
    view.unmount();visit('/programmes/community-supplies');expect(await screen.findByRole('heading',{name:'Our objective'})).toBeInTheDocument();expect(await screen.findByRole('link',{name:'Donate to This Campaign'})).toHaveAttribute('href','/donate/new?programme=community-supplies')
  })
  it('keeps an edited draft after save failure and warns before leaving',async()=>{
    const navigation=new EventTarget();vi.stubGlobal('navigation',navigation);vi.spyOn(window,'confirm').mockReturnValue(false)
    setSession(session);const api=mockApi();const base=globalThis.fetch;vi.stubGlobal('fetch',vi.fn((input:RequestInfo|URL,options?:RequestInit)=>options?.method==='PUT'?Promise.resolve(json({title:'Phiên bản đã thay đổi.'},409)):base(input,options)))
    visit('/admin/programmes/4/edit');await pasteArticle('Unsaved paragraph.');fireEvent.click(screen.getByRole('button',{name:"Save Draft"}));expect(await screen.findByRole('alert')).toHaveTextContent('Phiên bản đã thay đổi.');expect(screen.getByRole('textbox',{name:"Article body"})).toHaveTextContent('Unsaved paragraph.')
    const unload=new Event('beforeunload',{cancelable:true});window.dispatchEvent(unload);expect(unload.defaultPrevented).toBe(true);expect(api.read().bodyHtml).toBeNull()
    const back=new Event('navigate',{cancelable:true});Object.assign(back,{navigationType:'traverse'});navigation.dispatchEvent(back);expect(back.defaultPrevented).toBe(true)
  })
})
