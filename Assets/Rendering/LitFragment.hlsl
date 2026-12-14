// The end of the lit shaders' forward pass: URP's PBR lighting, pre-exposed, then the fog. Include after Lighting.hlsl.
// Since Unity 7 b1 URP divides the lighting by PI (its "off-by-pi" fix) and gives it back through the pre-exposure
// (_EXPOSURE, LitKeywords.hlsl; the -log2(PI) EV Exposure override of DefaultVolumeProfile.asset), as URP's Lit does.
// The emission is authored as it shows on screen: it is divided by the exposure first, so that it stays where it was.
#ifndef LIT_FRAGMENT_INCLUDED
#define LIT_FRAGMENT_INCLUDED

half4 LitFragment(InputData inputData, SurfaceData surface)
{
    inputData.preExposureMultiplier = GetPreExposureMultiplier();
    surface.emission /= inputData.preExposureMultiplier;
    half4 color = UniversalFragmentPBR(inputData, surface);
    color.rgb = ClampExposed(inputData.preExposureMultiplier * color.rgb);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    return color;
}

#endif
