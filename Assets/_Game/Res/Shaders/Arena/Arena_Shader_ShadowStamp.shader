Shader "Hidden/S/Outdoor/ShadowStamp"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _ArenaShadowRect;
            float2 _ArenaShadowRay, _ArenaShadowHeight;
            struct Varyings { float4 pos : SV_POSITION; float3 source : TEXCOORD0; };

            Varyings vert(float4 vertex : POSITION)
            {
                Varyings o;
                float3 w = mul(unity_ObjectToWorld,vertex).xyz;
                float2 projected = w.xz + w.y * _ArenaShadowRay;
                float2 clip = ((projected-_ArenaShadowRect.xy)*_ArenaShadowRect.zw)*2-1;
                #if UNITY_UV_STARTS_AT_TOP
                    clip.y = -clip.y;
                #endif
                float height = saturate((w.y-_ArenaShadowHeight.x)*_ArenaShadowHeight.y);
                #if defined(UNITY_REVERSED_Z)
                    float depth = height;
                #else
                    float depth = lerp(UNITY_NEAR_CLIP_VALUE,1.,1.-height);
                #endif
                o.pos = float4(clip,depth,1);
                o.source = float3(unity_ObjectToWorld._m03_m23,w.y);
                return o;
            }
            float4 frag(Varyings i) : SV_Target { return float4(i.source,1); }
            ENDCG
        }
        // Average sixteen covered/uncovered subpixels with four bilinear reads.
        // Both the caster data and coverage are averaged before the receiver decodes them.
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex ResolveVertex
            #pragma fragment ResolvePixel
            #include "UnityCG.cginc"
            float4 _ArenaShadowTile;
            float _ArenaShadowSampleOffset;
            sampler2D _ArenaShadowTileSource;

            struct ResolveVaryings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            ResolveVaryings ResolveVertex(uint id : SV_VertexID)
            {
                static const float2 corners[6] = {
                    float2(0,0),float2(1,0),float2(0,1),
                    float2(0,1),float2(1,0),float2(1,1)
                };
                ResolveVaryings o;
                o.uv = corners[id];
                float2 clip = (_ArenaShadowTile.xy+o.uv*_ArenaShadowTile.zw)*2-1;
                #if UNITY_UV_STARTS_AT_TOP
                    clip.y = -clip.y;
                #endif
                o.pos = float4(clip,0,1);
                return o;
            }

            float4 ResolvePixel(ResolveVaryings i) : SV_Target
            {
                float2 d = float2(_ArenaShadowSampleOffset,_ArenaShadowSampleOffset);
                return .25 * (tex2D(_ArenaShadowTileSource,i.uv-d)
                            + tex2D(_ArenaShadowTileSource,i.uv+d)
                            + tex2D(_ArenaShadowTileSource,i.uv+float2(d.x,-d.y))
                            + tex2D(_ArenaShadowTileSource,i.uv+float2(-d.x,d.y)));
            }
            ENDCG
        }
    }
}
