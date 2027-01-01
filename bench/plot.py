exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
import itertools
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
os.makedirs('/b/nfoout/aktiv',exist_ok=True)
n='Dabei. Oil. Latex. (2022)'
# Ort x Aenderung: m = schreibbar, ro = schreibgeschuetzt mit Ausgangsordner
A=('anders','leer','weg','movie.nfo','zwei Versionen','gesperrt','original trotz Kopie')
V={'scan':'MetadataRefreshMode=Default&ImageRefreshMode=Default&ReplaceAllMetadata=false','fehlende':'MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=false','alle':'MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=true'}
K=[(o,a,v) for o in ('m','ro') for a in A for v in V if not (o=='m' and a=='original trotz Kopie')]
key=lambda k: '-'.join(k).replace(' ','_')
base={'m':'/b/pl','ro':'/b/ro/pl'}
def src(k): d=f'{base[k[0]]}/{key(k)}/{n}'; return d+('/movie.nfo' if k[1]=='movie.nfo' else f'/{n}'+(' - b' if k[1]=='zwei Versionen' else '')+'.nfo')
def out(k): return src(k).replace('/b/ro','/b/nfoout/aktiv/ro') if k[0]=='ro' else src(k)
def act(k): return out(k) if os.path.exists(out(k)) else src(k)
ID='  <theporndbid>movies/oil-1-Dabei</theporndbid>\n'
def w(p,plot,lock=False): open(p,'w').write('<movie>\n  <title>Titel</title>\n'+('' if plot is None else f'  <plot>{plot}</plot>\n')+('  <lockdata>true</lockdata>\n' if lock else '')+ID+'</movie>\n'); z=time.time()+2; os.utime(p,(z,z))
for k in K:
    d=os.path.dirname(src(k)); os.makedirs(d)
    if k[1]=='zwei Versionen':
        for s in (' - a',' - b'): shutil.copy('/b/v.mkv',f'{d}/{n}{s}.mkv'); w(f'{d}/{n}{s}.nfo','ALT')
    else: shutil.copy('/b/v.mkv',f'{d}/{n}.mkv'); w(src(k),'ALT',k[1]=='gesperrt')
c('POST','/Library/VirtualFolders?name=pl&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'PathInfos':[{'Path':'/m/pl'},{'Path':'/ro/pl'}],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':[],'ImageFetcherOrder':[]}]}})
scan(); time.sleep(20)
def items():
    r={}
    for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,Overview,MediaSources')['Items']: r[i['Path'].split('/')[3]]=i
    return r
I=items(); pl=lambda p: re.findall('<plot[^/]*(?:/>|>[^<]*)',open(p).read()) if os.path.exists(p) else None
for k in K: print('PL vorher |',key(k),'|',(I.get(key(k)) or {}).get('Overview'),'| aktiv',pl(act(k)),'Kopie' if k[0]=='ro' and os.path.exists(out(k)) else '',flush=True)
for k in K:
    p=src(k) if k[1]=='original trotz Kopie' else act(k); t=open(p).read()
    neu={'leer':'<plot></plot>','weg':''}.get(k[1],'<plot>NEU</plot>')
    open(p,'w').write(re.sub('<plot>[^<]*</plot>',neu,t)); z=time.time()+5; os.utime(p,(z,z))
for k in K: c('POST',f"/Items/{I[key(k)]['Id']}/Refresh?{V[k[2]]}")
time.sleep(30); I=items()
for k in K: print('PL nachher |',key(k),'|',I[key(k)].get('Overview'),'| aktiv',pl(act(k)),'| Original',pl(src(k)),flush=True)
print('PL fertig')
