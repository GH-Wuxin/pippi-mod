extends Node2D

# A hit still belongs to the native combat command. The scene gets a beat
# number immediately before begin_move, never a timer that can deal damage.
var beat_no:=1
var beat_count:=1
var spacing:=.12
var remainder:=0.0
var beat_key:=""
var fixed_points:=PackedVector2Array()
const FRAMES={
    "bite":8,"jump":6,"overhead":8,"hop":7,"finale":6,"left":6,
    "roll_red":5,"hit":6,"accent":9,"beat":4,"press":6,"solo":5,
    "dive":8,"rain":5,"pounce":10,
    "crush":11,"facet":5,"don":8,"pose":6,"exit_hit":10,"jack":4,"cheer":8,"dance":5,"rim":5,"gem":4,"pair":9,"roll":4}
func sequence(index:int,total:int,key:String):
    beat_no=index
    beat_count=total
    if index==1:
        beat_key=key.rstrip("0123456789")
        spacing=float(FRAMES.get(beat_key,7))/60.0
        if beat_key=="cheer" and total==7:spacing=4.0/60.0
        remainder=0

func locked(points:PackedVector2Array)->PackedVector2Array:
    if beat_no==1 or points.size()!=fixed_points.size():fixed_points=points
    return fixed_points

# Use each rig's original time units. Only the first attack plays its
# approach in full. Carry fractional time across frames at 30/60/120 Hz.
func advance_beat(old:float,dt:float,lead:float,done:bool)->float:
    if done and beat_no<beat_count:return old
    if done or beat_count<=1:return old+dt
    if old>=lead:return lead
    var span:=lead if beat_no==1 else spacing
    var next:=old*span/lead+dt+remainder
    remainder=0
    if next>=span-.000001:
        remainder=clampf(next-span,0,minf(dt,spacing))
        return lead
    return next*lead/span

# For repeated gestures the limb can reopen between two contacts while
# the shoulders and feet stay in place. Projectiles use the unmodified phase.
func transfer(raw:float)->float:
    if beat_no<=1 or raw>=1:return 1
    return smoothstep(.16,.88,raw)

func stroke(raw:float,open:=.48)->float:
    if beat_no<=1 or raw>=1:return raw
    # The next callback may already be running on the impact frame.
    # Preserve the previous contact for that frame before opening up.
    if raw<.52:return lerpf(1,open,smoothstep(.14,.52,raw))
    return lerpf(open,1,(raw-.52)/.48)

func body_phase(raw:float)->float:
    if beat_count<=1:return raw
    if beat_no==1 and raw<1:return raw
    if beat_no==beat_count and raw>=1:return raw
    return 1

func end_sequence(_id:int):
    # Normal recovery is already running. An interrupted series never
    # starts a further note and can release any held pose.
    beat_count=beat_no

func spread_hit(effect:Node2D,blocked:bool):
    if beat_count<2:return
    var width:=mini(6,beat_count)
    var slot:=(beat_no-1)%width-(width-1)*.5
    var pitch:=minf(92,480.0/maxi(1,width-1))
    var offset:=Vector2(slot*pitch,slot*slot*2.8-129)
    if blocked:effect.position+=offset-Vector2(0,50)
    effect.ready.connect(_place_hit.bind(effect,blocked,offset,beat_no==beat_count,pitch/92.0),CONNECT_ONE_SHOT)

func _place_hit(effect:Node2D,blocked:bool,offset:Vector2,last:bool,factor:float):
    var label:=effect.get_node_or_null("Label") as Control
    if not label:return
    var rise:=effect.create_tween().set_parallel()
    if blocked:label.scale*=.66*factor
    else:
        effect.set_process(false)
        effect.position+=offset
        label.scale*=(.53 if last else .46)*factor
        rise.tween_property(effect,"position:y",effect.position.y-57,.52).set_trans(Tween.TRANS_QUART).set_ease(Tween.EASE_OUT)
    var dense:=beat_count>6 and not last
    rise.tween_property(label,"self_modulate:a",0,.15 if dense else .33).set_delay(.17 if dense else .62 if last else .48)
