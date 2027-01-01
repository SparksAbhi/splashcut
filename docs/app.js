'use strict'
const $ = id => document.getElementById(id)
const designs = [
  ['wall', 'The Last Wall', 'Mikasa', '#bd4532', 'A scarf unravels into birds. Inside Mikasa’s jacket, one last figure walks toward the sunset.'],
  ['august', 'August Line', 'Rei', '#568fc6', 'A seaside train threads through the sunflowers. A few petals and a gull escape into your desktop.'],
  ['velvet', 'Velvet Eclipse', 'Robin & Hancock', '#a93b6c', 'Gold traces the curve of a crescent moon, a white serpent and two figures facing opposite horizons.'],
  ['midnight', 'Seven After Midnight', 'Ensemble', '#844e86', 'Seven faces share the last light of an eclipse. A red scarf ties the foreground together.'],
  ['reze', 'Reze', 'Chainsaw Man', '#428083', 'One red flower against cool, fractured light. The curve of a white sleeve gives way to the desktop.'],
  ['overdrive', 'Overdrive', 'Coastal escape', '#405da9', 'The car takes the coast road. A gust takes the hat. Five friends race the last light of summer.'],
  ['goldfish', 'Goldfish Run', 'Summer festival', '#286b99', 'One torn paper scoop, eight startled friends and a goldfish making a spectacular getaway.']
]
const rail = document.querySelector('.rail')
const chips = [...document.querySelectorAll('.chips button')]
const pages = ['gallery','studio','setup','compatibility']
const product = $('product')
const requested = new URLSearchParams(location.search).get('app')
for (const option of product.options) if (option.text === requested) option.selected = true
function creditHint() {
  $('creditHint').textContent = !$('studio').hidden && product.value !== 'Ae'
    ? 'Your credit is included in the exported PNG.'
    : 'Preview your credit here, then enter it in the Windows app.'
}
const reduced = matchMedia('(prefers-reduced-motion: reduce)')
function reveal(element, distance, duration) {
  if (reduced.matches || !element.animate) return
  element.getAnimations().forEach(animation => animation.cancel())
  element.animate([
    {opacity: .35, transform: 'translateY('+distance+'px)'},
    {opacity: 1, transform: 'translateY(0)'}
  ], {duration, easing: 'cubic-bezier(.2,.7,.2,1)'})
}
let index = -1
function route() {
  const page = pages.includes(location.hash.slice(1)) ? location.hash.slice(1) : 'gallery'
  for (const name of pages) $(name).hidden = name !== page
  $('byline').hidden = page === 'setup' || page === 'compatibility'
  creditHint()
  for (const link of document.querySelectorAll('nav a')) {
    if (link.hash === '#' + page) link.setAttribute('aria-current','page')
    else link.removeAttribute('aria-current')
  }
  window.scrollTo(0,0)
  if (index >= 0) reveal($(page), 8, 230)
}
addEventListener('hashchange', route)
route()
designs.forEach(([id,title,,tone],i) => {
  const btn = document.createElement('button')
  const img = new Image()
  img.src = 'art/'+id+'-1x.png'
  img.alt = ''
  btn.style.setProperty('--tone',tone)
  btn.append(img,title)
  btn.onclick = () => show(i)
  rail.append(btn)
})
function show(i) {
  const target = (i+designs.length)%designs.length
  if (target === index) return
  index = target
  const [id,title,who,hue,note] = designs[index]
  $('stage').style.setProperty('--hue',hue)
  $('num').textContent = String(index+1).padStart(2,'0')
  $('title').textContent = title
  $('title').classList.toggle('long',title.length>12)
  $('title').classList.toggle('compact', id === 'midnight')
  document.querySelector('.backdrop').style.setProperty('--image','url("art/'+id+'-1x.png")')
  reveal($('description'), 6, 190)
  $('note').textContent = note
  const src = 'art/'+id+'-2x.png'
  $('png').href = src
  const art = $('art')
  art.onload = () => {
    if (index === target) reveal(art.parentElement, 10, 260)
  }
  art.src = src
  $('art').alt = title+' splash featuring '+who
  Array.from(rail.children).forEach((b,j) => b.setAttribute('aria-pressed',j===index))
  const b = rail.children[index]
  if (rail.scrollWidth > rail.clientWidth) {
    const left = b.getBoundingClientRect().left - rail.getBoundingClientRect().left
    if (left < 0 || left+b.clientWidth > rail.clientWidth)
      rail.scrollBy({left: left - (rail.clientWidth-b.clientWidth)/2, behavior: reduced.matches ? 'instant' : 'smooth'})
  }
}
$('prev').onclick = () => show(index-1)
$('next').onclick = () => show(index+1)
addEventListener('keydown',e => {
  if ($('gallery').hidden || e.altKey || e.ctrlKey || e.metaKey || e.target.matches('input,textarea,select')) return
  if (e.key === 'ArrowRight') show(index+1)
  if (e.key === 'ArrowLeft') show(index-1)
})
chips.forEach(btn => btn.onclick = () => {
  $('stage').dataset.bg = btn.dataset.bg
  chips.forEach(b => b.setAttribute('aria-pressed',b===btn))
})
chips[0].click()
show(0)
for (const box of document.querySelectorAll('.screen')) {
  const overlay = document.createElement('div')
  overlay.className = 'overlay'
  overlay.innerHTML = '<b></b>© 1992–2026 Adobe. All rights reserved.<br>For more details and legal notices, go to the About After Effects screen.<div>Initializing MediaCore</div>'
  box.append(overlay)
}
function previewCredit() {
  const field = $('credit')
  const name = field.value.trim() || 'Splashcut'
  const n = new TextEncoder().encode(name).length
  const valid = n<=32 && !/[\p{C}=$]/u.test(name)
  field.setCustomValidity(valid?'':'Use up to 32 UTF-8 bytes without control characters, = or $.')
  $('length').textContent = valid ? n+' / 32 bytes' : 'Unsupported credit'
  $('length').style.color = valid?'':'#ff966f'
  document.querySelectorAll('.overlay b').forEach(b => b.textContent = 'Artwork by '+name)
}
$('credit').oninput = () => {
  previewCredit()
  if (product.value !== 'Ae') draw()
}
$('type').onchange = () => document.querySelector('#gallery .overlay').hidden = !$('type').checked
previewCredit()

