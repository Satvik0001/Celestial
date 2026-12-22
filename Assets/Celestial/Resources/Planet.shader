Shader "Celestial/Planet"
{
    Properties
    {
        [PerRendererData] _MainTex ("Cloud map", 2D) = "white" {}
        _Turns ("Rotation", Float) = 0
        _RingTurns ("Ring rotation", Float) = 0
        _Cool ("Low clouds", Color) = (0.6,0.55,0.97,1)
        _Warm ("High clouds", Color) = (1,0.73,0.55,1)
        _Ring ("Ring ice", Color) = (1,.84,.67,1)
        _Strength ("Recolour", Float) = 0
        _Map ("Band offset, height, cosine and sine", Vector) = (0,1,1,0)
        _Rings ("Ring visibility", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Turns, _RingTurns, _Strength, _Rings;
            float4 _Map;
            half4 _Cool, _Warm, _Ring;
            struct V { float4 pos:SV_POSITION; float2 xy:TEXCOORD0; half4 color:COLOR; };
            V vert(appdata_full v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.xy=(v.texcoord.xy-.5)*float2(3.7,2.36);
                o.color=v.color;
                return o;
            }
            // Overlap the ends of the painted map for a continuous longitude seam.
            half3 clouds(float2 uv)
            {
                uv.x=frac(uv.x)*.91;
                uv.y=_Map.x+uv.y*_Map.y;
                half3 a=tex2D(_MainTex,uv).rgb;
                half3 b=tex2D(_MainTex,uv+float2(.91,0)).rgb;
                half3 raw=lerp(b,a,smoothstep(0,.09,uv.x));
                half heat=smoothstep(-.18,.38,raw.r-raw.b);
                half3 dye=lerp(_Cool.rgb,_Warm.rgb,heat);
                half value=dot(raw,half3(.27,.56,.17));
                half3 treated=dye*(.12+1.3*value)+smoothstep(.46,.87,value)*.36;
                return lerp(raw,treated,_Strength);
            }
            float strip(float r,float low,float high,float aa)
            {
                return smoothstep(low-aa,low+aa,r)*(1-smoothstep(high-aa,high+aa,r));
            }
            half4 frag(V i):SV_Target
            {
                // Intersect the orthographic view ray with a unit sphere, then tilt
                // the polar axis into the normal of the projected ring plane.
                float2 p=i.xy;
                float2 q=float2(dot(p,_Map.zw),dot(p,float2(-_Map.w,_Map.z)));
                float radius=length(p);
                float z=sqrt(saturate(1-dot(p,p)));
                float latitude=.9755*q.y+.22*z;
                float depth=.9755*z-.22*q.y;
                float longitude=atan2(q.x,depth+1e-6);
                float2 uv=float2(.5+longitude*.159155-_Turns,.5+asin(clamp(latitude,-.9999,.9999))*.31831);
                half3 albedo=clouds(uv);
                half ndl=dot(float3(p,z),float3(-.59,.70,.38));
                half day=smoothstep(-.38,.95,ndl);
                half3 light=lerp(half3(.074,.075,.17),half3(1.28,1.15,1.04),day);
                half3 body=albedo*light+half3(.018,.009,.042);
                half rim=pow(1-z,3);
                body+=rim*lerp(_Cool.rgb*.46,half3(1,.81,.61),day);
                body*=1-.23*strip(latitude,-.146,-.048,.032)*day*_Rings;
                float px=max(fwidth(radius)*.6,.0001);
                float disk=1-smoothstep(1-px,1+px,radius);
                half haze=exp2(-abs(radius-1)*25)*.19;
                half4 scene=half4(lerp(_Cool.rgb*haze,body,disk),lerp(haze,1,disk));

                // Project the ice into its tilted orbital plane. The globe occludes the far side.
                float r=length(float2(q.x,q.y/.22));
                float aa=max(fwidth(r)*.6,.0001);
                half coarse=strip(r,1.21,1.43,aa)*.42+strip(r,1.45,1.64,aa)*.84+strip(r,1.665,1.755,aa)*.51;
                half fine=strip(r,1.18,1.191,aa)+strip(r,1.412,1.432,aa)+strip(r,1.615,1.645,aa)+strip(r,1.78,1.798,aa);
                half lines=(sin(r*142)+sin(r*234))*.074*saturate(1-aa*38);
                half opacity=saturate(coarse*(1+lines)+fine*.74);
                opacity*=_Rings*(1-disk*step(0,q.y));
                half3 ice=lerp(_Ring.rgb,half3(1,.98,.94),saturate(fine*.78+lines+.16));
                ice*=.69+.31*smoothstep(-1.65,1.45,-q.x);
                if (opacity>0)
                {
                    // Moving ice streaks make rotation visible without wobbling the ring plane.
                    float angle=atan2(q.x,-q.y/.22)-_RingTurns*6.2831853;
                    half dust=.5+.3*cos(5*angle+9*r)+.2*cos(11*angle-18*r);
                    half glint=pow(saturate(cos(4*angle+3*r)),24);
                    ice=ice*(.78+.32*dust)+half3(1,.94,.83)*glint*.28;
                    opacity*=.82+.18*dust;
                }
                scene=lerp(scene,half4(ice,1),opacity);
                return scene*half4(i.color.rgb,1)*i.color.a;
            }
            ENDCG
        }
    }
}
