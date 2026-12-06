extends SceneTree

# Same frame schedule on each source tree. Only the actors differ.
const CASES=[
 ["act2/giant","巨鼓兽","重音 · 敲鼓",1.35,375,510,["accent1","accent2","boom"]],
 ["ensemble/serpent","折返蛇","回头咬",1.52,448,492,["bite","snap"]],
 ["act2/cherry","樱桃怪","俯冲",1.08,528,452,["dive1","dive2","dive3"]],
 ["act2/orange","橙子怪","滚落 · 坠下",.99,533,503,["roll","drop"]],
 ["act2/key_z","键帽怪 Z","按下 · 单指",1.45,357,516,["press","solo","tap"]],
 ["act2/key_x","键帽怪 X","按下 · 单指",1.45,357,516,["press","tap","solo","tap"]],
 ["red_drum_beast","红鼓兽","咚 · 大咚",1.48,360,513,["don","big"]],
 ["blue_drum_beast","蓝鼓兽","咔咔 · 敲边",1.45,360,513,["left","right","rim"]],
 ["ensemble/rattle_oni","拨浪鼓妖","滚奏 · 收尾",.99,362,529,["roll_red","roll_blue","thunder"]],
 ["ensemble/clam","铜镲蚌","合镲",1.94,372,490,["crash"]],
 ["ensemble/monkey","拍手猴","拍手 · 双拍",1.66,382,500,["clap","overhead","down"]],
 ["ensemble/mouse","击鼓鼠","垫拍 · 跺脚",1.66,364,494,["keep","stamp"]],
 ["ensemble/bird","哨鸟","啄",1.84,399,493,["peck","peck"]],
 ["ensemble/tick","滑条虱","弹开",2.03,411,490,["bounce","bounce"]],
 ["ensemble/stack","叠圈虫","一起跳 · 垫底",1.31,508,495,["jump","jump","jump","base"]],
 ["ensemble/clover","春待四叶草","尾杀",1.16,483,491,["finale","finale_back"]],
 ["approach_bug","缩圈虫","碰一下 · 300",1.15,512,490,["tap","perfect"]],
 ["act2/banana","香蕉怪","香蕉雨",1.18,492,490,["rain1","rain2","rain3"]],
 ["act2/roll_grub","连打虫","连打 · 拉长",1.31,412,476,["beat1","beat2","beat3","grow"]],
 ["act2/ghost","旧谱幽灵","浮上来 · 挖坟",1.12,492,504,["rise","dig"]],
 ["main_menu/menu","主菜单","游玩 · 编辑",.68,470,469,["hit1","hit2","hit3","edit"]]]
class Board extends Node2D:
    var font:Font
    var fresh:=false
    var title:=""
    var desc:=""
    var ordinal:=0
    var progress:=0.0
    var contact:=.5
    var flash:=0.0
    var target:=false
    var floor_y:=500.0
    func _draw():
        var ink:=Color("faf5f0")
        var c:=Color("85ead0") if fresh else Color("e5b0c8")
        draw_rect(Rect2(0,0,720,640),Color("1a1823"))
        draw_line(Vector2(0,0),Vector2(0,640),Color("645667"),2)
        draw_string(font,Vector2(38,56),"调整后" if fresh else "调整前",0,-1,27,c)
        draw_string(font,Vector2(180,56),title,0,-1,31,ink)
        draw_string(font,Vector2(393,55),desc,2,282,21,Color("d5cddb"))
        draw_line(Vector2(38,79),Vector2(682,79),Color("4d465a"),1)
        draw_line(Vector2(34,floor_y+2),Vector2(686,floor_y+2),Color("46404f"),1)
        if target:
            draw_arc(Vector2(136,floor_y-115),31,0,TAU,48,Color("524b60"),2,true)
            draw_circle(Vector2(136,floor_y-115),4,Color("716680"))
        var y:=588.0
        draw_string(font,Vector2(37,596),"%02d"%ordinal,0,-1,18,Color("aca3bb"))
        draw_line(Vector2(82,y),Vector2(562,y),Color("50485e"),4,true)
        draw_line(Vector2(82,y),Vector2(82+480*progress,y),c,4,true)
        var mark:=82+480*contact
        draw_line(Vector2(mark,y-9),Vector2(mark,y+9),Color("ffd07d"),2,true)
        draw_circle(Vector2(82+480*progress,y),6,c,true,-1,true)
        draw_circle(Vector2(598,y),6+2*flash,Color("534b54").lerp(Color("ffd07d"),flash),true,-1,true)
        draw_string(font,Vector2(616,595),"命中",0,-1,18,Color("aea6b6").lerp(Color("ffd07d"),flash))
