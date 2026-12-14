function LinkedText({ value }: { value: string }) {
  return value.split(/(https?:\/\/[^\s<>]+)/g).map((part, index) => /^https?:\/\//.test(part)
    ? <a key={index} href={part} target="_blank" rel="noopener noreferrer">{part}</a> : part)
}
// CMS remains plain text. No HTML from the database is executed or injected.
export function PlainContent({ text }: { text: string }) {
  return <div className="plain-content">{text.split(/\r?\n\s*\r?\n/).filter(Boolean).map((block, index) => {
    const lines = block.split(/\r?\n/), heading = lines.length > 1 && lines[0].length < 100 && !lines[0].includes('http') && !/^\d+[.)]/.test(lines[0])
    return heading ? <section key={index}><h2>{lines[0]}</h2><p><LinkedText value={lines.slice(1).join('\n')} /></p></section>
      : <p key={index}><LinkedText value={block} /></p>
  })}</div>
}
