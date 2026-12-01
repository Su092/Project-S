Shader "S/Outdoor/Reward Pigment"
{
    Properties { _Color ("Pigment", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Arena_Shader_Palette.cginc"

            float4 _Color;
            float _ArenaNightBlend;
            struct Varyings { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 pigment = _Color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    pigment = LinearToGammaSpace(pigment);
                #endif
                float3 light = lerp(float3(1,.975,.95), float3(.86,.81,.95), _ArenaNightBlend);
                float3 shade = lerp(float3(.83,.73,.79), float3(.59,.52,.71), _ArenaNightBlend);
                shade += float3(-.05,.05,-.09) * _ArenaGreenBlend;
                light += float3(-.025,.01,-.065) * _ArenaGreenBlend;
                return OutputColour(pigment * lerp(shade, light, LightBand(i.normal, .23)));
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
