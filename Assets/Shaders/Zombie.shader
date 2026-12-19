// Our own zombie shader (HLSL, URP). It does three things:
//   1. Blinn-Phong lighting, computed per pixel: ambient + diffuse + specular for every light.
//   2. Glow: adds _GlowColor on top (used by the eyes material, black on the skin and clothes).
//   3. Dissolve: pixels whose noise value is below _Dissolve are thrown away, with a burning edge.
Shader "Custom/Zombie"
{
    Properties
    {
        _BaseMap ("Colour texture", 2D) = "white" {}
        [Normal] _BumpMap ("Normal map", 2D) = "bump" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _SpecularStrength ("Specular strength (ks)", Range(0,1)) = 0.15
        _Shininess ("Shininess (n)", Range(1,128)) = 24
        [HDR] _GlowColor ("Glow colour", Color) = (0,0,0,1)
        [HDR] _EdgeColor ("Dissolve edge colour", Color) = (6,1.5,0.2,1)
        _Dissolve ("Dissolve (0 solid, 1 gone)", Range(0,1)) = 0
    }

    HLSLINCLUDE // code shared by all passes
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _Tint, _GlowColor, _EdgeColor;
        half _SpecularStrength, _Shininess, _Dissolve;
    CBUFFER_END

    struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float2 uv         : TEXCOORD0;
        float3 positionWS : TEXCOORD1;
        float3 normalWS   : TEXCOORD2;
        float4 tangentWS  : TEXCOORD3;
    };

    // Vertex shader: object space -> world space (M) -> clip space (P * V).
    Varyings Vert(Attributes v)
    {
        Varyings o;
        o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.normalWS   = TransformObjectToWorldNormal(v.normalOS);
        o.tangentWS  = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
        o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
        return o;
    }

    // Value noise: a random number per grid cell, blended smoothly between the 4 nearest cells.
    float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
    float Noise(float2 p)
    {
        float2 cell = floor(p), f = frac(p);
        f = f * f * (3 - 2 * f); // smoothstep
        return lerp(lerp(Hash(cell),               Hash(cell + float2(1,0)), f.x),
                    lerp(Hash(cell + float2(0,1)), Hash(cell + float2(1,1)), f.x), f.y);
    }

    // How far this pixel is from being dissolved. clip() discards the pixel when it is negative.
    float DissolveDistance(float2 uv)
    {
        float d = Noise(uv * 25) - _Dissolve;
        if (_Dissolve > 0) clip(d);
        return d;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off // draw both sides: the shirt is open, and holes appear while dissolving

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            // Blinn-Phong for one light: (kd * N.L + ks * (N.H)^n) * light colour * attenuation
            half3 BlinnPhong(Light light, half3 albedo, half3 N, half3 V)
            {
                half3 H = normalize(light.direction + V); // half-vector between light and viewer
                half diffuse  = saturate(dot(N, light.direction));
                half specular = diffuse > 0 ? pow(saturate(dot(N, H)), _Shininess) * _SpecularStrength : 0;
                return (albedo * diffuse + specular) * light.color * light.distanceAttenuation * light.shadowAttenuation;
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                float d = DissolveDistance(i.uv);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _Tint.rgb;

                // Normal map: rotate the stored normal from tangent space into world space.
                half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv));
                float3 bitangent = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w;
                half3 N = normalize(mul(normalTS, float3x3(i.tangentWS.xyz, bitangent, i.normalWS)));
                if (!frontFace) N = -N;
                half3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);

                half3 color = albedo * SampleSH(N); // ambient
                color += BlinnPhong(GetMainLight(TransformWorldToShadowCoord(i.positionWS)), albedo, N, V); // moon

                #if defined(_ADDITIONAL_LIGHTS) // lamps, flashlight, muzzle flash
                InputData inputData = (InputData)0; // LIGHT_LOOP uses these two to find the nearby lights
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    color += BlinnPhong(GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1)), albedo, N, V);
                LIGHT_LOOP_END
                #endif

                color += _GlowColor.rgb * (1 - _Dissolve);
                if (_Dissolve > 0 && d < 0.06) color += _EdgeColor.rgb * (1 - d / 0.06); // burning edge

                return half4(MixFog(color, InitializeInputDataFog(float4(i.positionWS, 1), 0)), 1);
            }
            ENDHLSL
        }

        // Draws the zombie into the shadow maps. Dissolved pixels cast no shadow.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition; // set by URP for the light being drawn

            Varyings ShadowVert(Attributes v)
            {
                Varyings o = Vert(v);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 L = normalize(_LightPosition - o.positionWS);
                #else
                float3 L = _LightDirection;
                #endif
                // Small offset (bias) so the surface doesn't shadow itself.
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS, L)));
                return o;
            }
            half4 ShadowFrag(Varyings i) : SV_Target { DissolveDistance(i.uv); return 0; }
            ENDHLSL
        }

        // Depth and normals, used by URP effects such as ambient occlusion.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            float DepthFrag(Varyings i) : SV_Target { DissolveDistance(i.uv); return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            half4 NormalFrag(Varyings i) : SV_Target { DissolveDistance(i.uv); return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
