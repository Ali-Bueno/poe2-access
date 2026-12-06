"""Item4: campaign rooms with a place word the mod does not speak (port of RoomNaming.Key, approximate).
Usage: py -I rooms_new.py <dir with metadata_terrain_*.arm> <out json>"""
import sys, os, re, json, glob, collections
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'rooms'))
import arm
words=lambda s:[w.lower() for w in re.findall(r'[A-Z]?[a-z]+|[A-Z]+(?![a-z])|\d+',s)]
ROLE={'entrance','exit','end','mid','st','cnr','cc','cv','sink','source','join','overlay','mission','rare','checkpoint','special','injector'}
VAR=re.compile(r'^(?:\d+|v\d+|lvl\d*|[a-z])$')
key=lambda l:' '.join(w for w in words(l) if not VAR.match(w) and w not in ROLE)
SPOKEN={"chapel","study","wine cellar","throne room","tortureroom","torture room","top level hole","level hole","boss entry","boss","map boss","town","bridge","bridge straight","bridge long","footbridge","arena","merchant","tunnels","outer tunnels","clearing","crossing","intersection","boat","lake","river","stream","dam","shrine","courtyard","foyer","hamlet","campsite","encampment","pit","vault","treasure","forge","library","beach","graves","churchruin","secret chamber","chamber","prison gate","hallway","passage","square","tomb","mausoleum","hunting grounds","alley","graveyard","lair","airlock","armoury","garrison","smithy","commander","thaumaturge","corruption","golemworks","generator","alchemylab","fleshsurgeon","synthfleshlab","viperspymaster","viperspymaster defeated","sacrificechamber","transcendentbarracks","viperlegionbarracks","mud","ritual","stone","settlement","landmark well","tree root","runestones","mausoleum wall","sinkhole","oasis","bossman"}
PIECE=re.compile(r"^(?:cnr(?:large)?|corner|(?:cc|cv|cr|st)(?:[cmsvwrt]{2}|large|end)?|str|tri|ledges?\w*|straight|sides?|edges?|mid|end|diag\w*|\w*fill\w*|overlays?\w*|tileoverlay|quad|cross|border\w*|open|walls?|thinwalls?|thickwalls?|insidewall|unwalkable\w*|injectors?|buffer|wildcard|void|flip\w*|curve|bend|jut|concave|convex|cliff\w*|ridge|connect\w*|transition|combo|nocrop|random\w*)$")
TABLE="tree of souls|soultree|shrines?|gallows|gibbets?|witch hut|witchhut|huts?|longhut|highhut|dwellings?|crypts?|tombs?|gravestones?|graves|graverows|fencedgraves|smallgraves|towers?|altars?|idols?|statues?|bigstatue|wells?|fountains?|caravan|carts?|largecarts?|smallcarts?|wagons?|shipwrecks?|ship|kalguurship|piers?|workshop|offices?|storage|basement|greenhouse|bedroom|hideouts?|pools|village|tents?|blacksmith|smithy|logpiles?|bonfires?|campfires?|treasure"
TABLE=re.compile(r'\b(?:%s)\b'%TABLE)
NAMEW={"bridge","arena","courtyard","passage","town","ritual","clearing","library","forge","smithy","garrison","armoury","lair","vault","chamber","hallway","graveyard","mausoleum","square","alley","foyer","hamlet","dam","oasis","sinkhole","merchant"}
GEN={"landmark","feature","features","encounter","encounters","lore","unique","quest","special"}
TELL=re.compile(r'statue|altar|fountain|well|campfire|bonfire|gallows|cart|tent|stall|anvil|totem|tower|tomb|throne|cannon|bell|waterwheel|noticeboard|forge',re.I)
ENT=re.compile(r'"(Metadata/(?:Chests|NPC|MiscellaneousObjects/(?!Doodad)|Terrain/[^"]*/Objects|QuestObjects|Shrines|Effects/[^"]*Transition)[^"]*)"')
def speak(path,label,rest):
    k=key(label)
    if k in SPOKEN: return k
    st=words(path); 
    if any(PIECE.match(w) for w in st): return None
    w=' '.join(st+words(label))
    m=TABLE.search(w)
    if m: return m.group(0)
    for x in st:
        if x in NAMEW: return x
    if all(x in GEN or (len(x)==1 and x!='x') or x[0].isdigit() for x in st):
        txt='\n'.join(rest)
        if re.search(r'Shrine',txt): return 'shrine'
        # props: only doodad lines count in the real code; approximate on object paths
        if TELL.search(txt): return 'with-prop(approx)'
    return None
def grp(f):
    for n in '123':
        if 'interlude_part'+n in f: return 'P'+n
    m=re.match(r'gallows_act(\d)',f); return 'Act'+m.group(1) if m else None
PL=re.compile(r'ruin|gate|campsite|camp|settlement|landmark|outpost|temple|fort|hideout|market|bazaar|statue|shrine|altar|tomb|crypt|tower|village|well|bonfire|graveyard|grave')
res=[]
for p in sorted(glob.glob(sys.argv[1]+'/*.arm')):
    f=os.path.basename(p)[len('metadata_terrain_'):-4]; g=grp(f)
    if not g: continue
    try: r=arm.parse(p)
    except Exception: continue
    name=f.split('_rooms_')[-1] if '_rooms_' in f else f
    s=speak(f.split('_rooms_')[-1] if '_rooms_' in f else f, r['label'], r['rest'])
    ws=set(words(name)+words(r['label']))
    place=[x for x in ws if PL.fullmatch(x) or PL.fullmatch(x.rstrip('s'))]
    ents=[m.group(1) for l in r['rest'] for m in [ENT.search(l)] if m and 'Monsters' not in m.group(1)]
    cells=sum(1 for row in r['grid'] for e in row if e[0]=='k')
    k1=sum(1 for row in r['grid'] for e in row if e[0]=='k' and e[1][0]*e[1][1]==1 and (any(e[1][2:6]) or e[1][22]))
    res.append(dict(g=g,f=f,room=name,label=r['label'],spoken=s,place=place,cells=cells,k1=k1,ents=len(ents),w=r['W'],h=r['H']))
json.dump(res,open(sys.argv[2],'w'),indent=0)
c=collections.defaultdict(collections.Counter)
for x in res:
    if x['place'] and not PIECE.match(x['room']) and not any(PIECE.match(w) for w in words(x['room'])):
        k='spoken' if x['spoken'] else 'NEW'
        pl= x['k1']>=40 or x['ents']>=2
        c[x['g']][(k,'placeable' if pl else 'no')]+=1
for g in sorted(c): print(g,dict(c[g]))
