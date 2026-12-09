// The VR holsters' bubble: see-through in the middle, glowing towards the rim. Its tint sets the glow colour, its alpha how strong it is.
// HEADER: Description = "See-through bubble with a glowing rim, for the VR holsters. Its tint sets the glow colour, its alpha how strong it is.";

import sbox.pass.v1;

[Group( "Rim", 0 ), Order( 0 ), Range( 1.0, 12.0 )] float RimPower = 5.0;

[shader( "vertex" )]
PixelInput MainVs( VertexInput i )
{
	return FinalizeVertex( ProcessVertex( i ) );
}

// Translucent and casts no shadows, so the holster never hides what's slotted in it
[Blend( BlendMode.Alpha ), NoDepthWrite, Translucent, ShaderFlag( "DoNotCastShadows" )]
[shader( "pixel" )]
float4 MainPs( PixelInput i ) : SV_Target0
{
	float3 position = i.vPositionWithOffsetWs + g_vHighPrecisionLightingOffsetWs.xyz;
	float3 view = CalculatePositionToCameraDirWs( position );
	float rim = pow( 1.0 - saturate( dot( normalize( i.vNormalWs ), view ) ), RimPower );

	// The object's tint
	float4 tint = i.vVertexColor;
	return float4( tint.rgb, saturate( rim * tint.a ) );
}
