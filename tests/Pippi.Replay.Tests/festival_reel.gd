extends SceneTree
# Standalone review uses the shipped actors, the same callback order as combat
# and one real 60 Hz process tick for every encoded frame.
const LIST=[
 ["hive_elites/plate","贪食果盘","扑一次，连咬四口",1.19,["pounce1 pounce2 pounce3 pounce4","graze"]],
 ["approach_bug","缩圈虫","短扑与 300",1.30,["tap","perfect"]],
 ["ensemble/serpent","折返蛇","滑行与回头咬",1.37,["slide","bite snap bite"]],
 ["ensemble/tick","滑条虱","弹开",1.77,["bounce"]],
 ["ensemble/stack","叠圈虫","六层连跳",1.40,["jump jump jump jump jump jump","base"]],
 ["red_drum_beast","红鼓兽","跺脚与大咚",1.48,["don","big"]],
 ["blue_drum_beast","蓝鼓兽","交替敲边",1.48,["left right left","rim"]],
 ["ensemble/mouse","击鼓鼠","垫拍与跺脚",1.62,["keep","stamp"]],
 ["ensemble/bird","哨鸟","啄击",1.76,["peck"]],
 ["ensemble/monkey","拍手猴","头顶起拍",1.51,["clap","overhead down encore"]],
 ["ensemble/clam","铜镲蚌","合镲",1.75,["crash"]],
 ["ensemble/clover","春待四叶草","跳拍与尾杀",1.26,["hop hop_back","finale finale_back"]],
 ["ensemble/rattle_oni","拨浪鼓妖","滚奏与收尾",.99,["opening","roll_red roll_blue roll_red roll_blue","thunder"]],
 ["main_menu/menu","主菜单","Play 与 Edit",.87,["hit1 hit2 hit3","edit"]],
 ["act2/giant","巨鼓兽","重音与双槌",1.25,["accent1 accent2 accent3","boom"]],
 ["act2/roll_grub","连打虫","高速连打",1.51,["beat1 beat2 beat3 beat4 beat5 beat6 beat7","grow"]],
 ["act2/cherry","樱桃怪","俯冲与折返",1.35,["run","dive1 dive2 dive3"]],
 ["act2/orange","橙子怪","滚出果滴与高空坠下",1.07,["roll","drop"]],
 ["act2/banana","香蕉怪","香蕉雨",1.29,["rain1 rain2 rain3 rain4"]],
 ["act2/key_z","键帽怪 Z","按下与单指",1.48,["press","solo tap tap"]],
 ["act2/key_x","键帽怪 X","双击与单指",1.48,["press tap","solo tap tap"]],
 ["act2/ghost","旧谱幽灵","浮上来与挖坟",1.29,["rise","dig"]],
 ["hive_elites/cursor","幽灵光标","短串与满连终曲",1.12,["stream1 stream2 stream3 stream4","finale1 finale2 finale3 finale4 finale5 finale6"]],
 ["finale/chirou","Chirou","敲边、切面、碎晶连打与大音符",1.03,["don","rim rim rim rim rim","cut","gem gem gem gem gem","facet","perfect"]],
 ["finale/short","短音虫","落键与纵连",1.53,["drop","jack jack jack jack jack jack"]],
 ["finale/long","长音虫","按住、松手与甩尾",1.29,["hold","lift","tail"]],
 ["finale/mage","校时术士","早了、校准与晚了",1.28,["early","tune","late"]],
 ["finale/guardd","四键守卫","D 轨单点与纵连",1.68,["key","jack jack jack","faster"]],
 ["finale/ryuta","一本木龙太","踏步、带拍、押忍与敬礼",1.15,["stomp","cheer cheer cheer cheer","shout","bow"]],
 ["finale/agent","Agent J","点名、交叉步、收尾与定格",1.16,["point","dance dance dance dance dance dance","pose","freeze","spin"]],
 ["finale/taiko","Taikonator 3000","左右开弓、黄条、气球与双拳合击",1.16,["pair pair","roll roll roll roll roll roll roll roll","balloon","crush","bass","vent"]]]
