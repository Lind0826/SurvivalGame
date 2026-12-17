Shader "Survival/ShieldGuardFx"
{
    Properties { _Tint ("Element", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Tint;
            float _Tier, _Age, _Symbol;
            struct Output { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            Output vert(appdata_base v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = v.vertex.xy*2;
                return o;
            }
            float lineGlow(float d) { return exp2(-abs(d)*58); }
            float emblem(float2 p)
            {
                if (_Symbol == 1)
                {
                    p.x += .052*sin(17*p.y);
                    float flame = length(float2(p.x*(1.15+2*p.y),p.y*.68))-.16;
                    return max(flame,.074-length(p+float2(0,.085)));
                }
                if (_Symbol == 2)
                {
                    float drop = max(length(float2(p.x,min(p.y+.06,0)))-.16,
                                     abs(p.x)+.55*(p.y+.06)-.16);
                    return max(drop,.095-length(p+float2(.025,.035)));
                }
                if (_Symbol == 3)
                {
                    float y = p.y-.35*p.x-.025*sin(17*p.x);
                    return min(max(abs(y)-.027,abs(p.x)-.22),
                               max(abs(abs(y)-.105)-.025,abs(p.x)-.135));
                }
                float gem = abs(p.x)+.8*abs(p.y);
                return min(abs(gem-.16)-.027,gem-.065);
            }
            half4 frag(Output i):SV_Target
            {
                float2 p = i.p;
                float t = _Age;
                float x = abs(p.x);
                float d = max(max(x-.47,p.y-.57+.35*x),
                              max(x-.47+1.45*pow(max(0,-p.y),2),-p.y-.60+.63*x));
                float aa = max(.006,fwidth(d));
                float fill = 1-smoothstep(-aa,aa,d);
                float glyph = emblem(p-float2(0,.025));
                float mark = 1-smoothstep(-aa,aa,glyph);
                float rim = lineGlow(d)+.42*exp2(-abs(d)*15);
                float shine = exp2(-abs(p.y-.35*p.x-.75+2.3*t)*12)*fill;
                float accents = 0;
                if (_Tier >= 2)
                {
                    rim += .78*lineGlow(d+.085);
                    accents = .85*lineGlow(d-.045-.24*t)*(1-t);
                }
                if (_Tier >= 3)
                {
                    float a = atan2(p.y,p.x+1e-6)+t*.62;
                    float r = length(p);
                    float u = frac(a*1.909859+.5)-.5;
                    float radius = .63+.27*t+.055*cos(6*a);
                    float star = abs(r-radius)+abs(u)*.41;
                    accents += 1.6*lineGlow(star)+.58*lineGlow(r-.72)*smoothstep(.13,.28,abs(u));
                    rim += .65*lineGlow(d-.06);
                }
                float fade = 1-smoothstep(.49,1,t);
                float light = rim+accents+mark+.5*shine;
                float3 col = _Tint.rgb*(fill*(.22+.25*p.y)+light)
                           + float3(1,1,1)*(.58*mark+.31*rim+.45*shine+.36*accents);
                return half4(col*fade,saturate(.54*fill+light)*fade);
            }
            ENDCG
        }
    }
}
