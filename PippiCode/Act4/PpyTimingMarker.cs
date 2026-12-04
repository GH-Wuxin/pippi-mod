using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Pippi.PippiCode.Act4;

/// <summary>The number is the required play index. Only playing cards moves the approach circle.</summary>
internal sealed class PpyTimingMarker
{
    private static Shader? _ringShader;
    private static readonly Color Waiting = new("ec0469"), Ready = new("ff006b"), Flash = new("ff9dca");
    private static readonly StringName Motion = "motion", Width = "width";
    private readonly NPlayerHand _hand;
    private readonly CardModel _card;
    private readonly int _beat;
    private readonly Node2D _root = new() { Name = "Pippi300Target", ZIndex = 6, Visible = false };
    private readonly ShaderMaterial _ring = new();
    private readonly Label _number;
    private NCard? _face;
    private Control? _frame;
    private TextureRect? _edge;
    private ShaderMaterial? _edgeMaterial;
    private float _age, _pulse = 1f, _distance, _elapsed;
    private int _remaining;
    private bool? _hit;
    private bool _placed, _closed, _upright, _released;

    internal static PpyTimingMarker? Begin(CardModel card, int beat)
    {
        if (NCombatRoom.Instance?.Ui?.Hand is not { } hand || !hand.IsInsideTree() ||
            !LocalContext.IsMe(card.Owner))
            return null;
        return new PpyTimingMarker(hand, card, beat);
    }