const INFO={"short":[6],"long":[1,0],"mage":[],"guardd":[0,3,1],"ryuta":[4,1],"agent":[4,2],"chirou":[5,0,0,18,1],"taiko":[0,0,2]}
class Board extends Node2D:
    var font:Font
    var title:=""
    var desc:=""
    var no:=0
    var strike:=-1
    var pulse:=0.0
    func _draw():
        var c:=Color("ffce63")
        draw_rect(Rect2(0,0,1280,720),Color("151521"))
        draw_line(Vector2(45,100),Vector2(1235,100),Color("343347"),2)
        draw_string(font,Vector2(49,67),title,0,-1,37,Color("fff7e9"))
        draw_string(font,Vector2(477,65),desc,2,746,23,Color("c9c5da"))
        draw_line(Vector2(48,586),Vector2(1231,586),Color("444257"),2)
        var p:=Vector2(253,427)
        for j in 3:draw_arc(p,39+22*j+7*pulse,0,TAU,60,Color("393748").lerp(c,pulse*.77),2,true)
        draw_circle(p,5+pulse*9,c)
        draw_string(font,Vector2(48,662),"Pippi   /   1.0.0       %02d"%no,0,-1,23,c)
        draw_string(font,Vector2(830,662),"独立动作预览     ·     原速 60 fps",2,390,23,Color("b1aeca"))
        for j in maxi(0,strike):
            draw_circle(Vector2(445+j*27,653),6,c)
var board=Board.new()
var rows=[]
var previous:=0
func _initialize():call_deferred("go")
func tick(v):
    v._process(1.0/60)
    board.pulse=maxf(0,board.pulse-.081)
    board.queue_redraw()
    if Engine.get_frames_drawn()==previous or not DisplayServer.window_can_draw():RenderingServer.force_draw(false,1.0/60)
    previous=Engine.get_frames_drawn()
func go():
    if AudioServer.get_driver_name()!="Dummy":quit(2);return
    root.size=Vector2i(1280,720)
    root.content_scale_size=root.size
    var font:=SystemFont.new()
    font.font_names=PackedStringArray(["Microsoft YaHei"])
    board.font=font
    root.add_child(board)
    for i in 7:await process_frame
    for entry in LIST:
        var id:String=entry[0]
        var obj=load("res://Pippi/scenes/monsters/"+id+".tscn").instantiate()
        root.add_child(obj)
        obj.position=Vector2(849,583)
        obj.scale=Vector2.ONE*entry[3]
        var v=obj.get_node("%Visuals")
        v.set_process(false)
        if id=="approach_bug":v.setup(1,"Master")
        else:v.setup("Master")
        if id.begins_with("act2/"):v.state(id.ends_with("key_x"),id.ends_with("giant"),false,7,"",true,null)
        elif id=="ensemble/rattle_oni":v.pattern(3,6,1,false,false)
        elif id.begins_with("ensemble/"):v.sync(6 if id.ends_with("stack") else 3,"",false)
        elif id=="main_menu/menu":v.select_row(0,false,true,true)
        elif id.begins_with("hive_elites/"):v.status(4 if id.ends_with("cursor") else 2,4,true)
        elif id.begins_with("finale/"):v.status("EARLY_MOVE",PackedInt32Array(INFO[v.species]),true,false)
        for j in 43:v._process(1.0/60)
        board.no+=1
        board.title=entry[1]
        board.desc=entry[2]
        board.strike=0
        var row={"id":id,"name":entry[1],"desc":entry[2],"start":Engine.get_process_frames(),"moves":[]}
        for j in 19:
            tick(v)
            await process_frame
        for phrase in entry[4]:
            var keys=phrase.split(" ")
            if phrase=="edit":v.select_row(1,false,true,true)
            if id=="finale/taiko":v.status("",PackedInt32Array([6 if phrase in ["balloon","crush"] else 0,2,2]),true,false)
            if id=="finale/chirou":v.status("",PackedInt32Array([5 if phrase.begins_with("gem") or phrase=="cut" else 0,0,0,18,1]),true,false)
            if id=="finale/mage":v.status(phrase.to_upper()+"_MOVE",PackedInt32Array(),true,false)
            var take={"keys":phrase,"start":Engine.get_process_frames(),"hits":[]}
            var ticket:=0
            board.strike=0
            for i in keys.size():
                var key:String=keys[i]
                if v.has_method("sequence"):v.sequence(i+1,keys.size(),key)
                ticket=v.begin_move(key,PackedVector2Array([v.to_local(Vector2(253,427))]),false)
                if ticket<0:print("FAIL ",id,key);quit(4);return
                while v.winding_up(ticket):
                    tick(v)
                    await process_frame
                v.contact(ticket)
                take.hits.append(Engine.get_process_frames())
                board.pulse=1
                board.strike+=1
            if v.has_method("end_sequence"):v.end_sequence(ticket)
            while v.recovering(ticket):
                tick(v)
                await process_frame
            take.end=Engine.get_process_frames()
            row.moves.append(take)
            for j in 12:
                tick(v)
                await process_frame
        for j in 14:
            tick(v)
            await process_frame
        row.end=Engine.get_process_frames()
        rows.append(row)
        obj.queue_free()
        print(id," ",row.end)
        await process_frame
    var file=FileAccess.open(OS.get_environment("B")+"/reel.json",FileAccess.WRITE)
    file.store_string(JSON.stringify(rows,"  "));file.close()
    for j in 4:await process_frame
    print("REEL DONE")
    quit()
