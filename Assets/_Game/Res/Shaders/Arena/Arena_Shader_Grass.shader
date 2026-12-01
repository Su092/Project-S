Shader "S/Outdoor/Grass Cards"
{
    Properties
    {
        _Night ("Night blend",Range(0,1))=0
        _WindStrength ("Tip travel (metres)",Range(0,.1))=.055
        _WindSpeed ("Wind speed",Float)=1.65
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #include "Arena_Shader_Palette.cginc"
            float _WindStrength,_WindSpeed;
            struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 wind:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 pos:SV_POSITION; float3 groundPoint:TEXCOORD0; float3 groundNormal:TEXCOORD1; float height:TEXCOORD2; };

            Varyings vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 root=unity_ObjectToWorld._m03_m13_m23;
                float scale=length(unity_ObjectToWorld._m00_m10_m20);
                float3 toEye=_WorldSpaceCameraPos-root;
                float3 facing=unity_OrthoParams.w>.5 || dot(toEye,toEye)<1e-6 ? UNITY_MATRIX_V[2].xyz : normalize(toEye);
                float3 right=cross(float3(0,1,0),facing);
                right=dot(right,right)<1e-6 ? UNITY_MATRIX_V[0].xyz : normalize(right);
                float3 up=normalize(cross(facing,right));
                float phase=dot(root.xz,float2(.73,.41))-_Time.y*_WindSpeed;
                float wind=(sin(phase)+.24*sin(phase*1.73+root.x)) * _WindStrength * v.wind.r;
                float x=(v.uv.x-.5)*.72;
                float3 world=root+scale*(right*(x+wind)+up*(v.uv.y*.54));
                Varyings o;
                o.pos=UnityWorldToClipPos(world);
                // Matrix Y carries the interpolated terrain normal; the billboard still faces the camera.
                o.groundNormal=normalize(unity_ObjectToWorld._m01_m11_m21);
                float2 offset=world.xz-root.xz;
                float surfaceY=root.y+.012-dot(o.groundNormal.xz,offset)/max(.01,o.groundNormal.y);
                o.groundPoint=float3(world.x,surfaceY,world.z);
                o.height=v.uv.y;
                return o;
            }

            half4 frag(Varyings i):SV_Target
            {
                float tipAccent=.85*smoothstep(.08,.72,i.height);
                return OutputColour(GroundSurfaceColour(i.groundPoint,i.groundNormal,tipAccent));
            }
            ENDCG
        }
    }
}
