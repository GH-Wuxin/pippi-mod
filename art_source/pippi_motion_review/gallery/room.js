(() => {
'use strict'
const $ = id => document.getElementById(id)
const el = (tag, cls, title) => {
  const node = document.createElement(tag)
  if (cls) node.className = cls
  if (title != null) node.textContent = title
  return node
}
const icon = id => {
  const s = document.createElementNS('http://www.w3.org/2000/svg','svg')
  const use = document.createElementNS(s.namespaceURI,'use')
  use.setAttribute('href','#'+id)
  s.setAttribute('aria-hidden','true')
  s.append(use)
  return s
}
const pad = n => String(n).padStart(3,'0')
const clamp = (n, lo, hi) => Math.max(lo, Math.min(hi,n))
const clean = s => s.toLowerCase().replace(/[^#\p{L}\p{N}]+/gu,'')
const video = $('video')
const clips = window.motionRoom.takes
const cards = window.motionRoom.cards
const idle = {id:'idle', name:'待机与转笔', type:'待机', move:'呼吸、眨眼，摊开手让笔自己转一圈'}
const all = new Map()
const buttons = new Map()
let selected, clip, variant, visible = [], query = '', type = '全部', pen = 'any'
let focus = 'wide', cycle = true, frame = 0, playing = false
let drag = false, resume = false, light = false, generation = 0, nextDraw = 0
const cams = ['wide','hand','head']
const titles = {wide:'全身',hand:'手部',head:'眼神'}
const speed = () => Number($('rate').value)
const hint = document.createElement('span')
function mode(group, test) {
  for (const btn of $(group).querySelectorAll('button')) {
    const on = test(btn.dataset)
    btn.classList.toggle('on',on)
    btn.setAttribute('aria-pressed',String(on))
  }
}
function tick(time) {
  if(!clip || !Number.isFinite(time)) return
  frame = clamp(Math.floor(time*60+.01),0,clip.frames-1)
  if (!drag) $('scrub').value = frame
  $('scrub').style.setProperty('--at',(100*frame/(clip.frames-1)).toFixed(3)+'%')
  $('frame').firstChild.nodeValue = pad(frame+1)
  hint.textContent = ' / '+pad(clip.frames)
  if (focus === 'wide') {
    video.style.transform = 'none'
    return
  }
  const points = clip[focus]
  let x = 0, y = 0, sum = 0
  for(let k=-5;k<=5;k++) {
    const i = clamp(frame+k,0,clip.frames-1)*2
    const w = 6-Math.abs(k)
    x += points[i]*w
    y += points[i+1]*w
    sum += w
  }
  const z = focus==='head' ? 2.62 : 2.12
  const px = clamp(.50-x*z/(1280*sum), 1-z, 0)
  const py = clamp(.50-y*z/(720*sum), 1-z, 0)
  video.style.transform = 'translate('+(px*100)+'%,'+(py*100)+'%) scale('+z+')'
}
function renderLoop() {
  if (!playing || drag) return
  if ('requestVideoFrameCallback' in video) {
    nextDraw = video.requestVideoFrameCallback((_,meta) => {
      if (!drag && playing) tick(meta.mediaTime)
      renderLoop()
    })
  } else {
    nextDraw = requestAnimationFrame(() => {
      if (!drag && playing) tick(video.currentTime)
      renderLoop()
    })
  }
}
function playState(on) {
  playing = on
  $('cover').classList.toggle('playing',on)
  $('playMark').setAttribute('href',on ? '#pause':'#play')
  $('toggle').setAttribute('aria-label',on?'暂停':'播放')
  if ('cancelVideoFrameCallback' in video) video.cancelVideoFrameCallback(nextDraw)
  else cancelAnimationFrame(nextDraw)
  if (on) renderLoop()
}
function play() {
  if (!clip) return
  video.playbackRate=speed()
  video.play().catch(() => { if(video.paused) playState(false) })
}
function toggle(){ if(video.paused) play(); else video.pause() }
function seek(n) {
  if(!clip) return
  const target = clamp(n,0,clip.frames-1)
  video.currentTime=(target+.18)/60
  tick(video.currentTime)
}
function stopAt(n) {
  video.pause()
  playState(false)
  seek(n)
}
function camera(name) {
  focus=name
  mode('camera',b=>b.cam===name)
  $('angle').textContent=titles[name]+'  ·  60 FPS'
  tick((frame+.1)/60)
}
function locate() {
  if(!selected || selected.id==='idle')return
  const list=$('list'), item=buttons.get(selected.id)
  if(!item || !item.parentNode)return
  const a=list.getBoundingClientRect(), b=item.getBoundingClientRect()
  if(b.top < a.top+4 || b.bottom > a.bottom-4)
    list.scrollTop+=b.top-a.top-(a.height-b.height)/2
}
function updateList(reset) {
  const active = $('list')
  const words=query.trim().split(/\s+/).filter(Boolean).map(clean)
  visible=cards.filter(c=>
    (type==='全部'||c.type===type||type==='联机'&&c.party||type==='差异'&&(clips[c.id+'-light']||clips[c.id+'-light-solo'])) &&
    (pen==='any'||(pen==='fly')===c.fly) &&
    words.every(w=>c.search.includes(w)))
  active.replaceChildren(...visible.map(c=>buttons.get(c.id)))
  if (!visible.length) {
    const empty=el('p','empty','没找到符合条件的卡牌')
    const clear=el('button',null,'清除筛选')
    clear.onclick=resetFilters
    empty.append(clear)
    active.append(empty)
  }
  $('count').textContent=String(visible.length)
  $('prevCard').disabled=$('nextCard').disabled=visible.length===0
  if(reset)active.scrollTop=0
  mode('filter',d=>d.type===type)
  mode('pen',d=>d.pen===pen)
}
function resetFilters() {
  query=$('search').value=''
  type='全部'
  pen='any'
  updateList(true)
}
function initList() {
  for(const [i,c] of cards.entries()) {
    c.no=i+1
    c.fly=clips[c.id].launch>=0
    c.search=clean([c.name,c.id,c.move,c.light,c.type,c.party?'联机':'',c.fly?'飞笔离手':'全程握笔',pad(i+1)].join(' '))
    all.set(c.id,c)
    const b=el('button','list-item')
    b.dataset.key=c.id
    b.title=c.name+' · '+c.move
    const cover=el('img','thumb')
    cover.loading='lazy'
    cover.alt=''
    cover.src='./media/'+c.id+'.jpg'
    cover.style.objectPosition=(100*clips[c.id].anchor[0]/1280)+'% 50%'
    const labels=el('span','item-text')
    const summary=el('span','entry-meta')
    summary.append(el('small',null,pad(c.no)),el('span',null,c.type))
    if(c.party)summary.append(el('span',null,'联机'))
    if(c.fly) {
      const tag=el('span','air')
      tag.append(icon('air'),document.createTextNode('离手'))
      summary.append(tag)
    }
    labels.append(el('span','entry-name',c.name),summary)
    b.append(cover,labels,el('span','badges',(clips[c.id].frames/60).toFixed(1)+'s'))
    b.onclick=()=>choose(c,true)
    buttons.set(c.id,b)
  }
  all.set('idle',idle)
  $('total').textContent=cards.length+' 张卡牌'
  const flying=cards.filter(c=>c.fly).length
  $('flyCount').textContent=flying
  $('holdCount').textContent=cards.length-flying
  $('frame').append(document.createTextNode('001'),hint)
  updateList(true)
}
function versions(c) {
  const tabs=[]
  for (const [suffix,label] of [['','普通'],['-plus','普通+'],['-light','Light'],['-light-plus','Light+'],['-light-solo','Light 单目标']]) {
    const key=c.id+suffix
    if(!clips[key])continue
    const b=el('button',null,c.id==='overaim'&&!suffix?'普通 双目标':label)
    b.dataset.take=key
    b.onclick=()=>{
      if(variant===key)return
      light=suffix.includes('light')
      choose(c,true,key)
    }
    tabs.push(b)
  }
  $('editions').replaceChildren(...tabs)
  mode('editions',b=>b.take===variant)
  $('editions').parentNode.hidden=c===idle
  $('note').textContent= c.id==='overaim'?'双目标与单目标示例':c.light?'普通与 Light 分开编排': c.hit?'两种模式的演示段数不同':'普通与 Light 共用动作'
}
function addJump(title,index) {
  if(index<0)return
  const b=el('button',null,title)
  b.title='停在第 '+(index+1)+' 帧'
  b.onclick=()=>stopAt(index)
  $('jumps').append(b)
}
function showBeats(){
  $('jumps').replaceChildren()
  $('beats').replaceChildren()
  const marks=clip.marks.filter(n=>n>=0&&n<clip.frames)
  for(const [i,n] of marks.entries()){
    const b=el('button')
    b.style.left=(n*100/(clip.frames-1))+'%'
    b.title='第 '+(n+1)+' 帧'
    b.setAttribute('aria-label','跳到第 '+(i+1)+' 拍')
    b.onclick=()=>stopAt(n)
    $('beats').append(b)
  }
  if(selected===idle){
    addJump('松手',215)
    addJump('旋转',236)
    addJump('接住',261)
  } else if(clip.launch>=0) {
    addJump('松手',clip.launch)
    addJump('轨迹',marks.length>0 ? marks[Math.floor((marks.length-1)*.5)] : Math.round((clip.launch+clip.catch)/2))
    addJump('接住',clip.catch)
  } else if(marks.length>=2){
    addJump('首拍',marks[0])
    addJump('末拍',marks.at(-1))
  } else if (selected.id==='miss') {
    addJump('扑空',clip.contact)
    addJump('回神',clip.contact+29)
  } else {
    addJump('动作重点',clip.contact)
  }
}
function choose(c,run,key) {
  if(!c)return
  selected=c
  variant=key||(light&&clips[c.id+'-light']?c.id+'-light':light&&clips[c.id+'-light-solo']?c.id+'-light-solo':c.id)
  clip=clips[variant]
  if(!clip) return
  const id=++generation
  video.pause()
  playState(false)
  drag=resume=false
  $('fault').hidden=true
  $('scrub').max=clip.frames-1
  const away=clip.launch>=0
  $('method').dataset.away=away?'yes':'no'
  $('method').textContent=c===idle?'转笔':away?'离手演出':'全程握笔'
  $('category').textContent=c.type+(c.party?' · 联机':'')
  $('ordinal').textContent=c===idle?'IDLE':'Nº '+pad(c.no)
  $('title').textContent=c.name
  $('description').textContent=variant.endsWith('-solo')?'单目标命中后回接':variant.includes('-light')&&c.light ? c.light:c.move
  $('stamp').textContent=c.name
  document.title=c.name+' · pippi! 战斗演出'
  for(const [key,b] of buttons) {
    const active=key===c.id
    b.setAttribute('aria-current',String(active))
    const take=active?clip:light&&(clips[key+'-light']||clips[key+'-light-solo'])||clips[key]
    const badge=b.querySelector('.badges')
    const duration=(take.frames/60).toFixed(1)+'s'
    if (badge.textContent!==duration)badge.textContent=duration
  }
  $('idle').setAttribute('aria-current',String(c===idle))
  versions(c)
  showBeats()
  locate()
  try { history.replaceState(null,'','#'+variant) } catch {}
  video.poster='./media/'+variant+'.jpg'
  video.src='./media/'+variant+'.mp4'
  video.muted=true
  video.defaultPlaybackRate=speed()
  video.onloadedmetadata=()=>{
    if (id!==generation)return
    video.playbackRate=speed()
    if(!run)stopAt(Math.max(0,clip.contact))
  }
  video.onerror=()=>{if(id===generation){$('fault').hidden=false;playState(false)}}
  video.load()
  tick(0)
  if(run)play()
}
function next(direction){
  if(!visible.length)return
  const n=visible.indexOf(selected)
  choose(visible[n<0 ? (direction===1?0:visible.length-1):(n+direction+visible.length)%visible.length],true)
}
function full(){
  if(document.fullscreenElement)document.exitFullscreen().catch(()=>{})
  else if($('theatre').requestFullscreen)$('theatre').requestFullscreen().catch(()=>{})
  else if(video.webkitEnterFullscreen)video.webkitEnterFullscreen()
}
function activateHash() {
  const key=location.hash.slice(1)
  const name=key.split('-')[0]
  const c=all.get(name)||all.get('hand_speed')||cards[0]
  light=key.includes('-light')
  choose(c,!matchMedia('(prefers-reduced-motion: reduce)').matches,clips[key]?key:null)
}
video.addEventListener('playing',()=>playState(true))
video.addEventListener('pause',()=>playState(false))
video.addEventListener('seeked',()=>{if(video.paused)tick(video.currentTime)})
video.addEventListener('ended',()=>{
  if(drag)return
  if(cycle||!visible.length){seek(0);play()}else next(1)
})
$('scrub').addEventListener('pointerdown',e=>{
  drag=true
  resume=!video.paused
  e.currentTarget.setPointerCapture(e.pointerId)
  video.pause()
})
$('scrub').oninput=e=>seek(Number(e.target.value))
function drop() {
  if(!drag)return
  drag=false
  tick(video.currentTime)
  if(resume)play()
  resume=false
}
$('scrub').onpointerup=drop
$('scrub').onpointercancel=drop
$('scrub').onchange=drop
$('cover').onclick=$('toggle').onclick=toggle
$('rate').onchange=()=>{video.playbackRate=speed()}
$('prevCard').onclick=()=>next(-1)
$('nextCard').onclick=()=>next(1)
$('prevFrame').onclick=()=>stopAt(frame-1)
$('nextFrame').onclick=()=>stopAt(frame+1)
$('playMode').onclick=()=>{
  cycle=!cycle
  $('modeIcon').setAttribute('href',cycle?'#repeat':'#series')
  $('playMode').querySelector('span').textContent=cycle?'单张循环':'依次连播'
  $('playMode').setAttribute('aria-label',cycle?'单张循环':'依次连播')
}
$('fill').onclick=full
$('camera').onclick=e=>{const b=e.target.closest('button');if(b)camera(b.dataset.cam)}
$('filter').onclick=e=>{const b=e.target.closest('button');if(b){type=b.dataset.type;updateList(true)}}
$('pen').onclick=e=>{const b=e.target.closest('button');if(b){pen=b.dataset.pen;updateList(true)}}
$('search').oninput=e=>{query=e.target.value;updateList(true)}
$('search').onkeydown=e=>{
  if(e.key==='Enter'&&!e.isComposing&&visible.length){
    choose(visible[0],true)
    e.target.blur()
  }
}
$('reset').onclick=resetFilters
$('locate').onclick=()=>{if(!visible.includes(selected))resetFilters();locate()}
$('idle').onclick=()=>choose(idle,true)
// An optional pair of real client recordings. The ordinary clip keeps
// its exact position and playing state while the comparison is open.
const game = $('game'), battle = $('battle'), chapter = $('gameChapter')
const recordings = window.motionRoom.recordings || {}
const canCompare = recordings.normal?.length && recordings.light?.length
  && recordings.normal.length===recordings.light.length
  && recordings.normal.every((row,i)=>row.id===recordings.light[i].id)
if(canCompare){
  $('showGame').hidden=$('tipGame').hidden=false
  let reel='', resumeClip=false, cue=0, changing=false
  const playGame = () => battle.play().catch(()=>{})
  function jump(n){
    const row=recordings[reel][n]
    if(!row)return
    cue=n
    chapter.selectedIndex=n
    if(!changing){
      battle.currentTime=row.start/60
      playGame()
    }
  }
  function openReel(name,n){
    reel=name
    changing=true
    battle.pause()
    mode('gameMode',d=>d.reel===reel)
    const rows=recordings[name]
    chapter.replaceChildren(...rows.map((row,i)=>new Option(String(i+1).padStart(2,'0')+'  '+row.name,String(i))))
    jump(n)
    const url='./combat-'+reel+'.mp4'
    $('rawGame').href=url
    battle.src=url
    battle.load()
    playGame()
  }
  battle.addEventListener('loadedmetadata',()=>{
    if(!game.open)return
    changing=false
    jump(cue)
  })
  battle.addEventListener('timeupdate',()=>{
    if(!game.open||changing||battle.seeking||!recordings[reel])return
    const frameNow=battle.currentTime*60+.01
    const rows=recordings[reel]
    let i=0
    while(i+1<rows.length&&rows[i+1].start<=frameNow)i++
    if(i!==cue){chapter.selectedIndex=i;cue=i}
  })
  chapter.onchange=()=>jump(chapter.selectedIndex)
  $('gameMode').querySelectorAll('button').forEach(b=>b.onclick=()=>{
    if(reel!==b.dataset.reel)openReel(b.dataset.reel,cue)
    else jump(cue)
  })
  $('showGame').onclick=()=>{
    resumeClip=!video.paused
    video.pause()
    game.showModal()
    const id=selected?.id
    openReel(light?'light':'normal',Math.max(0,recordings.normal.findIndex(row=>row.id===id)))
  }
  $('dismissGame').onclick=()=>game.close()
  game.onclose=()=>{
    battle.pause()
    battle.removeAttribute('src')
    battle.load()
    if(resumeClip)play()
  }
}
$('showHelp').onclick=()=>$('help').showModal()
$('dismiss').onclick=()=>$('help').close()
document.addEventListener('keydown',e=>{
  if(e.key===' ' && e.target.matches('button:focus-visible') && !e.target.matches('#cover,#toggle'))return
  if(e.altKey||e.ctrlKey||e.metaKey||e.isComposing||$('help').open||game.open||e.target.matches('input,select,textarea'))return
  let done=true
  switch(e.key.toLowerCase()) {
    case ' ': toggle();break
    case 'arrowleft':stopAt(frame-1);break
    case 'arrowright':stopAt(frame+1);break
    case 'arrowup':next(-1);break
    case 'arrowdown':next(1);break
    case '/':$('search').focus();break
    case 'z':camera(cams[(cams.indexOf(focus)+1)%cams.length]);break
    case 'f':full();break
    default:done=false
  }
  if(done)e.preventDefault()
})
window.addEventListener('hashchange',activateHash)
initList()
activateHash()
camera('wide')
})()