const styles = ['Ink and vermilion double exposure','Sunlit watercolor landscapes','Gold leaf and midnight velvet','Retro racing poster','Lanterns and luminous water']
for (const s of styles) $('style').add(new Option(s,s))
function makePrompt() {
  const subject = $('subject').value.trim() || $('subject').placeholder
  $('prompt').value = 'Create a square, high-resolution transparent PNG cutout for a motion designer’s launch screen. '+subject+'. Art direction — '+$('style').value+'. Show a single moment with a clear silhouette, expressive movement and one detail breaking away from the main shape. Use a strong focal point and legible shapes at thumbnail size. Keep the entire silhouette inside the square with 4% clear margin. Genuine alpha around and through the composition. No backdrop, checkerboard, text, logos, borders or watermarks. The application panel will be added separately.'
  $('copied').textContent = ''
}
$('subject').oninput = $('style').onchange = makePrompt
makePrompt()
$('copy').onclick = async () => {
  try {
    await navigator.clipboard.writeText($('prompt').value)
    $('copied').textContent = 'Copied'
  } catch {
    $('prompt').select()
    $('copied').textContent = 'Press Ctrl+C to copy'
  }
}
let cutout
const canvas = $('canvas')
function draw() {
  const png = product.value !== 'Ae'
  document.querySelector('#studio .overlay').hidden = png
  $('exportLabel').textContent = png ? 'Export PNG' : 'Export .splashcut'
  const c = canvas.getContext('2d')
  const accent = $('accent').value
  const panel = $('panel').value
  c.setTransform(2,0,0,2,0,0)
  c.clearRect(0,0,766,516)
  const gradient = c.createLinearGradient(60,0,320,470)
  gradient.addColorStop(0,panel)
  gradient.addColorStop(1,'#0c0e1c')
  c.fillStyle = gradient
  c.beginPath()
  c.roundRect(8,11,406,474,23)
  c.fill()
  c.strokeStyle = accent+'70'
  for (let i=0;i<5;i++) {
    c.beginPath()
    c.moveTo(8,146+i*5)
    c.bezierCurveTo(140,215-i*6,270,100+i*9,414,163)
    c.stroke()
  }
  c.fillStyle = accent
  c.beginPath()
  c.roundRect(38,56,51,51,11)
  c.fill()
  c.font = 'bold 25px Arial'
  c.fillText('Adobe',100,77)
  c.fillStyle = '#fff'
  c.fillText(product.selectedOptions[0].text,100,104)
  if (png) {
    c.font = 'bold 13px Arial'
    c.fillText('Artwork by '+($('credit').value.trim() || 'Splashcut'),38,133,245)
  }
  c.fillStyle = '#111420'
  c.font = 'bold 30px Arial'
  c.fillText(product.value,44,92)
  if (cutout) {
    const scale = Math.min(460/cutout.width,500/cutout.height)*Number($('size').value)/100
    const w = cutout.width*scale, h = cutout.height*scale
    c.imageSmoothingQuality = 'high'
    c.drawImage(cutout,530-w/2,258-h/2,w,h)
  } else {
    c.fillStyle = '#ffffffa0'
    c.font = '14px Arial'
    c.fillText('Your illustration',530,264)
  }
}
$('upload').onchange = async () => {
  const f = $('upload').files[0]
  if (!f) return
  $('export').disabled = true
  try {
    if (f.size>25000000 || !['image/png','image/webp'].includes(f.type)) throw Error()
    const next = await createImageBitmap(f)
    cutout?.close()
    cutout = next
    draw()
    $('export').disabled = false
    $('status').textContent = 'Ready to export. Open your file with Import design in the Windows app.'
  } catch { $('status').textContent = 'Choose a readable PNG or WebP under 25 MB.' }
}
for (const id of ['size','accent','panel']) $(id).oninput = draw
product.onchange = () => {
  creditHint()
  draw()
  $('status').textContent = 'Use Import design in Splashcut for '+product.selectedOptions[0].text+'.'
}
draw()
$('export').onclick = () => {
  if (product.value !== 'Ae') {
    if (!$('credit').reportValidity()) return
    const download = document.createElement('a')
    download.href = canvas.toDataURL('image/png')
    download.download = 'splashcut-'+product.value+'.png'
    download.click()
    $('status').textContent = 'PNG exported with your credit. Import it in Splashcut for '+product.selectedOptions[0].text+'.'
    return
  }
  const images = []
  let total = 0
  for (const scale of [1,2,1.5]) {
    const out = document.createElement('canvas')
    out.width = 766*scale
    out.height = 516*scale
    const c = out.getContext('2d')
    c.imageSmoothingQuality = 'high'
    c.drawImage(canvas,0,0,out.width,out.height)
    const png = out.toDataURL().split(',')[1]
    images.push(png)
    total += Math.ceil(atob(png).length/8)*8
  }
  if (total>3711656) {
    $('status').textContent = 'Too large for the DLL. Lower Art size and export again.'
    return
  }
  const link = document.createElement('a')
  link.href = URL.createObjectURL(new Blob([JSON.stringify({format:'splashcut-v1',images})],{type:'application/octet-stream'}))
  link.download = 'design.splashcut'
  link.click()
  setTimeout(()=>URL.revokeObjectURL(link.href),30000)
  $('status').textContent = 'Exported all three sizes. Choose Import design in Splashcut and select the file.'
}
