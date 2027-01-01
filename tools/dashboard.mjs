// One reviewed record per report. Only numeric IDs become GitHub links.
import { readFileSync, writeFileSync } from 'node:fs'
import assert from 'node:assert/strict'

const root = new URL('../', import.meta.url)
const reports = JSON.parse(readFileSync(new URL('compatibility.json',root),'utf8'))
const apps = { 'After Effects':'Ae', 'Photoshop':'Ps', 'Premiere Pro':'Pr', 'Illustrator':'Ai' }
const labels = {
  waiting:'Untested', partial:'Partial', files:'Files only', passed:'Passed',
  issue:'Issue', mixed:'Mixed'
}
const years = new Set([2024,2025,2026,2027])
const issues = new Set()
for (const r of reports) {
  assert(Object.hasOwn(apps,r.app) && Number.isInteger(r.year) && r.year >= 2000 && r.year < 2100)
  assert(typeof r.build === 'string' && /^\d+(\.\d+){1,5}$/.test(r.build))
  assert(['partial','files','passed','issue'].includes(r.result))
  if (r.sample) {
    assert(/^[a-zA-Z0-9 ,.-]+$/.test(r.sample) && ['partial','files'].includes(r.result) && !r.issue)
  } else {
    assert(Number.isSafeInteger(r.issue) && r.issue > 0 && !issues.has(r.issue))
    assert(typeof r.splashcut === 'string' && /^\d+\.\d+\.\d+$/.test(r.splashcut))
    issues.add(r.issue)
  }
  years.add(r.year)
}
const columns = [...years].sort()
function summarize(results) {
  if (results.includes('issue')) return results.includes('passed') ? 'mixed' : 'issue'
  return ['passed','files','partial'].find(key => results.includes(key)) || 'waiting'
}
assert.equal(summarize([]),'waiting')
assert.equal(summarize(['partial','files']),'files')
assert.equal(summarize(['files','issue']),'issue')
assert.equal(summarize(['passed','issue']),'mixed')
const rows = Object.entries(apps).map(([app,icon]) => ({
  app, icon, cells:columns.map(year => summarize(reports.filter(r => r.app === app && r.year === year).map(r => r.result)))
}))
const issueUrl = 'https://github.com/SparksAbhi/splashcut/issues/'
function evidence(r,web) {
  const title = r.app+' '+r.year+' · '+r.build+' · '+labels[r.result]
  const url = issueUrl+r.issue
  const source = r.sample || 'Splashcut '+r.splashcut+' · '+(web ?
    '<a href="'+url+'">Report #'+r.issue+'</a>' : '[Report #'+r.issue+']('+url+')')
  return web ? '<li><strong>'+title+'</strong><span>'+source+'</span></li>' : '- **'+title+'** — '+source
}
const markdown = [
  '| Windows app | '+columns.join(' | ')+' |',
  '| --- |'+' :---: |'.repeat(columns.length),
  ...rows.map(row => '| '+row.app+' | '+row.cells.map(key => labels[key]).join(' | ')+' |'),
  '', ...reports.map(r => evidence(r,false))
]
const html = [
  '<div class="matrix-scroll" tabindex="0" role="region" aria-label="Results by application and release year">',
  '<table aria-label="Reviewed Windows build results">',
  '<thead><tr><th scope="col">Application</th>'+columns.map(y => '<th scope="col">'+y+'</th>').join('')+'</tr></thead>',
  '<tbody>',
  ...rows.map(({app,icon,cells}) => '<tr><th scope="row"><span aria-hidden="true" class="app-icon '+icon+'">'+icon+'</span>'+app+'</th>'+
    cells.map((key,i) => '<td><span class="year" aria-hidden="true">'+columns[i]+'</span><span class="result '+key+'">'+labels[key]+'</span></td>').join('')+'</tr>'),
  '</tbody></table></div>',
  '<h2>Build details</h2>',
  '<ul class="evidence">', ...reports.map(r => evidence(r,true)), '</ul>'
]
for (const [file,lines] of [['README.md',markdown],['docs/index.html',html]]) {
  const url = new URL(file,root)
  const input = readFileSync(url,'utf8').replaceAll('\r\n','\n')
  const start = '<!-- dashboard:start -->', end = '<!-- dashboard:end -->'
  assert(input.split(start).length === 2 && input.split(end).length === 2 && input.indexOf(start) < input.indexOf(end))
  const output = input.slice(0,input.indexOf(start))+[start,...lines,end].join('\n')+input.slice(input.indexOf(end)+end.length)
  if (input !== output) {
    assert(!process.argv.includes('--check'),file+' is out of date. Run node tools/dashboard.mjs')
    writeFileSync(url,output)
  }
}
console.log('Dashboard data validated for '+reports.length+' builds and '+issues.size+' community reports.')
