shader_type canvas_item;
render_mode unshaded;
// Echo Sluice: lit pockets in masonry. The old resource path is retained
// so a reviewed source overlay need not remove or replace any extra UIDs.
uniform float tick = 0.0;
uniform float beat = 0.0;
uniform float surge = 0.0;
uniform float dim = 0.0;
uniform float iris = 0.0;
uniform float still = 0.0;
uniform vec2 heart = vec2(.695,.52);
float sat(float x) {return clamp(x,0.0,1.0);}
float blob(vec2 d, vec2 span) {vec2 q=d/span; return pow(max(0.0,1.0-dot(q,q)),2.0);}
float rand1(float p) {return fract(sin(p*353.93+57.221)*479.43);}
vec3 slats(vec3 base, vec2 uv, float mask, float shut) {
    vec2 loc=vec2(uv.x,uv.y+.093*uv.x);
    float slot=(loc.y-.146)*15.1;
    float idx=floor(slot);
    float close=smoothstep(max(0.,idx*.065),min(.999,.47+idx*.061),shut);
    float v=fract(slot);
    float j=rand1(idx);
    float h=close*(.946+.047*j);
    float reach=step(.0001,h)*(1.0-smoothstep(h-.006,h+.006,v));
    vec3 col=mix(vec3(.075,.109,.133),vec3(.15,.20,.185),j*.55);
    col=mix(col,vec3(.076,.110,.125),smoothstep(0.,.89,v));
    float split=fract(v*6.3+uv.x*2.5+j+sin(uv.x*71.+j*9.)*.08);
    col*=1.0-.13*step(.945,split);
    col+=vec3(.065,.081,.074)*step(v,.044);
    col+=vec3(.076,.116,.12)*step(h-.057,v)*(1.0-.72*close);
    float seam=abs(uv.x-cos(idx*1.96)*.005-.127);
    col*=1.0-.3*step(seam,.0021);
    vec2 nail=vec2(uv.x-.111,v*.065-.026);
    col+=vec3(.128,.081,.028)*blob(nail,vec2(.0045,.0075));
    vec3 through=base*vec3(.84,.93,.97);
    through*=mix(1.0,.38,smoothstep(.58,1.,close));
    return mix(base,mix(through,col,reach),mask);
}
void fragment(){
    vec2 uv=UV;
    float t=tick;
    vec2 pos=uv;
    float in_arch=blob(uv-vec2(.144,.407),vec2(.14,.35));
    float near_weed=blob(uv-vec2(.101,.205),vec2(.086,.106))
              +blob(uv-vec2(.336,.066),vec2(.13,.14))
              +blob(uv-vec2(.945,.341),vec2(.06,.13));
    pos.x+=near_weed*.0017*(sin(1.37*t+uv.y*17.)+.43*sin(1.75*t+uv.y*23.));
    pos.x+=in_arch*.0008*sin(uv.y*27.+t*.58);
    float wetline=blob(uv-vec2(.114,.566),vec2(.15,.051))+blob(uv-vec2(.943,.61),vec2(.135,.061));
    pos.y+=wetline*.00061*(sin(t*3.3+uv.y*411.+uv.x*52.)+.4*cos(t*5.+uv.y*810.));
    vec3 wall=texture(TEXTURE,pos).rgb;
    // Use the plate's own tint as the matte so the shutters tuck behind
    // individual stones rather than wiping a rectangular panel across them.
    float waterlight=smoothstep(.30,.43,wall.g)*smoothstep(.034,.102,wall.g-wall.r);
    // The tiny amber lamps and pale edges of the far dock are behind the
    // shutters too. Keep the dark broken boards in the nearer plane.
    float lamps=smoothstep(.34,.49,max(wall.r,wall.g))*smoothstep(.04,.16,in_arch);
    float far_blue=smoothstep(.227,.34,wall.g)*smoothstep(.034,.087,wall.b-wall.r);
    float aperture=clamp(.005+min((uv.y-.146)*.433,.050+(uv.y-.262)*.202),.0,.074);
    float window=1.0-smoothstep(aperture,aperture+.009,abs(uv.x-.144));
    waterlight=max(max(lamps,far_blue)*window,waterlight);
    float arch=smoothstep(.009,.05,in_arch)*waterlight*(1.-smoothstep(.528,.567,uv.y));
    float shut=max(dim,iris*.57);
    vec3 col=slats(wall,uv,arch,shut);
    vec2 ray=vec2(uv.x+.23-.70*uv.y,uv.y);
    float haze=blob(uv-vec2(.217,.442),vec2(.278,.285));
    float shaft=pow(max(0.,cos(12.*ray.x+sin(.21*t)*.26-1.65)),4.)*.51
              +pow(max(0.,cos(48.*ray.x+.10*t-2.05)),8.)*.13;
    float caustic=.64+.15*sin(t*1.79+uv.y*28.+uv.x*6.)+.17*sin(t*.93+uv.x*19.-uv.y*12.);
    col+=vec3(.047,.125,.135)*haze*(.48+shaft+caustic*.26)*(1.-shut);
    col+=vec3(.025,.08,.061)*arch*caustic*(1.-shut);
    // Edge and depth falloff leave the actor and the real intent readable.
    vec2 v=(uv-vec2(.53,.44))*vec2(1.38,1.15);
    float vignette=.235*smoothstep(.15,.89,dot(v,v));
    col*=1.-vignette-.29*shut;
    col*=1.0-.15*smoothstep(.66,.90,uv.y);
    vec2 seal=uv-heart;
    float ring=blob(seal,vec2(.197,.325));
    float live=1.-still;
    col+=ring*vec3(.116,.031,.019)*(.50+beat*.23+surge*1.25)*live;
    col*=1.-iris*.24*ring;
    vec2 fog=uv-vec2(.445,.562);
    float breath=.71+.17*cos(uv.x*17.+t*.57)+.13*sin(uv.x*33.+uv.y*11.-t*.7);
    col+=vec3(.022,.057,.064)*blob(fog,vec2(.66,.061))*breath*(1.-shut);
    // Puddles occupy individual cracks, never a flat mirror.
    vec2 d=vec2(uv.x-heart.x,uv.y-.709);
    float edge=cos(uv.x*43.+uv.y*127.)*.75+sin(uv.x*71.+uv.y*245.)*.24;
    float shutter=sin(uv.y*219.+1.8*sin(uv.x*41.+uv.y*29.))+edge;
    float surfaces=smoothstep(.11,.55,shutter)*smoothstep(.33,.82,wall.b*6.);
    float ripple=.68+.32*sin(uv.y*479.+uv.x*41.+t*1.44+.6*sin(uv.x*111.-t*1.73));
    float glint=blob(d,vec2(.175,.050))+blob(d+vec2(.062,-.069),vec2(.120,.026));
    col+=vec3(.24,.087,.067)*glint*(.26+surfaces*ripple)*(.41+beat*.37+surge*.75)*live*(1.-iris);
    vec2 d2=uv-vec2(.152,.605);
    col+=vec3(.044,.163,.166)*blob(d2,vec2(.36,.115))*(.15+surfaces*ripple)*(.76+.24*caustic)*(1.-shut);
    col+=vec3(.073,.072,.041)*blob(uv-vec2(.51,.31),vec2(.219,.182))*surge*.44;
    COLOR=vec4(clamp(col,0.,1.),1.);
}
