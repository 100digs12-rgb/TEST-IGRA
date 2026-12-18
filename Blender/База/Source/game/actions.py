"""Shared positions for world state, rendering and clip baking."""
from game.data import *
from math import sin,pi,cos

def served(index):
    i=index%3
    r=index//3
    # Each portion has a separate spot on the countertop, front to back.
    return (L['soup_x'][i],L['bowl_rows_y'][r],1.022)

def moving(t,points):
    for (a,start),(b,end) in zip(points,points[1:]):
        if t<=b:return between(start,end,phase(t,a,b))
    return points[-1][1]

def chef_service(t,i,stock=2,slot=None):
    """Chef-local X points down the counter, positive Y toward the service aisle."""
    x=L['soup_x'][i]+.30
    r=L['radii'][i]
    start=(x,L['bowl_rows_y'][-1]-1.19,1.022+stock*r*.724)
    a,b,c=served(i if slot is None else slot)
    finish=(a+.30,b-1.19,c)
    attach=phase(t,.16,.778)*(1-phase(t,3.0,3.51))
    pot=(-1.693,-.981,1.084)
    # Pass a portion with a short, level toss, without moving the hips through the counter.
    # The hand follows through, the dish follows a free arc to the selected serving pad.
    reach=min(.959,-finish[1])
    launch=(x,-reach,1.428)
    up=(finish[2]-launch[2])/.302+4.905*.302
    dy=(finish[1]-launch[1])/.302
    bowl=moving(t,[(0,start),(.784,start),(1.05,(x,-.801,1.47)),(1.69,(-1.693,-.855,1.479)),(1.978,pot),(2.195,pot),(2.372,(-1.693,-.855,1.482)),(2.84,(x,-.758,1.476)),(3.,launch)])
    if 2.84<t<3.:
        u=(t-2.84)/.16
        h=.16*u*u*(u-1)
        bowl=(x,bowl[1]+h*dy,bowl[2]+h*up)
    if t>=3.:
        d=min(t-3.,.302)
        bowl=(x,launch[1]+dy*d,launch[2]+d*(up-4.905*d))
    body=moving(t,[(0,(0,-.084,0)),(.636,(x,-.104,0)),(1.05,(x,-.104,0)),(1.69,(-1.693,-.121,0)),(2.372,(-1.693,-.121,0)),(2.84,(x,-.102,0)),(3.31,(x,-.102,0)),(3.72,(0,-.084,0))])
    lean=.208*phase(t,.2,.643)*(1-phase(t,.82,1.07))+.346*phase(t,1.62,1.94)*(1-phase(t,2.126,2.4))+.261*phase(t,2.76,3.)*(1-phase(t,3.21,3.58))
    return body,bowl,attach,lean

def bowl_grip(index,side):
    r=L['radii'][index]
    return side*(r+.034),.044,.076+.288*r

def lever_position(zone,t):
    x,z,l,plate,top=L['press'][zone]
    ratio=cap(t/T[zone])
    if zone=='Large':ratio=ratio**1.57
    angle=-1.24*phase(ratio,0,1)
    return (x,-.159+l*sin(angle),z+l*cos(angle)),angle

def forge_hit(t):
    return sum(1 for moment in EVENTS['hit'] if moment<=t+1e-8)
