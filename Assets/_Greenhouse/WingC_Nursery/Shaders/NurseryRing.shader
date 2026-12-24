// The ring on the floor where the player can stand: flat, bright, with a dark edge so it is clear on light and dark floors.
// It is drawn as if it were much closer to the eye, so floors, steps, mats and furniture never cut pieces out of it. Only what is right in front of the player,
// like the hands, still covers it.
Shader "Nursery/Ring"
{
    Properties
    {
        _Color ("Yellow", Color) = (1, 0.8, 0.12, 1)
        _Edge ("Edge", Color) = (0.45, 0.24, 0.02, 1)
        _Parts ("Parts", Float) = 6
        _Half ("Half the width in metres", Float) = 0.42
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+5" "DisableBatching" = "True" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Edge; float _Parts, _Half;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformObjectToWorld(i.positionOS), eye = GetCameraPositionWS();
                o.positionCS = TransformWorldToHClip(p);
                float4 front = TransformWorldToHClip(lerp(eye, p, 0.35));
                o.positionCS.z = front.z / front.w * o.positionCS.w;
                o.at = i.positionOS.xz / _Half; return o;
            }
            // 1 inside the band from a to b, with soft borders
            float Band(float r, float a, float b, float soft) { return smoothstep(a - soft, a + soft, r) * (1 - smoothstep(b - soft, b + soft, r)); }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.at), soft = max(fwidth(r), 0.004);
                float turn = frac(atan2(i.at.y, i.at.x) / 6.2831853 * _Parts), along = abs(turn - 0.5) / _Parts * 6.2831853 * r;      // distance from the middle of a part
                float half_ = 0.34 / _Parts * 6.2831853 * r;
                float part = Band(r, 0.74, 0.93, soft) * (1 - smoothstep(half_ - soft, half_ + soft, along));
                float partEdge = Band(r, 0.70, 0.97, soft) * (1 - smoothstep(half_ + 0.04 - soft, half_ + 0.04 + soft, along));
                float inner = Band(r, 0.56, 0.62, soft), innerEdge = Band(r, 0.535, 0.645, soft);
                float yellow = max(part, inner), edge = max(partEdge, innerEdge), fill = (1 - smoothstep(0.5, 0.56, r)) * 0.16;
                half4 c = half4(_Color.rgb, fill);
                c = lerp(c, half4(_Edge.rgb, 0.8), edge); c = lerp(c, half4(_Color.rgb, 1), yellow);
                return c;
            }
            ENDHLSL
        }
    }
}
