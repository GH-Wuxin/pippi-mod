extends "res://Pippi/scenes/monsters/finale/paint.gd"
## Overlay-only. Avoid a second original body; keep all red/blue judgements and
## native targets. No masked (Flashlight) future note information is invented.
func render(actor):
    if actor.dead:return # bespoke falling rubies/cloth, no inherited generic shard burst
    super(actor)
func chirou():
    var r=n.limbs
    if not r:return
    origin=r.striking_tip()
    marker=r.p.neck+Vector2(0,33);head=r.p.neck-Vector2(0,41)
    var focus:float=n.gear
    if kind in ["don","rim","facet"] and n.since<.18:glints(n.last_strike,n.since/.18,GOLD,22)
    if focus>.01:
        for j in 2:
            var q:=Vector2(92+28*j,-245+11*sin(clock*3+j))
            gem(q,j==1,30*focus,12*sin(clock+j))
    if n.masked:return
    var size:int=n.val(0)
    var judged:int=n.val(1)
    var matches:int=n.val(2)
    var first_note:bool=n.val(4)>0
    var offset:=30 if first_note else -30
    if size>0:
        var note:=Vector2((-1 if first_note else 1)*(size*28+4),-35)
        ring(note,31+breath*2,GOLD,2.5)
        disc(note,26,RED)
        if n.val(5)>0:
            line(note-Vector2(10,10),note+Vector2(10,10),IVORY,5)
            line(note+Vector2(10,-10),note+Vector2(-10,10),IVORY,5)
    for j in size:
        var p:=Vector2((j-(size-1)*.5)*56+offset,-35)
        var blue:bool=(n.val(3)&(1<<j))!=0
        var col:=BLUE if blue else RED
        var good:bool=(matches&(1<<j))!=0
        dot(p,24,tint(DARK,.89))
        if good:
            ring(p,16,GOLD,3)
            star(p,13,GOLD,.23*clock)
            if kind=="perfect":glints(p,clampf(enter-j*.055,0,1),GOLD,55)
        else:
            gem(p,blue,39,0,.48 if j<judged else 1.0)
            if blue:ring(p,23,col,2)
            else:dot(p+Vector2(0,17),3,IVORY)
            if j<judged:
                line(p+Vector2(0,-18),p+Vector2(-5,1),IVORY,3)
                line(p+Vector2(-5,1),p+Vector2(6,-3),IVORY,3)
                line(p+Vector2(6,-3),p+Vector2(1,17),IVORY,3)
        if j==judged:ring(p,27+2*breath,IVORY,3)
        if j==judged-1 and n.cue_age<.29:glints(p,n.cue_age/.29,GOLD if good else col,24)
