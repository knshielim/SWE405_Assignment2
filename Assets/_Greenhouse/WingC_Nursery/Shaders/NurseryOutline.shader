// The glowing outline: the same shape, a little larger. Drawn after the mask, once per pixel, so it is one even line around the thing.
// The width grows with the distance, so it looks the same from near and far.
Shader "Nursery/Outline"
{
    Properties
    {
        _Color ("Light", Color) = (1, 0.86, 0.25, 0.95)
        _Width ("Width at 1 m, in metres", Float) = 0.004
        _Most ("Largest width", Float) = 0.02
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+31" }
        Pass
        {
            ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
            Stencil { Ref 1 Comp NotEqual Pass Replace }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _Width, _Most;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = TransformObjectToWorld(i.positionOS); float away = distance(w, GetCameraPositionWS());
                w += TransformObjectToWorldNormal(i.normalOS) * min(_Width * max(away, 0.3), _Most);
                o.positionCS = TransformWorldToHClip(w); return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(_Color.rgb, _Color.a * (0.82h + 0.18h * sin(_Time.y * 3.0))); }
            ENDHLSL
        }
    }
}
