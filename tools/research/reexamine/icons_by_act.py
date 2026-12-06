"""Item4: labelled campaign MinimapIcons per act group, minus the ones a title card already names.
Usage: py -I icons_by_act.py <scratch dir with out/item4-icon-groups.json and out/titlecards.tsv>"""
import json,re,sys,csv,collections
S=sys.argv[1]
o=json.load(open(S+'/out/item4-icon-groups.json'))
SERVICE=re.compile(r'^(Incursion|AtlasAnomaly|Expedition|Delirium|AbyssWell|GenesisTree|CorruptedPrecursor|Recombinator|CraftingBench|MapDevice|StashPlayer|Waypoint|Checkpoint|BossCheckpoint|HealingWell|Maraketh|UltimatumVaal|TreasureVaultHammer|UltimatumRewardChest|LavaChannel|GateMechanism|TitanRune|RegalBell|ExaltedBell|TombEncounter)')
BOSS={1:'Miller Crone MudBurrower Husband Wife Crowbell Executioner Gargoyle Count CarnivorousPlant GrimTangleBoss GraveyardBoss'.split(),
 2:'Rathbreaker Balbala PerennialHuman Kabala BeetleBoss ForsakenSon Mastodon Titan TorGul Rudja PerennialCorrupted'.split(),
 3:'RootdredgeBoss SilverbackBlackfistBoss XyclucianBoss BlackjawBoss ZicoatlBoss IgnagdukBoss GoldcrushBoss QueenOfFilthBoss KaazuliBoss ViperNapuatziBoss DoryaniBoss'.split(),
 4:'IsleOfKinBoss VolcanicWarrensBoss SolitaryConfinementBoss G4_2_2_Boss G4_7_Nest G4_10_Boss'.split()}
infer={b+'Active':a for a,l in BOSS.items() for b in l}
norm=lambda s:re.sub(r"[^a-z0-9]","",s.lower().replace('the ','',1) if s.lower().startswith('the ') else s.lower())
titles={norm(r['en']) for r in csv.DictReader(open(S+'/out/titlecards.tsv',encoding='utf-8'),delimiter='\t')}
res=collections.defaultdict(list)
for id,v in o.items():
    if id.endswith('Inactive') or SERVICE.match(id): continue
    g=None
    for k in v['groups']:
        g=k;break
    how='terrain-file'
    if id in infer: g='act%d'%infer[id]; how='boss-id inferred'
    elif g is None:
        m=re.match(r'(G\d|P\d)',id)
        if m: g={'G4':'act4','P2':'P2'}.get(m.group(1)); how='id-prefix'
        elif id.startswith('Act4'): g='act4'; how='id-prefix'
    if g is None: how='unplaced'; g='?'
    res[g].append((v['row'],id,v['en'],v['es'],how,norm(v['en']) in titles))
for g in sorted(res):
    L=res[g]; print(g,len(L),'in title cards:',sum(x[5] for x in L),'NEW:',sum(1 for x in L if not x[5]))
json.dump(res,open(S+'/out/item4-icons-by-act.json','w'),ensure_ascii=False,indent=0)
