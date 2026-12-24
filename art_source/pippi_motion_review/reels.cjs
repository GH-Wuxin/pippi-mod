// Run after gallery.ps1. These reels stay outside the mod.
'use strict'
const { readFileSync:read, writeFileSync:write, mkdirSync, existsSync, statSync } = require('node:fs')
const { spawnSync } = require('node:child_process')
const path = require('node:path')
const bin = process.env.PIPPI_VIDEO_TOOLS||'G:/Kdenlive/bin'
const dir = path.resolve(__dirname,'../../../_pippi_performance_157')
const build = path.join(dir,'editing')
mkdirSync(build,{recursive:true})
const deck = JSON.parse(read(path.join(__dirname,'titles.json'),'utf8'))
const cards = new Map(deck.map(c=>[c.id,c]))
const sample = key=>JSON.parse(read(path.join(dir,'reports',(key.endsWith('-detail')?'detail-':'capture-')+key+'.json'),'utf8'))
const normal = 'hand_speed pen_defense stream count_in full_screen_jump miss repeat_slider disco_prince camp_overtime yomi_yori spectate overaim harumachi_clover operation_zenithfall spun_out_mod number_one'.split(' ')
const trio = ['repeat_slider','overaim','miss']
const small = ['hand_speed','pen_defense','repeat_slider','miss']
const cut = trio.flatMap(id=>[id,id+'-detail'])
const notes = {
 repeat_slider:'松开手指，视线跟随折返点',
 overaim:'看准笔的位置，张手接住',
 miss:'踩空后眨眼，重新站稳'
}
function exec(exe,args) {
 const r=spawnSync(path.join(bin,exe+'.exe'),args,{cwd:build,encoding:'utf8',windowsHide:true})
 if(r.status!==0||r.error)throw new Error(String(r.error||r.stderr).slice(-1700))
 return r.stdout
}
const ff = args=>exec('ffmpeg',['-hide_banner','-y','-nostdin','-loglevel','error','-filter_threads','3','-threads','3',...args])
const video=['-an','-c:v','libx264','-threads','6','-preset','fast','-tune','animation','-crf','13','-pix_fmt','yuv420p','-g','30','-bf','2','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-movflags','+faststart']
function check(name,n) {
 const info=JSON.parse(exec('ffprobe',['-v','error','-select_streams','v:0','-count_frames','-show_entries','stream=codec_name,r_frame_rate,width,height,nb_read_frames,duration,pix_fmt','-of','json',name])).streams[0]
 if(info.codec_name!=='h264'||info.r_frame_rate!=='60/1'||info.width!==1280||info.height!==720||info.pix_fmt!=='yuv420p'||Number(info.nb_read_frames)!==n||Math.abs(Number(info.duration)-n/60)>.001)
  throw new Error('Expected '+n+' frames of 720p60 in '+name+', got '+JSON.stringify(info))
 console.log(name, n+' frames', (n/60).toFixed(2)+' s', (statSync(path.join(build,name)).size/1048576).toFixed(1)+' MiB')
}
function renderDetail(key) {
 const clip=sample(key)
 if (clip.fps!==120) throw Error('Use the 120 Hz camera for close-ups')
 const file=key+'.mp4'
 const stamp=path.join(dir,'reports','detail-'+key+'.json')
 if(!existsSync(path.join(build,file))||statSync(stamp).mtimeMs>statSync(path.join(build,file)).mtimeMs) {
  ff(['-framerate','60','-i','../frames/'+key+'/%04d.jpg','-frames:v',String(clip.frames),'-vf','scale=1280:720:in_range=full:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709:flags=lanczos,format=yuv420p',...video,file])
 }
 check(file,clip.frames)
}
const z=n=>String(n).padStart(2,'0')
function time(frame) {
 const t=Math.round(frame*100/60)
 return '0:'+z(Math.floor(t/6000))+':'+z(Math.floor(t/100)%60)+'.'+z(t%100)
}
const ass=[
 '[Script Info]',
 'ScriptType: v4.00+','PlayResX: 1280','PlayResY: 720','ScaledBorderAndShadow: yes','YCbCr Matrix: TV.709',
 '[V4+ Styles]',
 'Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding',
 'Style: Title,Microsoft YaHei UI,44,&H00FFF8FF,&H00FFFFFF,&HCC312239,&H8A24162D,-1,0,0,0,100,100,0,0,1,0.3,1.2,7,0,0,0,1',
 'Style: Sub,Microsoft YaHei UI,24,&H00F6EFF7,&H00FFFFFF,&HBB312239,&HA324162D,0,0,0,0,100,100,0,0,1,0.2,0.75,7,0,0,0,1',
 'Style: Num,Segoe UI,23,&H00FCF4FD,&H00FFFFFF,&HCC312239,&HA324162D,-1,0,0,0,100,100,1.25,0,1,0.1,0.75,9,0,0,0,1',
 'Style: Paint,Segoe UI,12,&H00BDB1FF,&H00FFFFFF,&H00312239,&H0024162D,0,0,0,0,100,100,0,0,1,0,0,7,0,0,0,1',
 '[Events]',
 'Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text'
]
function list(name,keys) {
 const files=['ffconcat version 1.0']
 const labels=ass.slice()
 const meta=[';FFMETADATA1','title=pippi! · '+(name==='closeups'?'三张近景慢放':'战斗演出选集')]
 let start=0
 for(const [i,key] of keys.entries()){
  const info=sample(key)
  const detail=key.endsWith('-detail')
  const file=(detail?'':'../preview/media/')+key+'.mp4'
  files.push('file '+file,'duration '+(info.frames/60).toFixed(7))
  const end=start+info.frames, duration=Math.round(info.frames*1000/60)
  const card=cards.get(info.name)
  const n=name==='closeups'?Math.floor(i/2):i
  const count=name==='closeups'?3:keys.length
  const section=detail?'0.5×   /   近景':name==='closeups'?'1×   /   全身':card.move
  const tint=info.launch>=0?'E6F599':'C5ACFF'
  const number=z(n+1)+' / '+z(count)
  function event(style,caption){
   labels.push('Dialogue: 0,'+time(start)+','+time(end)+','+style+',,0,0,0,,'+caption)
  }
  const text=card.name.replace(/[{}\\]/g,'')
  event('Paint','{\\pos(38,38)\\c&H'+tint+'&\\p1}m 0 2 b 0 -1 5 -1 5 2 l 5 64 b 5 67 0 67 0 64{\\p0}')
  event('Title','{\\pos(57,24)\\fad(66,58)'+(text.length>16?'\\fs35':'')+'}'+text)
  event('Sub','{\\pos(59,77)\\fad(72,58)\\c&H'+tint+'&}'+section+(detail?'　{\\c&HFFF6FD&}'+notes[info.name]:''))
  event('Num','{\\pos(1241,31)\\fad(32,42)}'+number)
  const y=63
  const x=1240-5-count*11
  for(let j=0;j<count;j++){
   const on=n===j
   const paint=on?'\\c&H'+tint+'&':'\\c&HFFF6FD&\\alpha&H'+(j<n?'67':'B9')+'&'
   event('Paint','{\\pos('+(x+11*j)+','+y+')'+paint+'\\p1}m 0 0 l 7 0 7 '+(on?5:3)+' 0 '+(on?5:3)+'{\\p0}')
  }
  if(!detail)meta.push('[CHAPTER]','TIMEBASE=1/60','START='+start,'END='+(end+(name==='closeups'?sample(key+'-detail').frames:0)),'title='+text)
  start=end
 }
 write(path.join(build,name+'.ffconcat'),files.join('\n')+'\n')
 write(path.join(build,name+'.ass'),'\ufeff'+labels.join('\n')+'\n')
 write(path.join(build,name+'.meta'),meta.join('\n')+'\n')
 return start
}
function reel(name,keys){
 if(name==='closeups')for(const k of trio)renderDetail(k+'-detail')
 const frames=list(name,keys)
 const file='../preview/'+name+'.mp4'
 ff(['-f','concat','-safe','0','-i',name+'.ffconcat','-i',name+'.meta','-map','0:v:0','-map_metadata','1','-map_chapters','1','-vf','settb=1/60,setpts=N,ass='+name+'.ass','-r','60','-frames:v',String(frames),...video,file])
 check(file,frames)
}
function preview(){
 list('preview',small)
 const filter='settb=1/60,setpts=N,fps=20,scale=608:342:flags=lanczos:in_color_matrix=bt709:out_color_matrix=bt601,split[v][p];[p]palettegen=stats_mode=diff:reserve_transparent=1[colors];[v][colors]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle'
 ff(['-f','concat','-safe','0','-i','preview.ffconcat','-an','-filter_complex',filter,'-loop','0','../preview/preview.gif'])
 console.log('Preview',statSync(path.join(dir,'preview','preview.gif')).size,'bytes')
}

