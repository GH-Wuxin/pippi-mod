extends RefCounted
## Reuses the original far-arm paint, sampled along its centre and cross sections.
## Bind samples stay fixed while the runtime silhouette loft follows a tangent
## shoulder–elbow–wrist path. No two-bone radial blend of an already bent bitmap.
const WIDTHS:=[-1.115,-1.,-.62,-.22,.22,.62,1.,1.115]
const COLS:=8
# Proximal skin enters beneath the cape. The activity farther out must be
# allowed to pass around the cape edge, including when the forearm rises on defeat.
# The two sections share this exact original row, not separate caps.
const CUFF_SPLIT:=8
const UV:=[
	[Vector2(1565.77,258.33), Vector2(1530.27,232.58)],
	[Vector2(1565.13,265.26), Vector2(1524.38,235.71)],
	[Vector2(1562.97,271.11), Vector2(1518.63,238.95)],
	[Vector2(1555.81,277.03), Vector2(1514.51,247.09)],
	[Vector2(1545.82,287.42), Vector2(1507.53,259.65)],
	[Vector2(1534.34,296.73), Vector2(1500.51,272.20)],
	[Vector2(1523.37,306.40), Vector2(1493.24,284.55)],
	[Vector2(1514.86,317.87), Vector2(1485.19,296.35)],
	[Vector2(1506.22,329.23), Vector2(1477.40,308.33)],
	[Vector2(1497.59,340.60), Vector2(1469.22,320.04)],
	[Vector2(1488.69,351.78), Vector2(1461.17,331.83)],
	[Vector2(1477.98,361.65), Vector2(1448.89,340.55)],
	[Vector2(1473.54,366.33), Vector2(1451.28,343.12)],
	[Vector2(1468.68,370.54), Vector2(1450.83,343.64)],
	[Vector2(1463.15,373.99), Vector2(1451.28,346.44)],
	[Vector2(1457.18,377.01), Vector2(1450.53,348.39)],
	[Vector2(1450.60,379.32), Vector2(1449.07,348.49)],
	[Vector2(1443.41,380.86), Vector2(1447.69,348.03)],
	[Vector2(1436.26,379.37), Vector2(1446.62,346.84)],
	[Vector2(1430.34,375.04), Vector2(1446.51,344.49)],
	[Vector2(1425.28,370.18), Vector2(1445.74,344.14)],
	[Vector2(1421.07,364.92), Vector2(1445.03,343.64)],
	[Vector2(1417.83,359.19), Vector2(1444.40,343.00)],
	[Vector2(1415.39,353.26), Vector2(1443.90,342.25)],
	[Vector2(1412.39,343.96), Vector2(1434.78,335.31)],
	[Vector2(1406.36,335.85), Vector2(1432.98,325.56)],
	[Vector2(1403.77,326.39), Vector2(1428.57,316.81)],
	[Vector2(1401.31,317.63), Vector2(1424.78,308.57)],
	[Vector2(1398.95,308.84), Vector2(1421.45,300.15)],
	[Vector2(1396.55,299.31), Vector2(1417.59,291.19)],
	[Vector2(1394.63,291.85), Vector2(1414.85,284.04)],
	[Vector2(1393.33,287.12), Vector2(1413.00,279.53)]
]
static func mesh_data(atlas:Vector2,above_cape:bool)->Array:
 var p:=PackedVector2Array()
 var tex:=PackedVector2Array()
 var idx:=PackedInt32Array()
 var colors:=PackedColorArray()
 var first:=CUFF_SPLIT if above_cape else 0
 var stop:=UV.size() if above_cape else CUFF_SPLIT+1
 for j in range(first,stop):
  for i in COLS:
   p.append(Vector2(i,j))
   var x:float=WIDTHS[i]
   tex.append(UV[j][0].lerp(UV[j][1],clampf(.5+.5*x,0.,1.))/atlas)
   # Low contrast curved skin light. Tint and texture travel with each row;
   # the transparent outer ring is an anti-aliased contour, not an extra piece.
   var shade:float=pow(absf(x),1.7)
   var inside:float=smoothstep(10.,17.,j)*(1.-smoothstep(17.,25.,j))
   var shadow:float=lerpf(.998,.932 if x<0. else .954,shade)-inside*.022*maxf(x,0.)
   colors.append(Color(shadow,shadow-.006*shade,shadow-.012*shade,0. if absf(x)>1. else 1.))
 for j in stop-first-1:
  for i in COLS-1:
   var at:=j*COLS+i
   idx.append_array(PackedInt32Array([at,at+1,at+COLS+1,at,at+COLS+1,at+COLS]))
 return [p,idx,tex,colors]

static func row(p:Vector2,tangent:Vector2,rad:float)->Array:
 return [p,Vector2(-tangent.y,tangent.x),rad]

static func path(shoulder:Vector2,elbow:Vector2,socket:Vector2)->Array:
 var du:=elbow-shoulder
 var df:=socket-elbow
 var u:=du.normalized()
 var f:=df.normalized()
 var sweep:=u.angle_to(f)
 var side:=signf(sweep)
 var out:Array=[]
 # A true fillet welded to both bones. Its radius is always greater than the
 # elbow's section width, so inner edge and outer edge cannot flip at reversals.
 var radius:=9.8
 var trim:=radius*tan(absf(sweep)*.5)
 var t0:=elbow-u*trim
 var t1:=elbow+f*trim
 var pivot:=t0+Vector2(-u.y,u.x)*radius*side
 for a in [[-6.1,1.9],[-4.6,5.6],[-1.7,7.9],[3.6,8.9]]:
  out.append(row(shoulder+u*float(a[0]),u,float(a[1])))
 for j in range(1,9):
  var q:=j/8.
  out.append(row((shoulder+3.6*u).lerp(t0,q),u,lerpf(8.9,6.8,q)+.65*sin(PI*q)))
 for j in range(1,13):
  var q:=j/12.
  var arc:= (t0-pivot).rotated(sweep*q)+pivot if absf(sweep)>.001 else t0.lerp(t1,q)
  out.append(row(arc,u.rotated(sweep*q),lerpf(6.8,6.65,q)))
 for j in range(1,9):
  var q:=j/8.
  # Slight overlap under the existing palm, not another painted wrist.
  out.append(row(t1.lerp(socket+f*2.2,q),f,lerpf(6.65,4.15,smoothstep(.16,.99,q))+.58*sin(PI*q)))
 return out
