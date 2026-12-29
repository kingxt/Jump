// The camera-relative vista shares the tileable rock noise with the foreground.
float2 _Regions; // sediment, ocean. The remainder is fire.
float2 _Journey; // progress through the canyon, repeating ocean phase.
float sceneNoise(float2 uv) { return tex2D(_Noise,uv).r; }

// Backlit slot canyon. Each stratum scrolls at a different speed, revealing
// an arch rim and a second staircase of terraces behind the nearer ledges.
half3 sandstone(float2 p)
{
    float rise=.326+.5*_Journey.x;
    float2 uv=float2(p.x,p.y+rise*.36);
    half fog=sceneNoise(uv*float2(.38,.92)+float2(.01,-.014)*_Clock);
    float2 gap=float2(p.x-.52-.075*sin(6*rise),p.y-.67+rise*.12);
    half3 col=lerp(half3(.15,.068,.14),half3(.73,.468,.253),smoothstep(-.02,.68,p.y));
    float2 lamp=gap*float2(1.35,1.85);
    col+=half3(.33,.298,.194)*exp2(-29*dot(lamp,lamp));
    half fringe=sceneNoise(float2(p.x*.85,p.y*.25+rise*.46));
    half cut=sceneNoise(float2(p.x*2.4,p.y*.55+rise*.81));
    float ridge=.27*abs(gap.x-.045)+.28*fringe+.13*cut;
    half shard=sceneNoise(float2(p.x*3.17+.43,.21*rise+.13*p.y));
    float bed=p.y+rise*.22;
    float towers=smoothstep(.0,.012,ridge-bed+.42+.112*shard);
    col=lerp(col,half3(.39,.20,.144)+half3(.45,.34,.21)*p.y,towers*.83);
    float farWall=abs(gap.x-.08)*.54+.12*fringe+.14*cut;
    float mesa=smoothstep(.0,.012,farWall-bed+.337+.185*smoothstep(.27,.58,shard));
    col=lerp(col,half3(.222,.127,.14)+half3(.36,.25,.117)*fringe,mesa*.77);
    col+=half3(.12,.09,.015)*fog;
    float2 cliff=float2(p.x,p.y*1.45+rise*1.07);
    half broad=sceneNoise(cliff*float2(.44,.27));
    half grain=sceneNoise(cliff*float2(1.6,1.03));
    float arch=abs(gap.x+.08*(broad-.5))+.94*pow(abs(gap.y+.08),2.2)
        +.1*(grain-.5)+.21*(broad-.5);
    float stratum=frac(7*cliff.y+1.47*cliff.x+1.76*broad+.57*grain);
    half lip=smoothstep(.0,.12,stratum)*(1-smoothstep(.12,.77,stratum));
    half3 layers=lerp(half3(.126,.081,.099),half3(.63,.348,.18),.22*lip+.43*grain+.22*fog);
    layers+=half3(.51,.32,.108)*(1-smoothstep(.195,.269,arch));
    col=lerp(col,layers,smoothstep(.193,.215,arch));
    float bank=.277+.36*abs(gap.x)+.26*sceneNoise(float2(p.x*1.65,.63*rise))-.28*rise;
    half3 floorCol=lerp(half3(.092,.066,.128),half3(.32,.174,.145),.48*lip+.47*grain);
    col=lerp(col,floorCol,smoothstep(-.12,.008,bank-p.y));
    float beam=p.x-.34*(p.y-.5)+.03*sin(.4*_Clock);
    half rays=sceneNoise(float2(beam*1.36,.05*p.y+.035*rise));
    col+=half3(.24,.16,.064)*rays*rays*smoothstep(.08,.60,p.y)*fog;
    return col;
}

half3 openWater(float2 p)
{
    // Only full texture periods or periodic functions of phase cross the seam.
    float upper=.5-.5*cos(6.2831853*_Journey.y);
    float t=_Clock;
    float2 drift=float2(.014*t,3*_Journey.y-.024*t);
    float2 sea=p*float2(.39,.66)+drift;
    half haze=sceneNoise(sea);
    half soft=sceneNoise(p*float2(.5733,.9702)+float2(.012*t,2*_Journey.y-.021*t));
    float depth=saturate(p.y+.062*haze+.07*upper);
    half3 col=lerp(half3(.008,.044,.162),half3(.0,.52,.66),depth*depth);
    col+=half3(.016,.112,.134)*haze*soft;
    // Retreating seabed spurs are deliberately softer than the kick walls.
    float valley=abs(p.x-.5)+.30*sceneNoise(float2(p.x*.755,.24*upper-.002*t));
    float coast=.08+.25*valley+.09*soft-.055*upper;
    col=lerp(col,half3(.012,.19,.252),.56*smoothstep(.0,.025,coast+.148*soft-p.y));
    float reef=.15*valley+.09*sceneNoise(float2(p.x*1.74,_Journey.y-.008*t))+.058*soft+.024*haze;
    col=lerp(col,half3(.009,.045,.14),smoothstep(.0,.084,reef-p.y)*.82);
    // Diverging shafts refract at a moving surface overhead.
    float ray=(p.x-.65+.04*sin(t*.34))/(1.48-p.y*.73);
    half light=sceneNoise(float2(ray*.83+.015*t,.018*t));
    half streak=sceneNoise(float2(ray*2.87-.013*t,.027*p.y+.004*t));
    col+=half3(.235,.62,.55)*(.83*light*light+.62*streak*light)*depth*depth;
    col+=half3(.29,.48,.40)*exp2(-4*abs(ray))*smoothstep(.58,1,p.y);
    float distanceToTop=max(.10,1.15-p.y-.064*upper);
    float2 caustic=float2(p.x-.5,.115)/distanceToTop;
    half ripple=sceneNoise(caustic*.8+float2(.008,.011)*t);
    half net=tex2D(_Noise,caustic*float2(.42,.72)+.09*ripple+float2(.013,-.019)*t).g;
    col+=half3(.22,.56,.54)*smoothstep(.70,.96,p.y+.07*upper)
        *(.57*ripple+.43*(1-smoothstep(.016,.19,net)));
    return col;
}

half3 ascentDepth(float2 p)
{
    // Lift the new layer into view from above. Keep shader branches uniform.
    float total=_Regions.x+_Regions.y;
    float2 front=float2(total,_Regions.y);
    front=saturate(front+(p.y-.5)*3.45*front*(1-front));
    half3 col=0;
    UNITY_BRANCH if(total>0)
    {
        half land=front.x-front.y;
        UNITY_BRANCH if(_Regions.x>0) col+=land*sandstone(p);
        UNITY_BRANCH if(_Regions.y>0) col+=front.y*openWater(p);
        float2 world=float2(p.x*360,_View.y*(p.y-.5));
        half3 calm=half3(.206,.118,.151)*land+half3(.023,.146,.254)*front.y;
        col=lerp(col,calm,quietZone(world)*.63);
    }
    UNITY_BRANCH if(total<1) col+=furnaceDepth(p)*(1-front.x);
    return col;
}