// Show the contrast between nine moves without releasing the stylus.
// Align the primary poses using only a short hold at the endpoints. A hit or
// gesture in the middle of a take is never sped up to fit its neighbours.
function held() {
 const scenes=[
  [['hand_speed',618],['pen_defense',566],['kiai_time',638]],
  [['jump',666],['harumachi_clover',564],['spectate',592]],
  [['camp_overtime',560],['miss',630],['number_one',590]]
 ]
 const inputs=[],filter=[],groups=[]
 const labels=ass.map(s=>s.replace('PlayResX: 1280','PlayResX: 1920'))
 const meta=[';FFMETADATA1','title=pippi! · 九张握笔动作对照']
 const color=['C5ACFF','DEFF99','92DDFF']
 const event=(a,b,style,content)=>labels.push('Dialogue: 0,'+time(a)+','+time(b)+','+style+',,0,0,0,,'+content)
 let start=0
 for(const [row,scene] of scenes.entries()){
  const takes=scene.map(([key])=>sample(key))
  const beat=Math.max(...takes.map(t=>t.contact))+4
  const length=beat+Math.max(...takes.map(t=>t.frames-t.contact))+5
  const names=scene.map(([key])=>cards.get(key).name)
  const clips=[]
  for(const [col,[key,center]] of scene.entries()){
   const t=takes[col], index=row*3+col
   if(t.launch>=0||t.fps!==60||t.contact<=0)throw new Error('Not a held take '+key)
   inputs.push('-threads','2','-i','../preview/media/'+key+'.mp4')
   const initial=beat-t.contact
   const tail=length-initial-t.frames
   filter.push('['+index+':v]settb=1/60,setpts=N,crop=736:720:'+(center-368)+':0,scale=640:626:flags=lanczos,setsar=1,tpad=start_mode=clone:stop_mode=clone:start='+initial+':stop='+tail+'[v'+index+']')
   clips.push('[v'+index+']')
   const x=640*col+320
   const style='\\c&H'+color[col]+'&'
   event(start,start+length,'Title','{\\an5\\pos('+x+',671)\\fs49\\fad(45,55)}'+names[col])
   const bar=(left,width,alpha)=>'{\\pos('+left+',625)\\p1'+style+'\\alpha&H'+alpha+'&}m 0 0 l '+width+' 0 '+width+' 4 0 4{\\p0}'
   event(start,start+length,'Paint',bar(x-320,640,'93'))
   for(const tick of new Set([t.contact,...t.marks])){
    const pts=start+initial+tick
    event(pts-2,pts+10,'Paint',bar(x-320,640,'00').replace('\\p1','\\p1\\fad(18,135)'))
   }
  }
  const g='row'+row
  filter.push(clips.join('')+'hstack=inputs=3:shortest=1,trim=end_frame='+length+',settb=1/60,setpts=N['+g+']')
  groups.push('['+g+']')
  meta.push('[CHAPTER]','TIMEBASE=1/60','START='+start,'END='+(start+length),'title='+names.join('  ·  ').replace('#','\\#'))
  console.log(names.join('  /  '),'accent',start+beat,'frames',length)
  start+=length
 }
 filter.push(groups.join('')+'concat=n=3:v=1:a=0,settb=1/60,setpts=N,pad=1920:720:0:0:color=0x201E32,drawbox=x=638:y=0:w=4:h=626:c=0x201E32:t=fill,drawbox=x=1278:y=0:w=4:h=626:c=0x201E32:t=fill,ass=held.ass[out]')
 write(path.join(build,'held.ass'),'\ufeff'+labels.join('\n')+'\n')
 write(path.join(build,'held.meta'),meta.join('\n')+'\n')
 const dest='../preview/'
 const movie=dest+'held.mp4'
 ff([...inputs,'-f','ffmetadata','-i','held.meta','-map_chapters','9','-map_metadata','9','-filter_complex_threads','3','-filter_complex',filter.join(';'),'-map','[out]','-r','60','-frames:v',String(start),...video,movie])
 const record=JSON.parse(exec('ffprobe',['-v','error','-select_streams','v:0','-count_frames','-show_streams','-show_chapters','-of','json',movie]))
 const stream=record.streams[0]
 if(stream.r_frame_rate!=='60/1'||+stream.nb_read_frames!==start||stream.width!==1920||stream.height!==720||record.chapters.length!==3)throw Error('Timing or chapter count changed')
 ff(['-i',movie,'-an','-filter_complex','fps=20,scale=864:324:flags=lanczos:in_color_matrix=bt709:out_color_matrix=bt601,split[v][p];[p]palettegen=stats_mode=diff:reserve_transparent=1[colors];[v][colors]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle','-loop','0',dest+'held.gif'])
 console.log('Held',start,'frames',statSync(path.resolve(build,dest+'held.gif')).size,'bytes')
}

const only=process.argv.slice(2)
if(!only.length||only.includes('highlights'))reel('highlights',normal)
if(!only.length||only.includes('closeups'))reel('closeups',cut)
if(!only.length||only.includes('preview'))preview()
if(only.includes('held'))held()
