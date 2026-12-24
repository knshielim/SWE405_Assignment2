// The star marker: see-through gold with bright edges. The first pass only writes depth, so its own back never shows through.
Shader "Nursery/Star"
{
    Properties
    {
        _Light ("Light side", Color) = (1, 0.86, 0.42, 1)
        _Deep ("Dark side", Color) = (0.86, 0.46, 0.06, 1)
        _Alpha ("See-through", Range(0, 1)) = 0.62
        _Shine ("Bright edges", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Light, _Deep; half _Alpha, _Shine;
        CBUFFER_END
        struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes i)
        {
            Varyings o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 w = TransformObjectToWorld(i.positionOS); o.positionCS = TransformWorldToHClip(w);
            o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.viewWS = GetWorldSpaceViewDir(w); return o;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half4 Frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.normalWS), v = normalize(i.viewWS);
                half side = saturate(0.5h + 0.35h * n.y + 0.4h * dot(n, normalize(half3(0.5h, 0.3h, -0.6h))));
                half edge = pow(1.0h - saturate(dot(n, v)), 2.0h), beat = 0.5h + 0.5h * sin(_Time.y * 2.2);
                half3 c = lerp(_Deep.rgb, _Light.rgb, side) + edge * _Shine + beat * 0.08h;
                return half4(c, saturate(_Alpha + edge * 0.35h + beat * 0.1h));
            }
            ENDHLSL
        }
    }
}
