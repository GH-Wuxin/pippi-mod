shader_type canvas_item;
render_mode unshaded;
// The stage art stays in its original pixel space. All masks are on the
// architecture: no screen texture, depth sampling, Light2D or gameplay RNG.
uniform vec4 beats;     // clock, music phase, organ rotation, live spinner
uniform vec4 dynamics;  // attack, contact, anticipation, rise
uniform vec4 finish;    // shutter, exit, time since wave, direction
uniform vec4 movement;  // warmup, timing, spin, rank
uniform vec4 ivory : source_color;
uniform vec4 enamel : source_color;

float soft(vec2 p) {
    return max(0.0, 1.0 - dot(p,p));
}
float glow(vec2 p) {
    return 1.0 / (1.0 + dot(p,p));
}
float band(float d, float width) {
    return 1.0 - smoothstep(0.0,width,abs(d));
}
float tick(float x) {
    float c = 0.5 + 0.5*cos(x*6.283185);
    float u = c*c;
    return u*u;
}
float fleck(vec2 p, float t) {
    vec2 cell = floor(p);
    vec2 v = fract(cell*vec2(.1031,.11369));
    v += dot(v,v.yx+19.19);
    vec2 ph = fract(vec2(v.x*v.y,v.x+v.y)*v.yx);
    vec2 q = fract(p)-0.13-0.74*ph;
    float a = 1.0-smoothstep(0.0,0.0019,dot(q,q));
    return a*(.48+.42*sin(1.7*t+7.0*ph.x)) * smoothstep(.18,.70,ph.y);
}
vec3 horizon(vec2 p, float clock) {
    // All four views are seen through the very same round window.
    float x = p.x;
    float y = p.y;
    vec3 warm = mix(enamel.rgb,vec3(.23,.65,.76),movement.z*.83);
    vec3 pale = ivory.rgb;
    float radius = length(p);
    vec3 sky = mix(vec3(0.09,0.085,0.22), warm*.69, smoothstep(-.82,.48,y));
    sky += pale * .43 * band(y-.31,.50);
    float silk = sin(x*3.4+.33*clock)+.55*sin(x*8.2+.39*clock);
    sky += warm * (.14*band(y+.38+silk*.094,.104)+.12*band(y+.13+silk*.055,.059));
    sky += pale * fleck(p*5.0,clock)*.67;
    float h = .14 + .03*cos(.7*clock);
    vec2 sun = p+vec2(.1*sin(.39*clock), h);
    float r = length(sun);
    float turn = atan(sun.y, sun.x+.0001);
    float w = .48+.02*sin(clock)+.04*dynamics.x;
    float rays = .27*movement.z*(1.0+.45*sin(10.0*turn-2.0*beats.z+5.0*r));
    float corona = .12*movement.w*(1.0+.32*sin(21.0*turn-1.7*clock-7.0*r));
    sky += pale * (rays+corona) * band(r-w,.33);
    sky += pale*.38*band(r-w,.17);
    sky = mix(sky,pale*1.06,1.0-smoothstep(w-.022,w+.005,r));
    float moon = 1.0 - smoothstep(.433,.455,length(sun-vec2(.17,-.08)));
    float eclipse = 1.0 - smoothstep(w-.088,w-.066,r);
    sky = mix(sky,vec3(.095,.072,.17),moon*movement.y+eclipse*movement.w);
    float ridge = .27+.13*sin(4.5*x+.24) + .035*sin(21.0*x-.8)+.016*sin(58.0*x);
    sky = mix(sky, mix(warm*.56,vec3(.22,.18,.32),.68),smoothstep(ridge,ridge+.024,y));
    float close = .42+.07*sin(7.6*x-.37)+.055*sin(16.0*x+1.4)+.018*cos(35.0*x);
    sky = mix(sky, vec3(.15,.10,.22)+warm*.10, smoothstep(close,close+.02,y));
    // Sun on the water. The reflected width changes independently.
    if(y > .51) {
        float offset = .055*sin(53.0*y+clock)+.056*sin(138.0*y+2.1*clock);
        float shine = band(sun.x+offset,.41-.20*y)*(.4+.45*sin(81.0*y+2.6*clock));
        sky = vec3(.12,.12,.22) + warm*.19 + pale*.65*shine;
    }
    float closing = smoothstep(.0,1.0,finish.x);
    float k = sin(8.0*turn + 1.8*closing + 1.8*r);
    float shutter = smoothstep(1.18-closing*1.61,1.20-closing*1.61,radius+.088*k);
    vec3 leaf = vec3(.101,.102,.179) + warm*.055 + vec3(.025,.018,.046)*k;
    sky=mix(sky,leaf,shutter*(1.0-finish.y));
    return sky*(1.0-.52*smoothstep(.72,1.0,radius));
}
void fragment() {
    vec2 dims = vec2(1672.0,941.0);
    vec2 p = UV * dims;
    float clock = beats.x;
    float d = abs(p.x-836.0);
    float l = p.x<836.0 ? 1.0 : -1.0;
    float x = 836.0 - d;
    float y = p.y;
    float curtain = finish.x*(1.0-finish.y);
    float pulse = tick(beats.y-.16);
    float window = 0.0;
    float fold = 0.0;
    float flag = 0.0;
    if (abs(x-149.0)<56.0 && y>184.0 && y<474.0) {
        float top = 185.0+.58*abs(x-149.0)+.014*(x-149.0)*(x-149.0);
        window = smoothstep(top,top+3.0,y)*band(max(abs(x-149.0)-52.0,0.0),4.0);
    }
    // Displace only the two hanging cloths. Fix all attachment points.
    if(abs(x-325.0)<65.0 && y>158.0 && y<394.0) {
        float free = smoothstep(162.0,375.0,y);
        float cover = band(max(0.0,abs(x-325.0)-45.0),18.0)*band(max(0.0,y-366.0),27.0);
        float wave = y*.040 - clock*2.26 + .48*l + x*.038;
        fold = sin(wave)+.32*sin(.77*wave-.83*clock);
        p.x += l * cover*free*(5.4*fold+1.7*sin(2.5*clock+x*.044));
        p.y += cover*free*(3.45*sin(wave+.35)+.045*(x-325.0)*fold);
        flag = step(abs(p.x-836.0)-509.0,42.0)*step(467.0,abs(p.x-836.0))*step(p.y,309.0+abs(abs(p.x-836.0)-509.0)*.71);
    }
    vec3 albedo = texture(TEXTURE,p/dims).rgb;
    vec3 pale = ivory.rgb;
    vec3 light = enamel.rgb;
    float side = smoothstep(270.0,795.0,d);
    // Wash and contrast. The actor silhouettes stay on quiet, dark masonry.
    vec3 col = albedo*vec3(.67,.63,.84);
    col *= 1.0-.20*side;
    col += vec3(.022,.013,.054);
    col = mix(col, col*vec3(.7,1.05,1.28), movement.y);
    col = mix(col, col*vec3(.66,1.12,1.04), movement.z);
    col = mix(col, col*vec3(1.11,.69,.94), movement.w);
    col += flag*(.08*fold+.13)*light;
    if(window>.001) {
        vec3 pane = albedo*vec3(.92,.77,1.0);
        float sky = 1.0-smoothstep(330.0,420.0,y);
        pane = mix(pane, albedo*vec3(.47,.69,1.0),movement.y);
        pane = mix(pane, albedo*vec3(.76,1.15,.81),movement.z);
        pane = mix(pane, albedo*vec3(.96,.41,.45),movement.w);
        float cloud = band(y-274.0+8.0*sin(.028*x+clock*.24),5.8);
        pane += sky*(pale*.17*cloud + .69*fleck(p/16.0,clock));
        col=mix(col,pane,window);
    }
    col += pale*glow(vec2((x-150.0)/81.0,(y-320.0)/134.0))*.118;
    // A pair of moving inner beams. Narrow at the lens, very soft at the floor.
    float far_lamp = sin(clock*.51+.4*l);
    float aim = .48+far_lamp*.27-.12*dynamics.z+.25*dynamics.w;
    float height = max(0.0,y-126.0);
    float cone = (x-473.0-aim*height)/(24.0+height*.298);
    float taper = smoothstep(123.0,134.0,y)*(1.0-smoothstep(132.0,629.0,y));
    float shaft = taper*band(cone,.98)*(.22+.13*band(cone-.21,.36));
    float haze = glow(vec2((x-474.0)/46.0,(y-126.0)/23.0));
    float sash = glow(vec2((x-244.0)/62.0,(y-69.0)/42.0));
    float front = (x-240.0-.2*height)/(34.0+height*.27);
    float accent = (shaft+haze*.74+sash*.51+.097*band(front,1.0)*taper);
    float breathing = .72+.07*sin(clock*.95)+.08*pulse+.13*dynamics.x;
    col += mix(pale,light,.20)*accent*breathing;
    // The sconces behind the pipe mouths and the pool under the arch.
    float surround = glow(vec2((d-174.0)/84.0,(y-437.0)/87.0));
    col += light * surround*(.11+.035*pulse+.13*dynamics.x);
    float venue = glow(vec2(d/282.0,(y-486.0)/52.0));
    col += mix(light,pale,.44)*venue*(.29+.073*pulse+.11*dynamics.x);
    float wick = band(y-489.0-max(0.0,398.0-x)*.031,11.0)*(1.0-smoothstep(475.0,506.0,x));
    col += wick * (light*.25+pale*.32)*(.69+.17*sin(2.2*clock+x*.022)+.10*pulse);
    // Floor: light bounces use the existing foreshortened tiles and inlays.
    if(y>534.0) {
        float z = y-534.0;
        float gap = d+1.1*z;
        float streak = band(d,112.0+z*.45)*band(z,181.0);
        float scatter = .46+.10*sin(.114*y+.002*x)+.084*cos(.46*y+.008*x+clock*.72)+.10*sin(.029*d+.24*y+clock*.51);
        col += mix(light,pale,.41)*streak*scatter*(.39+.17*dynamics.x);
        col += light * band(d-212.0,93.0)*band(z,115.0)*.13;
        vec2 hall = vec2((p.x-836.0)/774.0,(y-668.0)/136.0);
        float hall_r = length(hall);
        float angle = atan(hall.y,hall.x+.0001);
        float shine = .52+.38*cos(angle*4.0+beats.z*4.2);
        col += mix(light,pale,.38)*band(hall_r-1.0,.048)*shine*.45;
        vec2 disk = vec2((p.x-836.0)/186.0,(y-627.0)/33.5);
        float disk_r = length(disk);
        float dial = atan(disk.y,disk.x+.0001);
        float orbit = .24+.72*tick(dial*.31831-beats.z*.50);
        col += pale*orbit*band(disk_r-1.0,.079)*(.57+beats.w*.31);
        col += light * band(disk_r-1.01,.255)*.135;
        col += light * band(disk_r-1.22,.051)*orbit*.39;
        float sigil = smoothstep(.426,.59,albedo.r)*band(max(d-94.0,0.0),28.0)*band(y-627.0,42.0);
        col += pale*sigil*(.48+.37*tick(beats.y+d*.008));
        float front_t = finish.z;
        float path = (p.x-836.0)*finish.w+412.0+0.16*(y-622.0);
        float mark = band(path-front_t*1350.0,135.0)*band(y-627.0,116.0);
        col += mix(light,pale,.40)*mark*(1.0-smoothstep(.42,.76,front_t))*.23;
        float swell = 1.0-dynamics.w;
        col += pale*band(disk_r-.55-3.7*swell,.103)*dynamics.w*.35;
        col *= 1.0-.43*smoothstep(676.0,890.0,y);
    }
    vec2 centre = (p-vec2(836.0,411.0))/70.0;
    float cr = length(centre);
    if(cr<1.03) {col=mix(col,horizon(centre,clock),1.0-smoothstep(1.0,1.03,cr));}
    col *= 1.0-.37*curtain;
    col += pale*(.57*shaft+.10)*fleck((p+vec2(5.0*sin(y*.019+clock),clock*9.0))/31.0,clock)
        *(1.0-smoothstep(460.0,590.0,y));
    // Perimeter falloff only, leaving the hand and combat UI to the client.
    col *= 1.0-.23*smoothstep(.66,1.03,length((UV-.5)*1.65));
    COLOR = vec4(clamp(col,vec3(0.0),vec3(1.0)),1.0);
}

