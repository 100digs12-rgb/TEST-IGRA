"""Brass ring, torn rosewood and clipped crystal for the press."""
from math import sin,cos,pi

def shards(Cut):
    # A slash of bare wood inside stained red-brown varnish. The grain
    # follows the axis, individual broken fibres turn away at the ends.
    a=Cut()
    shape=[(-.153,-.026),(-.097,-.069),(.011,-.081),(.085,-.073),
           (.16,-.024),(.147,.044),(.058,.093),(-.103,.081)]
    lower=(.19,.06,.0,.14,.21,.23,.09,.19)
    upper=(.95,.86,.776,.84,1,.62,.75,.73)
    rods=[]
    for row in (0,1,2,3):
        q=[]
        for i,(x,y) in enumerate(shape):
            t=(lower[i],.281,.588,upper[i])[row]
            d=1 if row in (1,2) else .7
            q.append(a.point(x*d+t*.04,y*d-.07*t,t))
        rods.append(q)
    bright='e4a95747'
    a.shell(rods,[['7e362606','b2663421','ce874333','79332709','bf81422a','81462817','451b1710','6139211b'],
                  ['52212c01','ab573423','7835250b','bd713437','7f302304','55232b04','43162002','6b2b1d0f'],
                  ['a74c2623',bright,'b0662f22','c8824938','93371f0f','8148231a','bd60292c','85342417']])
    for edge,k in [(rods[0],.088),(rods[-1],.776)]:
        cap=a.point(.034,-.01-k*.079,k)
        for i in range(len(edge)):
            a.face([edge[i-1],edge[i],cap],['f5c67554','d692442b','ae542e16'][i%3])
    splinter=a.model('Splint')

    # Cross section of the gold trim wraps the black recessed band. Ends
    # are ragged at the fracture so adjacent segments do not form boxes.
    a=Cut()
    rings=[]
    for j in range(7):
        row=[]
        for i,(r,y) in enumerate(((.56,-.11),(.73,-.11),(.778,-.074),(.77,-.03),
                (.726,0),(.769,.037),(.769,.088),(.71,.127),(.57,.118),(.55,.081))):
            q=(j/6-.5)*1.51+.067*sin(i*8+j)*(j==0 or j==6)
            row.append(a.point(r*cos(q)-.687,y,.5+r*sin(q)))
        rings.append(row)
    for i,c in enumerate(('faac3699','fff8b6ee','c0752590','59253303','84512318','a7642f38',
                          'ffdc68b1','be662065','ebab5176','6b322028')):
        for j in range(6):
            k=(i+1)%10
            a.face((rings[j][i],rings[j][k],rings[j+1][k],rings[j+1][i]),c)
    for q in (rings[0],rings[-1]):a.face(q,'edcb7571')
    clasp=a.model('Clasp')

    # Neutral facets recoloured to the actual rarity by the run-time effect.
    a=Cut()
    rows=[]
    for j,pts in enumerate((((-.04,.04,.011),(.19,-.04,.2),(.155,.12,.19),(.018,.19,.082),(-.094,.13,.06)),
            ((-.337,-.07,.445),(.073,-.247,.41),(.326,-.053,.52),(.153,.224,.568),(-.362,.196,.38)),
            ((-.271,.099,.636),(-.114,-.106,.868),(.104,-.055,1),(.145,.065,.933),(-.123,.163,.761)))):
        rows.append([a.point(*p) for p in pts])
    a.shell(rows,[['b4b4b4b6','43434343','858585b2','45454556','fefefef4'],
                  ['afafafac','fcfcfcfa','60606064','c2c2c2c1','78787879']])
    a.face(rows[0][::-1],'64646463')
    a.face(rows[-1],'fefefefb')
    return [splinter,clasp,a.model('Facet')]
