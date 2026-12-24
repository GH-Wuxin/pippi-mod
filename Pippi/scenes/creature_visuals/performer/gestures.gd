extends RefCounted

# Finger pads are authored in palm space. A tap still uses the articulated
# index and middle chains in Bones. Only these non-key gestures blend in.
enum { FIST, INDEX, TWO, PICK, OPEN, SHADE, CUP, THREE, COUNT }
const SHAPES = {
	"guard_fist":FIST,"tucked":FIST,"outstretched":OPEN,
	"closed":FIST,"fist":FIST,"carry":FIST,
	"one":INDEX,"signal":INDEX,"hush":INDEX,"point":INDEX,
	"press":INDEX,"tick":INDEX,"track":INDEX,
	"two":TWO,"three":THREE,
	"pinch":PICK,"pick":PICK,"take":PICK,
	"sky":OPEN,"high":OPEN,"wide":OPEN,"spread":OPEN,"wave":OPEN,"show":OPEN,
	"balance":OPEN,"side":OPEN,"reach":OPEN,
	"brow":SHADE,"salute":SHADE,"temple":SHADE,"sweep":SHADE,"cheek":SHADE,
	"eyes":SHADE,"heart":SHADE,"chest":SHADE,"collar":SHADE,"clasp":SHADE,
	"ear":CUP,"listen":CUP,"invite":CUP,"offer":CUP,"hold":CUP,"offer_up":CUP,"catch":CUP
}
const JOINTS = ["index2","index3","indexTip","middle2","middle3","middleTip","ring2","ringTip","little2","littleTip","thumbTip"]
# Each row contains an index chain, a middle chain, two curled fingers and a thumb.
const KEYS = [
	[Vector2(7.7,-1.3),Vector2(7.9,1.4),Vector2(6.5,3.1),
	 Vector2(5.8,1.6),Vector2(5.6,3.9),Vector2(4,4.9),
	 Vector2(2.9,3.6),Vector2(1.5,5.2),Vector2(.2,3.8),Vector2(-1.3,4.6),Vector2(2.3,3.8)],
	[Vector2(10.1,-2.9),Vector2(13.8,-3.0),Vector2(16.4,-2.7),
	 Vector2(7.5,.4),Vector2(7.9,2.9),Vector2(6.1,4.2),
	 Vector2(4.2,3.3),Vector2(3.1,5.5),Vector2(.9,3.8),Vector2(-.4,5.1),Vector2(2.8,4.5)],
	[Vector2(9.7,-4.6),Vector2(13.3,-6.2),Vector2(16.0,-7.1),
	 Vector2(8.6,.1),Vector2(12.3,1.3),Vector2(15,2.6),
	 Vector2(5.0,3.5),Vector2(3.4,5.6),Vector2(1.7,4.3),Vector2(.2,5.6),Vector2(3.2,4.0)],
	[Vector2(9.8,-3.0),Vector2(13.2,-1.1),Vector2(14.3,1.4),
	 Vector2(8.1,-.2),Vector2(10.8,1.5),Vector2(11.2,4.1),
	 Vector2(5.6,2.5),Vector2(7.0,5.8),Vector2(2.8,3.8),Vector2(3.4,6.8),Vector2(5.2,5.6)],
	[Vector2(9.7,-4.7),Vector2(13.4,-5.8),Vector2(16.3,-6.0),
	 Vector2(8.6,-.8),Vector2(12.6,-.6),Vector2(15.4,-.1),
	 Vector2(5.6,2.0),Vector2(10,3.7),Vector2(2.2,3.7),Vector2(5.4,6.5),Vector2(-3.1,7.1)],
	[Vector2(10.3,-2.9),Vector2(14.2,-2.8),Vector2(17.0,-2.5),
	 Vector2(8.6,.0),Vector2(12.6,.2),Vector2(15.3,.6),
	 Vector2(5.8,1.7),Vector2(10.2,2.8),Vector2(3.0,2.8),Vector2(6.7,4.1),Vector2(1.8,5.3)],
	[Vector2(10.3,-2.1),Vector2(13.9,-3.6),Vector2(16.0,-5.4),
	 Vector2(8.6,.5),Vector2(12.6,-.5),Vector2(15.0,-1.7),
	 Vector2(5.6,2.7),Vector2(10.2,2.4),Vector2(2.7,3.9),Vector2(6.2,4.9),Vector2(.7,6.4)],
	[Vector2(9.7,-4.2),Vector2(13.1,-5.6),Vector2(15.8,-6.5),
	 Vector2(8.6,-.2),Vector2(12.6,.25),Vector2(15.4,.5),
	 Vector2(5.4,2.3),Vector2(10.3,5.6),Vector2(1.7,4.3),Vector2(.2,5.6),Vector2(3.2,4.0)]
]

static func pose(d:Dictionary,angle:float,weights:PackedFloat32Array):
	if weights.is_empty():return
	var sum:=0.0
	for w:float in weights:sum+=w
	if sum<=.001:return
	var origin:Vector2=d.handF
	var axis:=Vector2.from_angle(angle)
	var down:=Vector2(-axis.y,axis.x)
	var scale:=1.0/maxf(1.0,sum)
	for i in JOINTS.size():
		var point:=Vector2.ZERO
		for j in COUNT:
			if weights[j]>.00001:point+=KEYS[j][i]*weights[j]
		var key:String=JOINTS[i]
		d[key]=origin+(axis*point.x+down*point.y)*scale+(Vector2(d[key])-origin)*maxf(0.0,1.0-sum)
