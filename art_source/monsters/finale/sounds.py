"""Build the new cues from the mod's existing recordings, never a tone generator.
Each layer is source, pitch ratio, gain and optional offset in milliseconds.
See the source folders' attribution notes before distributing a build.
"""
from pathlib import Path
import numpy as np,soundfile as sf
from scipy.signal import resample_poly
from fractions import Fraction
import hashlib,json
audio=Path(__file__).resolve().parents[3]/'Pippi/audio/monsters'
out=audio/'finale';out.mkdir(exist_ok=True)
r=48000
paths=dict(a='act2',e='ensemble',g='hive_elites',m='main_menu',d='drum_beasts',r='rattle',b='approach_bug')
spec='''
wind .30 a.breath:1.26:.5 e.rustle:1.45:.4
hurt .20 a.snap:.94:.7 e.rustle:1.6:.4
accent .32 m.finish:1.19:.43 d.don_1:1.13:.45
drop .27 a.key_z:.84:.88 a.drop:1.19:.42
jack .105 a.key_x:1.22:.82 m.tick:1.03:.34
hold .45 a.spring:.75:.6 a.lift:1.26:.7
lift .39 a.drop:.73:.73 a.key_z:.77:.62
loose .23 a.squish:1.16:.9 a.key_x:.91:.39
tail .26 e.snap:1.19:.6 a.stick:.86:.7
crack .34 b.crack:1.06:.85 a.spring:1.29:.38
early .20 g.light:1.56:.62 a.stick:1.3:.69
late .54 a.drop:.67:.72 g.light:.61:.61 a.stick:.72:.46
tune .55 a.spring:1.20:.61 g.light:1.5:.49:61 g.light:.89:.5:170
key .26 a.key_z:.73:.77 r.red:1.31:.45
faster .49 a.key_x:1.14:.65 a.key_x:1.32:.65:63 a.key_x:1.55:.67:125
stomp .33 e.stamp:.91:.82 d.don_2:.9:.46
cheer .17 e.clap:.9:.83 e.down:1.11:.56 d.don_1:1.15:.42
shout .59 r.thunder:.87:.77 e.crash:1.25:.34 e.clap:.68:.46
bow .49 e.rustle:.88:.56 a.stick:.8:.7:106
rally .51 d.gather:1.18:.6 e.clap:1.06:.63:176 e.clap:1.11:.61:264
point .24 a.snap:1.32:.64 m.clap:.96:.55 g.light:1.21:.32
dance .11 m.clap:1.16:.68 a.key_x:.86:.59
pose .44 m.finish:.88:.54 a.boom:1.14:.72 m.clap:.85:.54
freeze .33 a.snap:1.42:.82 m.hover:.97:.45
spin .43 e.reverse:1.31:.65 a.snap:1.14:.7:180
tick .14 m.tick:1.13:.69 a.stick:1.1:.48
clear .54 m.finish:1.12:.65 g.light:1.52:.54:64
don .33 d.don_1:1.07:.79 g.light:1.43:.35
rim .135 d.kat_left:1.06:.85 m.tick:1.33:.38
cut .63 g.pluck:1.11:.56 g.pluck:1.4:.59:76 g.pluck:1.66:.57:152 g.light:1.6:.49:208
gem .18 g.light:1.24:.73 g.pluck:1.23:.58 d.rim:1.24:.56
bad .19 r.muffle:1.17:.7 b.crack:1.46:.31
perfect .54 g.light:1.26:.7 m.finish:1.31:.71:70
facet .54 d.big_don:.98:.91 g.shatter:1.35:.39 g.light:.98:.42
pair .23 d.don_2:.8:.78 g.ceramic:.77:.43
roll .104 r.roll_red:.9:.69 a.beat:.85:.65
balloon .56 a.spring:.72:.59 d.gather:1.35:.58
rubber .13 a.squish:1.48:.69 m.tick:1.12:.6
pop .42 a.burst:1.19:.81 m.finish:1.28:.57
crush .55 d.big_don:.73:.91 g.ceramic:.69:.58 r.thunder:1.29:.42
vent .57 a.breath:.75:.69 r.muffle:.74:.73
bass .48 d.big_don:.84:.71 g.ceramic:.84:.67 a.boom:.81:.45
jab .21 d.kat_right:.82:.7 a.snap:.79:.62
exit_short .61 a.keyfall:1.29:.63 b.crack:1.24:.51
exit_long .70 a.spring:.86:.54 a.keyfall:.83:.58:61
exit_mage .81 a.drop:.91:.66 g.shatter:1.25:.62:47
exit_guard .76 a.keyfall:.65:.79 g.ceramic:.85:.47
exit_ryuta .73 e.rustle:.89:.59 e.stamp:.89:.75:122
exit_agent .72 e.reverse:.95:.51 m.off:1.19:.66:110
exit_chirou .86 g.shatter:1.18:.39 g.light:1.47:.63:88 g.light:.98:.57:216
exit_taiko .86 a.drumfall:.9:.74 g.ceramic:.6:.57:77 a.spring:.91:.44:153
'''
used={}
for row in spec.strip().splitlines():
 name,seconds,*layers=row.split();mix=np.zeros((round(r*float(seconds)),2))
 for layer in layers:
  src,pitch,gain,*delay=layer.split(':');folder,k=src.split('.');f=audio/paths[folder]/(k+'.wav')
  used[str(f.relative_to(audio))]=hashlib.sha256(f.read_bytes()).hexdigest()
  x,h=sf.read(f,always_2d=True);ratio=Fraction(r/h/float(pitch)).limit_denominator(350)
  x=resample_poly(x,ratio.numerator,ratio.denominator)
  start=np.flatnonzero(np.max(np.abs(x),axis=1)>np.max(abs(x))*.026)[0]
  x=x[max(0,start-55):];offset=int(delay[0])*48 if delay else 0
  n=min(len(x),len(mix)-offset);mix[offset:offset+n]+=x[:n]*float(gain)/np.max(abs(x))
 mix[:30]*=np.linspace(0,1,30)[:,None];n=len(mix)//3;mix[-n:]*=np.linspace(1,0,n)[:,None]**1.5
 mix=np.tanh(mix*1.3);mix*=.65/np.max(abs(mix))
 sf.write(out/(name+'.wav'),mix,r,'PCM_16')
Path(__file__).with_name('samples.json').write_text(json.dumps(used,indent=2))
print(len(used),'source samples',len(spec.strip().splitlines()),'cues')
