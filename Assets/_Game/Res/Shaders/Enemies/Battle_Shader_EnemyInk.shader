Shader "S/Battle/Enemy Ink"
{
    Properties
    {
        _MainTex ("Body and eye atlas", 2D) = "black" {}
        _Liquid ("Liquid finish", Range(0,1)) = 0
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
            #include "../Arena/Arena_Shader_Palette.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Liquid, _ArenaNightBlend;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 atlas = tex2D(_MainTex, i.uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    atlas = LinearToGammaSpace(atlas);
                #endif

                // The ten atlases share a charcoal body, lighter plates and coral eyes.
                float plate = saturate((atlas.b * 255.0 - 40.0) / 32.0) * (1.0 - _Liquid);
                float eye = saturate((atlas.r - atlas.b + 0.015) / 0.69) * (1.0 - _Liquid);
                float3 n = normalize(i.normal);
                float lit = LightBand(n, 0.23);
                float3 dayShade = lerp(float3(39,23,38), float3(53,30,48), plate);
                float3 dayLight = lerp(float3(59,35,53), float3(84,47,69), plate);
                float3 nightShade = lerp(float3(27,15,40), float3(42,23,58), plate);
                float3 nightLight = lerp(float3(53,32,71), float3(78,48,93), plate);
                float3 shade = lerp(dayShade, nightShade, _ArenaNightBlend);
                float3 light = lerp(dayLight, nightLight, _ArenaNightBlend);
                shade += (lerp(float3(29,37,33),float3(40,48,41),plate) - dayShade) * _ArenaGreenBlend;
                light += (lerp(float3(47,58,49),float3(65,77,62),plate) - dayLight) * _ArenaGreenBlend;
                float3 colour = lerp(shade, light, lit);

                // Give only the burst fragments a small, tinted wet glint.
                float3 halfDir = normalize(normalize(UnityWorldSpaceViewDir(i.world)) + normalize(_WorldSpaceLightPos0.xyz));
                float glint = smoothstep(0.94, 0.97, dot(n, halfDir)) * lit;
                colour += _Liquid * glint * float3(36,21,34);
                // Apply dusk dimming before adding the coral eye colour.
                colour *= lerp(1.0, .85, _ArenaNightBlend);
                colour = lerp(colour, lerp(float3(246,83,85), float3(255,104,111), _ArenaNightBlend), eye);
                return OutputColour(colour / 255.0);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
