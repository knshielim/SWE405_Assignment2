// Soft light around the star: a flat square that always faces the player, with a bright middle and slow rays.
Shader "Nursery/Glow"
{
    Properties
    {
        _Color ("Light", Color) = (1, 0.8, 0.32, 1)
        _Strength ("Strength", Range(0, 2)) = 0.8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "DisableBatching" = "True" }
        Pass
        {
            ZWrite Off Cull Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Strength;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 mid = TransformObjectToWorld(float3(0, 0, 0)); float size = length(TransformObjectToWorldDir(float3(0, 1, 0), false));
                float3 to = normalize(GetCameraPositionWS() - mid), right = normalize(cross(float3(0, 1, 0), to)), up = cross(to, right);
                o.positionCS = TransformWorldToHClip(mid + (right * i.positionOS.x + up * i.positionOS.y) * size); o.at = i.positionOS.xy * 2; return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.at), a = atan2(i.at.y, i.at.x), t = _Time.y;
                half beat = 0.8h + 0.2h * sin(t * 2.2);
                half rays = pow(abs(cos(a * 4 + t * 0.25)), 10) * 0.6h + pow(abs(cos(a * 3 - t * 0.17)), 16) * 0.4h;
                half k = (exp(-r * r * 7) * 0.75h + rays * exp(-r * 2.6) * 0.45h) * saturate((1 - r) * 2.5) * beat * _Strength;
                return half4(_Color.rgb * k, k * 0.65h);
            }
            ENDHLSL
        }
    }
}
