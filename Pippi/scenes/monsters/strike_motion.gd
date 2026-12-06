extends RefCounted

# Animation only. u=0 starts the wind-up, u=1 is the game's contact
# callback, u=2 is the end of recovery. Never advance the combat clock here.
# The incoming tangent stays non-zero right up to contact. Smoothstep is
# appropriate for coming to rest, e.g. the end of a wind-up, but brakes a hit.
static func drive(u:float,start:float,power:float)->float:
    var t:=clampf((u-start)/(1.0-start),0.0,1.0)
    return pow(t,power)

# Start to come off the target briskly after a short local compression.
# Use a short toe on the curve so the hand never teleports away from contact.
static func release(u:float,hold:=.08,end:=.96)->float:
    var t:=clampf((u-1.0-hold)/(end-hold),0,1)
    var v:=t*(1.0-.48*(1.0-smoothstep(0,.17,t)))
    return 1.0-(1.0-v)*(1.0-v)*(1.0-v)

# A body returning across the room needs more braking room than a finger.
static func rush(u:float,start:float)->float:
    # Short explosive travel followed by a small compression on contact.
    var t:=clampf((u-start)/(1.0-start),0,1)
    return t*t*(1.85-.85*t)

static func retreat(u:float)->float:
    var t:=clampf((u-1.075)/.925,0,1)
    return smoothstep(0,1,t+.34*t*(1-t))

static func strike(u:float,start:=.48,power:=2.4,hold:=.08,end:=.96)->float:
    if u<=1.0:return drive(u,start,power)
    return 1.0-release(u,hold,end)

static func wind(u:float,ready:=.52,start:=.67)->float:
    return smoothstep(0,ready,u)*(1.0-drive(u,start,1.5))

# Compression and secondary motion peak just AFTER a collision. Negative
# values are the small elastic overshoot as the weight comes back to rest.
static func settle(u:float)->float:
    return smoothstep(.96,1.095,u)*(1.0-smoothstep(1.095,1.42,u))-.23*smoothstep(1.23,1.46,u)*(1.0-smoothstep(1.46,1.87,u))

# Long traversals need more visible positions than a short limb swing.
# Take off under acceleration and keep speed through the last frame.
static func flight(u:float,start:float,weight:=.75)->float:
    var t:=clampf((u-start)/(1.0-start),0,1)
    return t*t*(1.0+weight*(1.0-t)*.45)
