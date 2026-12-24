extends RefCounted

# Derive one small head texture and one iris sampler from the existing poses.
# They are shared by all instances and stay in memory only.
const WINDOW:=Rect2i(280,4,448,396)
static var skin:ImageTexture
static var iris:ImageTexture

# The closed pose supplies skin and fringe behind the moving eyelashes.
# Sample on either side of the ink along the contour of each hair lock.
static func edge(x:float,y:float,left:bool)->float:
	var d:=y-282.0
	if left:
		return (469.0+.34*d+.008*d*d)*(1.0-smoothstep(480,506,x))
	return (637.2-.29*d-.008*d*d)*smoothstep(604,628,x)

static func along(img:Image,x:float,y:int)->Color:
	var k:=floori(x)
	return img.get_pixel(k,y).lerp(img.get_pixel(k+1,y),x-k)

static func under_lid(img:Image,rect:Rect2i,left:bool):
	var top:=rect.position.y
	var bottom:=rect.end.y
	for x in range(rect.position.x,rect.end.x):
		var upper:=edge(x,top,left)
		var lower:=edge(x,bottom,left)
		for y in range(top+1,bottom):
			var dx:=x-edge(x,y,left)
			var a:=along(img,dx+upper,top)
			var b:=along(img,dx+lower,bottom)
			var weight:=minf(smoothstep(rect.position.x,rect.position.x+3,x),1.0-smoothstep(rect.end.x-3,rect.end.x,x))
			var c:=a.lerp(b,inverse_lerp(float(top),float(bottom),y))
			img.set_pixel(x,y,img.get_pixel(x,y).lerp(c,weight))

static func prepare(blink:Texture2D,open:Texture2D):
	if skin!=null:return
	var img:=blink.get_image()
	if img.is_compressed():img.decompress()
	# Preserve the original brow and hair drawing exactly above the lids.
	var alt:=open.get_image()
	if alt.is_compressed():alt.decompress()
	img.blit_rect(alt,Rect2i(280,4,448,222),Vector2i(280,4))
	img.blit_rect(alt,Rect2i(443,226,31,15),Vector2i(443,226))
	img.blit_rect(alt,Rect2i(474,226,17,5),Vector2i(474,226))
	under_lid(img,Rect2i(451,273,98,29),true)
	under_lid(img,Rect2i(591,271,58,26),false)
	for x in range(552,598):
		for y in range(325,339):
			img.set_pixel(x,y,img.get_pixel(x,324).lerp(img.get_pixel(x,339),(y-324)/15.0))
	var crop:=img.get_region(WINDOW)
	skin=ImageTexture.create_from_image(crop)

	# The white margin clamps outside the moving iris. The upper lid clips
	# the iris itself, including the reflections, rather than squashing it.
	# Sample the green iris and its painted highlight from the source art.
	var size:=80
	var tex:=Image.create(size,size,false,Image.FORMAT_RGBA8)
	for y in size:
		for x in size:
			var p:=(Vector2(x+.5,y+.5)/size*2.0-Vector2.ONE)*1.12
			var uv:=Vector2(518.9,276.25)+p*Vector2(20.44,27.8)
			var row:=floori(uv.y)
			var c:=along(alt,uv.x,row).lerp(along(alt,uv.x,row+1),uv.y-row)
			var rim:=Color("20262b").lerp(Color("5b8034"),smoothstep(-.34,.8,p.y))
			c=c.lerp(rim,.64*smoothstep(.89,.98,p.length()))
			tex.set_pixel(x,y,c.lerp(Color("fffbfd"),smoothstep(.97,1.031,p.length())))
	tex.generate_mipmaps()
	iris=ImageTexture.create_from_image(tex)
