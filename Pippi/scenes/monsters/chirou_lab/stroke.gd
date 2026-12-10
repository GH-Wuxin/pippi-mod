extends RefCounted
## Ordinary DON, reblocked after the side/front taiko motion study. The exact
## native wind-up / recovery are 0.47 / 0.37 seconds. Angles in image space.
## hip x,y / sternum, gaze / lead upper, fore, bachi / rear upper, fore,bachi / cloth.
const K=[
 [0.,0.,0.,-3.,-2.,118.,-166.,-159.,108.,-156.,-151.,0.],
 [.13,.1,.2,-2.7,-1.8,119.,-158.,-149.,108.,-156.,-151.,-.5],
 [.30,.6,-.5,-1.8,-2.,123.,-143.,-128.,107.,-155.,-150.,-1.4],
 [.49,.4,-.8,-1.6,-3.,128.,-116.,-97.,107.,-155.,-149.,-2.1],
 [.62,-.1,-.7,-2.,-4.,130.,-109.,-89.,108.,-155.,-149.,-2.5],
 [.73,-1.5,-.4,-3.,-4.4,134.,-118.,-94.,108.5,-154.,-149.,-2.5],
 [.84,-3.3,1.,-4.,-5.5,131.,-142.,-117.,109.,-153.,-149.,-2.],
 [.94,-4.8,2.8,-4.8,-5.8,123.,-162.,-166.,109.,-152.,-150.,-.4],
 [1.,-5.7,3.6,-5.1,-5.4,116.,-172.,-204.,110.,-153.,-152.,1.7],
 [1.11,-5.8,3.9,-5.0,-4.8,116.3,-160.,-172.,110.,-153.,-153.,3.6],
 [1.25,-5.3,3.5,-4.7,-4.,119.,-150.,-150.,110.,-154.,-153.,4.5],
 [1.43,-4.,2.8,-4.3,-3.,121.,-145.,-143.,109.,-156.,-152.,3.],
 [1.65,-1.8,1.1,-3.6,-2.4,120.,-154.,-150.,108.5,-157.,-152.,1.7],
 [2.,0.,0.,-3.,-2.,118.,-166.,-159.,108.,-156.,-151.,0.]]
static func slope(i:int,c:int)->float:
 if i<=0 or i>=K.size()-1:return 0
 var h0:float=K[i][0]-K[i-1][0];var h1:float=K[i+1][0]-K[i][0]
 var v0:float=(K[i][c]-K[i-1][c])/h0;var v1:float=(K[i+1][c]-K[i][c])/h1
 if v0*v1<=0:return 0
 return (h0+h1)/(h0/v0+h1/v1)
static func at(t:float)->Array:
 var i:=0
 while i<K.size()-2 and t>float(K[i+1][0]):i+=1
 var h:float=K[i+1][0]-K[i][0];var u:=clampf((t-float(K[i][0]))/h,0,1);var u2:=u*u;var u3:=u2*u;var result:=[t]
 for c in range(1,K[0].size()):
  var a:float=K[i][c];var b:float=K[i+1][c]
  result.append((2*u3-3*u2+1)*a+(u3-2*u2+u)*h*slope(i,c)+(-2*u3+3*u2)*b+(u3-u2)*h*slope(i+1,c))
 return result
static func chain(shoulder:Vector2,upper:float,fore:float,l1:float,l2:float)->Array:
 var elbow:=shoulder+Vector2.from_angle(deg_to_rad(upper))*l1
 return [shoulder,elbow,elbow+Vector2.from_angle(deg_to_rad(fore))*l2]
