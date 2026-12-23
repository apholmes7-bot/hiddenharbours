#ifndef HH_PLANT_YEAR
#define HH_PLANT_YEAR
// Early Spring, strength of The Turn, Hard Winter, fraction through this season.
// All zero in High Summer. Colours here are linear.
float4 _PlantYear;
float _FoliageSnow;
float4 _SnowEdgeGrade;

half3 PlantStraw(half3 rgb, float upward)
{
    half value = dot(rgb, half3(.23,.69,.08));
    half3 straw = half3(1.43,.94,.42) * value + half3(.035,.019,.009);
    half3 bud = half3(.86,1.23,.52) * value + half3(.012,.027,.003);
    float spring = _PlantYear.x * smoothstep(.06,.56,_PlantYear.w);
    float dry = max(_PlantYear.y, max(_PlantYear.z, _PlantYear.x - spring));
    half3 result = lerp(lerp(rgb, straw, dry), bud, spring);
    return lerp(result, half3(.71,.8,.85) * (1.0 + _SnowEdgeGrade.rgb), saturate(upward * _FoliageSnow));
}
#endif