    private PpyTimingMarker(NPlayerHand hand, CardModel card, int beat)
    {
        _hand = hand;
        _card = card;
        _beat = beat;
        _remaining = beat - 1;
        _distance = _remaining + 3f;
        _ring.Shader = _ringShader ??= new Shader { Code = RingShader };
        _root.AddChild(new ColorRect
        {
            Name = "Approach", Position = new(-100, -100), Size = new(200, 200), Material = _ring,
            MouseFilter = Control.MouseFilterEnum.Ignore
        });
        _number = new Label
        {
            Name = "Beat", Text = beat.ToString(), Position = new(-86, -49), Size = new(172, 98),
            PivotOffset = new(86, 49), HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _number.AddThemeFontOverride("font", new FontVariation
        {
            BaseFont = ThemeDB.FallbackFont, VariationEmbolden = .045f,
            VariationTransform = new Transform2D(Vector2.Right, new Vector2(-.12f, 1), Vector2.Zero)
        });
        _number.AddThemeFontSizeOverride("font_size", 41);
        _number.AddThemeConstantOverride("outline_size", 6);
        _number.AddThemeColorOverride("font_outline_color", new Color("15091d"));
        _root.AddChild(_number);
        hand.AddChild(_root);
        var tree = hand.GetTree();
        // Sample after card tweens so a fast play cannot leave the circle a frame behind.
        bool headless = DisplayServer.GetName() == "headless";
        if (headless) tree.ProcessFrame += Tick;
        else RenderingServer.FramePreDraw += Tick;
        _root.TreeExiting += () =>
        {
            if (headless) tree.ProcessFrame -= Tick;
            else RenderingServer.FramePreDraw -= Tick;
            DetachEdge();
            _closed = true;
        };
        Tick();
    }

    internal void Advance(int plays)
    {
        _remaining = Math.Max(0, _beat - plays - 1);
        _pulse = 1;
    }

    internal void Judge(bool hit)
    {
        if (_closed || _hit.HasValue) return;
        _hit = hit;
        DetachEdge();
        if (!_placed) { Close(); return; }
        // Keep the judgement at the last visible target even if the card has already left play.
        _root.Visible = true;
        _number.Text = hit ? "300" : "MISS";
        _number.AddThemeFontSizeOverride("font_size", hit ? 54 : 44);
        _number.AddThemeColorOverride("font_color", new Color(hit ? "fff7fc" : "ff778d"));
        _number.AddThemeConstantOverride("outline_size", 10);
        _number.AddThemeColorOverride("font_shadow_color", new Color(hit ? "ff2786" : "950f3b"));
        _number.AddThemeConstantOverride("shadow_offset_y", 4);
    }

    internal void Cancel()
    {
        if (!_hit.HasValue) Close();
    }

    private void Close()
    {
        if (_closed) return;
        _closed = true;
        DetachEdge();
        _root.Hide();
        _root.QueueFree();
    }

    private void DetachEdge()
    {
        if (GodotObject.IsInstanceValid(_edge))
        {
            _edge!.Hide();
            _edge.QueueFree();
        }
        _edge = null;
        _edgeMaterial = null;
        _face = null;
        _frame = null;
    }

    // NCard and its Body both have a zero-sized rect. Follow the actual frame, and use
    // the game's silhouette behind it so adjacent cards occlude the rim naturally.
    private bool Follow()
    {
        var pile = _card.Pile?.Type;
        if (pile == PileType.Hand) _upright = _released = false;
        if (_released) return true;
        if (pile is not (PileType.Hand or PileType.Play))
        {
            DetachEdge();
            return false;
        }
        // Hand, queue and play container may reparent a face or replace it completely.
        // Compare the instance, since identical copies in the same hand are independent.
        if (!GodotObject.IsInstanceValid(_face) || !ReferenceEquals(_face!.Model, _card) || !_face.IsInsideTree())
        {
            DetachEdge();
            if (NCard.FindOnTable(_card, PileType.Hand) is not { } face ||
                !ReferenceEquals(face.Model, _card) || !face.IsInsideTree())
                return _placed && pile == PileType.Play;
            _face = face;
            _frame = face.GetNodeOrNull<Control>("%Frame");
            var glow = face.CardHighlight;
            if (glow.Material is ShaderMaterial native)
            {
                _edgeMaterial = (ShaderMaterial)native.Duplicate();
                _edge = new TextureRect
                {
                    Name = "Pippi300Rim", Texture = glow.Texture, Material = _edgeMaterial,
                    Position = glow.Position, Size = glow.Size, Scale = glow.Scale, PivotOffset = glow.PivotOffset,
                    ExpandMode = glow.ExpandMode, StretchMode = glow.StretchMode,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                var parent = glow.GetParent();
                parent.AddChild(_edge);
                parent.MoveChild(_edge, glow.GetIndex() + 1);
            }
        }
        if (!_face.IsVisibleInTree() || !GodotObject.IsInstanceValid(_frame))
            return _placed && pile == PileType.Play;
        var transform = _hand.GetGlobalTransformWithCanvas().AffineInverse() * _frame!.GetGlobalTransformWithCanvas();
        // A power spins away into the portrait before BeforeCardPlayed. Stop at the
        // play position so the number stays upright and the judgement lands there.
        if (pile == PileType.Play && _card.Type == CardType.Power)
        {
            if (Mathf.Abs(transform.Rotation) < .03f) _upright = true;
            else if (_placed && _upright)
            {
                _released = true;
                DetachEdge();
                return true;
            }
        }
        var top = transform * new Vector2(_frame.Size.X * .5f, 0);
        _root.Position = top - new Vector2(0, 49);
        _placed = true;
        return true;
    }

    private void Tick()
    {
        if (_closed) return;
        float dt = (float)_root.GetProcessDeltaTime();
        _age += dt;
        if (_hit is bool hit)
        {
            _elapsed += dt;
            float t = _elapsed / (hit ? .64f : .55f);
            if (t >= 1) { Close(); return; }
            _ring.SetShaderParameter(Motion, new Vector4(_age, 0, t, hit ? 2 : 3));
            float pop = 1 + .22f * Mathf.Sin(Mathf.Min(1, t * 3.6f) * Mathf.Pi);
            _number.Scale = Vector2.One * pop;
            _number.Rotation = hit ? -.14f : -.06f + .35f * t;
            _number.Position = new(-86, -49 + (hit ? -35 * (1 - Mathf.Pow(1-t, 3)) : 40*t*t - 12*t));
            _root.Modulate = new Color(1, 1, 1, 1 - Mathf.SmoothStep(.52f, 1, t));
            return;
        }
        _root.Visible = Follow();
        if (!_root.Visible) return;
        _distance = Mathf.Lerp(_distance, _remaining, 1 - Mathf.Exp(-16 * dt));
        _pulse *= Mathf.Exp(-7 * dt);
        bool now = _remaining == 0;
        _ring.SetShaderParameter(Motion, new Vector4(_age, _distance, _pulse, now ? 1 : 0));
        _number.Scale = Vector2.One * (1 + .14f * _pulse);
        if (_edgeMaterial != null && GodotObject.IsInstanceValid(_edge))
        {
            _edge!.Modulate = (now ? Ready : Waiting).Lerp(Flash, _pulse);
            _edgeMaterial.SetShaderParameter(Width, (now ? .17f : .126f) + .02f*Mathf.Sin(_age*5) + .07f*_pulse);
        }
    }

    // The dark backing keeps the number readable over both a crowded power bar and a bright card.
    private const string RingShader = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform vec4 motion;
        float band(float x, float radius, float width) {
            return 1.0 - smoothstep(width - 0.8, width + 0.8, abs(x - radius));
        }
        void fragment() {
            vec2 p = (UV - 0.5) * 200.0;
            float r = length(p);
            float a = atan(p.y, p.x + 0.0001);
            float time = motion.x;
            float kick = motion.z;
            vec3 ink = vec3(0.067, 0.025, 0.087);
            vec3 pink = vec3(1.0, 0.075, 0.46);
            vec3 light = vec3(1.0, 0.59, 0.8);
            vec3 col;
            float alpha;
            if (motion.w < 1.5) {
                float ready = motion.w;
                float radius = 30.0 + 1.6*kick + ready*(1.0 + 0.7*sin(time*6.0));
                float rim = radius + 3.0 + 5.3*motion.y;
                float rotation = time * (1.9 + ready);
                float turn = a - rotation;
                float gleam = pow(max(cos(turn),0.0),22.0);
                float tail = pow(max(cos(turn+0.55),0.0),3.0);
                float aura = exp(-abs(r-radius)*0.115);
                float edge = band(r,rim,1.75);
                float outline = band(r,rim,3.2);
                float comet = length(p-vec2(cos(rotation),sin(rotation))*rim);
                float sparkle = exp(-comet*0.19);
                float streak = pow(max(cos(turn+0.43),0.0),6.0)*band(r,rim,2.6);
                float disc = 1.0-smoothstep(radius+2.0,radius+3.6,r);
                float tip = 1.0-smoothstep(-0.9,0.9,max(abs(p.x)+0.68*(p.y-51.0),abs(p.y-39.0)-12.0));
                col = mix(pink,light,tail);
                alpha = aura*(0.65+0.25*ready) + edge;
                col = mix(col,ink,disc);
                col = mix(col,pink,tip);
                alpha = max(alpha,max(disc,tip));
                float fill = 1.0-smoothstep(radius-6.0,radius-4.0,r);
                col = mix(col,mix(ink+vec3(0.12,0.01,0.06)*UV.y,pink*vec3(0.91,0.7,0.85),ready),fill);
                col = mix(col,pink,band(r,radius-3.2,2.6));
                col = mix(col,vec3(1.0),band(r,radius,1.35));
                col = mix(col,ink,outline*0.86);
                col = mix(col,mix(pink,light,0.28+0.6*tail),edge);
                col += vec3(1.0,0.84,0.9)*(gleam+kick)*exp(-abs(r-rim)*0.38);
                col += vec3(1.0,0.23,0.57)*streak + vec3(1.0,0.85,0.95)*sparkle*2.6;
                alpha = max(alpha,outline*0.88)+sparkle*1.9;
                float wave = band(r,34.0+30.0*(1.0-kick),1.8)*kick;
                col = mix(col,light,wave);
                alpha += wave;
            } else if (motion.w < 2.5) {
                float t = 1.0-pow(1.0-kick,3.0);
                float d = r-(25.0+61.0*t);
                float rays = pow(max(cos(14.0*a+2.0*sin(a*5.0)),0.0),24.0);
                col = mix(pink,vec3(1.0),band(d,0.0,1.3)+rays*0.5);
                alpha = (band(d,0.0,3.0-t*2.0)+exp(-abs(d)*0.12)+rays*exp(-abs(d+8.0)*0.05))*(1.0-t);
            } else {
                vec2 q = p - vec2(sign(p.x+p.y*0.5)*kick*39.0,kick*kick*47.0);
                col = vec3(1.0,0.075,0.22);
                alpha = band(length(q),29.0,3.0)*(1.0-smoothstep(0.0,0.66,kick));
            }
            COLOR = vec4(col,clamp(alpha,0.0,1.0)*COLOR.a);
        }
        """;
}
