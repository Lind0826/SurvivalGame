Shader "Survival/ArmorHitGlow"
{
    Properties { _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Rect, _Mapping, _Pulse, _Center, _Tint;
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 delta:TEXCOORD1; };
            Output vert(appdata_full v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.delta = mul(unity_ObjectToWorld,v.vertex).xy - _Center.xy;
                return o;
            }
            float maskAt(float2 uv)
            {
                float2 p = (uv-.5)*_Mapping.xy+.5;
                float2 coord = lerp(_Rect.xy,_Rect.zw,saturate(p));
                return tex2D(_MainTex,coord).a * step(max(abs(p.x-.5),abs(p.y-.5)),.5);
            }
            half4 frag(Output i):SV_Target
            {
                float t = _Pulse.x, tier = _Pulse.y, power = _Pulse.z;
                float phase = atan2(i.delta.y,i.delta.x+1e-6) - 6.283185*t;
                float wave = .5+.5*cos(phase*tier);
                float crest = pow(wave,6);
                float2 radius = _Mapping.zw*(.35+.55*power);
                float nearEdge = 0, halo = 0;
                [unroll] for(int k=0;k<8;k++)
                {
                    float2 d = radius*float2(cos(k*.78539816),sin(k*.78539816));
                    nearEdge = max(nearEdge,maskAt(i.uv+d*.38));
                    halo += maskAt(i.uv+d);
                }
                float rim = nearEdge*(.48+.32*power+.5*crest);
                float haze = halo*.125*(.45+power+crest);
                float flare = tier>2.5 ? pow(.5+.5*cos(phase*3+12*t),12)*.55 : 0;
                float fade = 1-smoothstep(.45,1,t);
                float alpha = saturate((rim+haze)*( .55+.45*wave+flare)) * fade;
                float3 color = lerp(_Tint.rgb,float3(1,1,1),nearEdge*crest*(.28+.45*power));
                return half4(color,alpha);
            }
            ENDCG
        }
    }
}
