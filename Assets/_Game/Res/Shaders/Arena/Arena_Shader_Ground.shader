Shader "S/Outdoor/Procedural Ground"
{
    Properties
    {
        _Night ("Night blend", Range(0,1)) = 0
        [HideInInspector] _PlayCircle ("Play area centre XZ and radius", Vector) = (0,0,0,0)
    }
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
            float4 _PlayCircle;
            struct Vertex { float4 pos : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            Varyings vert(Vertex v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.world = mul(unity_ObjectToWorld,v.pos).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 ground = GroundSurfaceColour(i.world,i.normal,0);
                float offset = length(i.world.xz - _PlayCircle.xy) - _PlayCircle.z;
                float pixel = max(.001, fwidth(offset));
                // A 16 cm stripe on the ground, with subpixel coverage for the overview.
                float halfWidth = max(.08, min(.5 * pixel, .25));
                float coverage = saturate((halfWidth + .5 * pixel - abs(offset)) / pixel);
                coverage = min(coverage, 2 * halfWidth / pixel) * step(.001, _PlayCircle.z);
                return OutputColour(lerp(ground, float3(.56,.56,.56), coverage));
            }
            ENDCG
        }
    }
}
