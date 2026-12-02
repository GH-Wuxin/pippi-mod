using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;

namespace Pippi.PippiCode.Progression.Events;

[HarmonyPatch(typeof(NEventLayout), nameof(NEventLayout.SetEvent))]
internal static class RoomEventBackdrop
{
    private static Shader? _shade;

    private const string BackdropShaderCode = """
        shader_type canvas_item;
        render_mode unshaded;

        varying vec4 tint;
            uniform float drawing_area = 0.0;
            uniform float volume_degree = 0.0;
            uniform float projector = 0.0;
            uniform float demo = 0.0;

        void vertex() {
            tint = COLOR;
        }

        void fragment() {
            vec2 position = SCREEN_UV;
            float image_aspect = TEXTURE_PIXEL_SIZE.y / TEXTURE_PIXEL_SIZE.x;
            float view_aspect = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
            vec2 art_size = vec2(image_aspect / view_aspect * 0.76, 0.76);
            vec2 art_uv = (position - vec2(0.246, 0.52)) / art_size + vec2(0.5);
            vec3 art = texture(TEXTURE, clamp(art_uv, vec2(0.0), vec2(1.0))).rgb;
            vec2 tablet = inverse(mat2(vec2(0.191, -0.056), vec2(0.074, 0.125))) * (art_uv - vec2(0.192, 0.573));
            float inset = drawing_area > 0.0 ? 0.07 : 0.24;
            vec2 margins = min(tablet, 1.0 - tablet);
            float margin = min(margins.x, margins.y);
            float frame = 1.0 - smoothstep(0.0, 0.012, abs(margin - inset));
            art = mix(art, vec3(0.79, 0.29, 0.44), 0.80 * frame * step(0.01, abs(drawing_area)));
            vec2 dial = (art_uv - vec2(0.449, 0.572)) * vec2(1.0, 0.76);
            float a = volume_degree * 0.75 - 1.2;
            vec2 pointer = vec2(cos(a), sin(a)) * 0.015;
            float cap = 1.0 - smoothstep(0.001, 0.003, length(dial - pointer));
            art = mix(art, vec3(0.65, 0.28, 0.38), cap * step(0.01, abs(volume_degree)));
            vec2 cloth = (art_uv - vec2(0.612, 0.133)) / vec2(0.347, 0.338);
            if (cloth.x >= 0.0 && cloth.x <= 1.0 && cloth.y >= 0.0 && cloth.y <= 1.0) {
                float darken = max(0.0, -projector);
                art = mix(art, vec3(0.10, 0.082, 0.14), darken);
                if (projector > 0.0 || demo > 0.0) {
                    float trace = 0.0;
                    for (int i = 0; i < 6; i++) {
                        float x = 0.16 + float(i) * 0.133;
                        float y = demo == 2.0 ? 0.51 : 0.52 + 0.26 * sin(float(i) * 2.5);
                        float r = length((cloth - vec2(x, y)) * vec2(1.0, 1.19));
                        trace = max(trace, 1.0 - smoothstep(0.004, 0.013, abs(r - 0.033)));
                    }
                    art = mix(art, vec3(0.76, 0.29, 0.47), trace * 0.76);
                }
            }
            float edge = smoothstep(0.0, 0.065, art_uv.x) *
                (1.0 - smoothstep(0.93, 1.0, art_uv.x));
            edge *= smoothstep(0.0, 0.07, art_uv.y) * (1.0 - smoothstep(0.89, 1.0, art_uv.y));
            float lit_area = edge * (1.0 - smoothstep(0.35, 0.52, position.x));
            float luminance = dot(art, vec3(0.2126, 0.7152, 0.0722));
            vec3 subdued = mix(vec3(luminance), art, 0.86) * 0.90;
            vec3 ink = mix(vec3(0.074, 0.064, 0.100), vec3(0.036, 0.035, 0.052), position.x);
            COLOR = vec4(mix(ink, subdued, lit_area), 1.0) * tint;
        }
        """;

    private static void Postfix(NEventLayout __instance, EventModel eventModel)
    {
        if (eventModel is not (RoomEvent or Act4.PpyTransition) || __instance.GetNodeOrNull<TextureRect>("%Portrait") is not { } portrait)
            return;

        _shade ??= new Shader { Code = BackdropShaderCode };
        portrait.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        portrait.StretchMode = TextureRect.StretchModeEnum.Scale;
        var material = new ShaderMaterial { Shader = _shade };
        portrait.Material = material;
        if (eventModel is Act4.Act4Settings)
            Act4.PpyPresentation.RegisterSettings(material);
    }
}
