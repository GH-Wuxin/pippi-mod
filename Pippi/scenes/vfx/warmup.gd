extends Node

# Keep scene resources for this run. Compiling a canvas shader requires a real
# draw even when the packed scene is already present in the engine asset cache.
const STAGE_SHADERS := {
    "backstage": "blue_hour.gdshader",
    "theatre": "moon_glass.gdshader",
    "drum_loft": "lamplight.gdshader",
    "recital_bg_0": "recital_atrium.gdshader"
}
var pending: Array[String] = []
var retained: Dictionary = {}
var current := ""
var cooldown := 0
var surface: SubViewport
var panel: Control
var sample_tex: ImageTexture
var sample_node: Node

func _ready():
    set_process(false)
    surface = SubViewport.new()
    surface.size = Vector2i(128, 72)
    surface.size_2d_override = Vector2i(1920,1080)
    surface.size_2d_override_stretch = true
    surface.disable_3d = true
    surface.gui_disable_input = true
    surface.render_target_update_mode = SubViewport.UPDATE_DISABLED
    add_child(surface)
    panel = Control.new()
    panel.size = Vector2(1920,1080)
    surface.add_child(panel)
    var tile := Image.create(16, 16, false, Image.FORMAT_RGBA8)
    tile.fill(Color.WHITE)
    sample_tex = ImageTexture.create_from_image(tile)

func request(path: String):
    if path.is_empty() or path == current or path in retained or path in pending: return
    pending.append(path)
    set_process(true)

func finished() -> bool:
    return pending.is_empty() and current.is_empty() and not is_instance_valid(sample_node)

func _process(_delta: float):
    if is_instance_valid(sample_node):
        sample_node.queue_free()
        sample_node = null
    if cooldown > 0:
        cooldown -= 1
        return
    if current.is_empty():
        if pending.is_empty():
            set_process(false)
            return
        current = pending.pop_front()
        if ResourceLoader.load_threaded_request(current, "PackedScene") != OK:
            current = ""
        return
    var status := ResourceLoader.load_threaded_get_status(current)
    if status == ResourceLoader.THREAD_LOAD_IN_PROGRESS: return
    var path := current
    current = ""
    if status != ResourceLoader.THREAD_LOAD_LOADED: return
    var scene := ResourceLoader.load_threaded_get(path) as PackedScene
    if scene == null: return
    retained[path] = scene
    # Warm the exact visual programs without instantiating a live boss,
    # adding actors to battle groups, consuming game RNG or playing audio.
    var id := path.get_file().get_basename()
    if STAGE_SHADERS.has(id):
        var shader_path := path.get_base_dir().path_join(STAGE_SHADERS[id])
        if not ResourceLoader.has_cached(shader_path): return
        var quad := Sprite2D.new()
        var mat := ShaderMaterial.new()
        mat.shader = load(shader_path)
        quad.texture = sample_tex
        quad.scale = Vector2(30,30)
        quad.position = panel.size * 0.5
        quad.material = mat
        panel.add_child(quad)
        sample_node = quad
    elif id in ["command_delete", "purge", "song_delete"]:
        var demo = scene.instantiate()
        panel.add_child(demo)
        if id == "song_delete":
            demo.begin("save_me", "Save Me", sample_tex, panel.size * 0.5, "Master", 1., 0, false, true)
        else:
            demo.begin(sample_tex, "Pippi 混康", panel.size * 0.5, Vector2(1780,90), "Master", 1., false, true)
        sample_node = demo
    surface.render_target_update_mode = SubViewport.UPDATE_ONCE
    cooldown = 5