var board=Board.new()
var frame:=0
var prior:=0
var rows=[]
func _initialize():call_deferred("go")
func tick_frame(v):
    v._process(1.0/60)
    board.flash=maxf(0,board.flash-.10)
    board.queue_redraw()
    if Engine.get_frames_drawn()==prior or not DisplayServer.window_can_draw():
        RenderingServer.force_draw(false,1.0/60)
    prior=Engine.get_frames_drawn()
    frame+=1
func go():
    root.size=Vector2i(720,640)
    root.content_scale_size=root.size
    var font=FontFile.new()
    if font.load_dynamic_font("C:/Windows/Fonts/msyh.ttc")!=OK:quit(2);return
    board.font=font
    var tag=OS.get_environment("TAKE")
    board.fresh=not tag.begins_with("before")
    root.add_child(board)
    var audio=not Engine.get_write_movie_path().is_empty()
    if audio and AudioServer.get_driver_name()!="Dummy":quit(3);return
    for j in 6:await process_frame
    var start_frame:=Engine.get_process_frames()
    for item in CASES:
        var id:String=item[0]
        var travel:=id in ["act2/cherry","act2/orange","approach_bug","act2/banana","act2/ghost","ensemble/clover","ensemble/stack","main_menu/menu"]
        var node=load("res://Pippi/scenes/monsters/"+id+".tscn").instantiate()
        root.add_child(node)
        node.position=Vector2(item[4],item[5])
        node.scale=Vector2.ONE*item[3]
        var v=node.get_node("%Visuals")
        v.set_process(false)
        var bus:="Master" if audio and board.fresh else ""
        if id=="approach_bug":v.setup(1,bus)
        else:v.setup(bus)
        if id.begins_with("act2/"):
            v.state(id=="act2/key_x",id=="act2/giant",false,3,"",true,null)
        elif id=="ensemble/rattle_oni":v.pattern(3,6,1,false,false)
        elif id.begins_with("ensemble/"):v.sync(3,"CRASH_MOVE" if id=="ensemble/clam" else "",false)
        elif id=="main_menu/menu":v.select_row(0,false,true,true)
        for i in 30:v._process(1.0/60)
        board.ordinal+=1
        board.title=item[1]
        board.desc=item[2]
        board.target=travel and id!="main_menu/menu"
        board.floor_y=item[5]
        var record={"id":id,"name":item[1],"move":item[2],"start":frame,"hits":[]}
        var tx:=36.0
        if id.begins_with("ensemble/"):tx=85
        if id=="approach_bug":tx=102
        if id=="act2/cherry":tx=69
        if id=="act2/orange":tx=61
        if id=="main_menu/menu":tx=9
        var targets:=PackedVector2Array()
        if travel:targets.append(Vector2((136-item[4])/item[3]-tx,-115/item[3]))
        for move in item[6]:
            if move=="edit":v.select_row(1,false,true,true)
            var key:String=move
            if id.begins_with("act2/"):key=key.rstrip("0123456789")
            var a:float
            var b:float
            if id in ["approach_bug","red_drum_beast","blue_drum_beast"]:
                a=v.IMPACT[key];b=v.END[key]-a
            else:
                var pair:Vector2=v.DUR[key] if id=="ensemble/rattle_oni" else v.TIMES[key]
                a=pair.x;b=pair.y
            var total:=maxi(1,ceili(60*(a+b)))
            board.progress=0
            board.contact=a/(a+b)
            if move==item[6][0] and record.hits.is_empty():
                for j in 23:
                    tick_frame(v)
                    await process_frame
            var ticket=v.begin_move(move,targets,false)
            var k:=0
            var hit:=false
            var begin:=frame
            while k<total+6:
                k+=1
                board.progress=minf(board.contact,k/60.0/(a+b)) if not hit else minf(1,board.contact+(k-ceili(a*60-1e-6))/float(total))
                tick_frame(v)
                if not hit and not v.winding_up(ticket):
                    hit=true
                    board.flash=1
                    board.progress=board.contact
                    v.contact(ticket)
                    record.hits.append([move,begin,frame-1])
                await process_frame
                if hit and not v.recovering(ticket):break
        for j in 24:
            tick_frame(v)
            await process_frame
        record.end=frame
        rows.append(record)
        node.free()
        print(id," ",frame)
    board.visible=false
    var f=FileAccess.open(OS.get_environment("B")+"/"+tag+".json",FileAccess.WRITE)
    f.store_string(JSON.stringify({"start":start_frame,"length":frame,"rows":rows},"  "))
    f.close()
    for j in 4:await process_frame
    quit()
