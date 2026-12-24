// Marks where a highlighted thing can be seen, so its outline is only drawn around it and never across it.
Shader "Nursery/Outline Mask"
{
    Properties { [Enum(UnityEngine.Rendering.CompareFunction)] _Test ("Depth test", Float) = 4 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+30" }
        Pass
        {
            ZWrite Off ZTest [_Test] Cull Off ColorMask 0 Offset -1, -1
            Stencil { Ref 1 Pass Replace }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i) { Varyings o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(i.positionOS); return o; }
            half4 Frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
