exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
os.makedirs('/b/nfoout/aktiv',exist_ok=True); O='/b/nfoout/aktiv'
V={'scan':'MetadataRefreshMode=Default&ImageRefreshMode=Default&ReplaceAllMetadata=false','fehlende':'MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=false','alle':'MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=true'}
# L: mit/ohne Staffelordner, je Variante eine Serie
K=[(l,v) for l in ('ordner','flach') for v in V]; X=dict(zip(K,(('Breaking Bad',1396),('Game of Thrones',1399),('Friends',1668),('The Office',2316),('The Sopranos',1398),('The Wire',1438))))
D=lambda k:f'/b/ro/se/{k[0]}-{k[1]}/{X[k][0]}'
def files(k): d=D(k); s=d+('/Season 01' if k[0]=='ordner' else ''); return {'serie':d+'/tvshow.nfo',**({'staffel':s+'/season.nfo'} if k[0]=='ordner' else {}),**{f'folge{e}':f'{s}/{X[k][0]} S01E0{e}.nfo' for e in (1,2,3)}}
def body(k,t,plot):
    r,x={'serie':('tvshow','  <tmdbid>'+str(X[k][1])+'</tmdbid>\n'),'staffel':('season','  <seasonnumber>1</seasonnumber>\n')}.get(t,('episodedetails',f'  <season>1</season>\n  <episode>{t[-1]}</episode>\n'))
    return f'<{r}>\n  <title>{X[k][0] if t=="serie" else "NFO "+t}</title>\n  <plot>{plot}</plot>\n{x}</{r}>\n'
for k in K:
    for t,p in files(k).items():
        os.makedirs(os.path.dirname(p),exist_ok=True); open(p,'w').write(body(k,t,'ALT'))
        if 'folge' in t: shutil.copy('/b/v.mkv',p[:-3]+'mkv')
F=['TheMovieDb']
def lib(n,p,F,saver): c('POST',f'/Library/VirtualFolders?name={n}&collectionType=tvshows&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':saver,'MetadataSavers':['Nfo'] if saver else [],'PreferredMetadataLanguage':'de','PathInfos':[{'Path':x} for x in p],'TypeOptions':[{'Type':y,'MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':[],'ImageFetcherOrder':[]} for y in ('Series','Season','Episode')]}})
lib('se',[f'/ro/se/{a}-{b}' for a,b in K],F,True); scan(); time.sleep(45)
def zurueck():
    z=0
    for d,_,fs in os.walk(O+'/ro'):
        for f in fs: p=os.path.join(d,f); z+=1; shutil.copy2(p,p.replace(O+'/','/b/',1)); os.remove(p)
    print('SE verschoben',z,flush=True)
zurueck(); scan(); time.sleep(20); zurueck()
pl=lambda p: re.findall('<plot[^>]*>[^<]{0,25}',open(p).read()) if os.path.exists(p) else None
def show(w):
    r={}
    for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Series,Season,Episode&Fields=Path')['Items']:
        x=c('GET',f"/Users/{U}/Items/{i['Id']}"); sn=x['Name'] if i['Type']=='Series' else x.get('SeriesName')
        k=next((k for k in K if X[k][0]==sn),None)
        if k and (i['Type']!='Season' or x.get('IndexNumber')==1): r.setdefault(k,{})[{'Series':'serie','Season':'staffel'}.get(i['Type'],'folge'+str(x.get('IndexNumber')))]=f"{x['Name'][:16]}:{(x.get('Overview') or '-')[:12]}:L{len(x.get('People',[]))}:ID{len(x['ProviderIds'])}"
    for k in K: print('SE',w,'|','-'.join(k),'|',{t:r.get(k,{}).get(t) for t in ('serie','staffel','folge1','folge2','folge3')},flush=True)
def aendern(f):
    for k in K:
        for t,p in files(k).items(): s=open(p).read(); n=f(t,s); open(p,'w').write(n)
def refresh():
    S=[i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Series&Fields=Path')['Items'] if '/se/' in i['Path']]
    print('SE Serien',len(S))
    for i in S: c('POST',f"/Items/{i['Id']}/Refresh?Recursive=true&{V[i['Path'].split('/')[3].split('-')[1]]}")
    time.sleep(40)
def kopien(w):
    print('SE Kopien',w,{p.replace(O+'/ro/se/',''):pl(p) for d,_,fs in os.walk(O+'/ro') for p in [os.path.join(d,f) for f in fs]},flush=True)
# serie, staffel, folge1: Text; folge2: leer; folge3: Eintrag weg
aendern(lambda t,s: re.sub('<plot>[^<]*','<plot>',s) if t=='folge2' else re.sub(r'\n *<plot>[^<]*</plot>','',s) if t=='folge3' else re.sub('<plot>[^<]*','<plot>NEU',s)); refresh(); show('geaendert'); kopien('geaendert'); zurueck()
aendern(lambda t,s: re.sub('<plot>[^<]*','<plot>',s)); refresh(); show('alles leer'); kopien('alles leer'); zurueck()
aendern(lambda t,s: re.sub(r'\n *<(actor)>.*?</\1>','',re.sub(r'\n *<(imdbid|imdb_id|tmdbid|tvdbid|tvrageid|genre|studio|uniqueid|id|premiered|releasedate)\b[^>]*>[^<]*</\1>','',s),flags=re.S)); refresh(); show('IDs weg'); kopien('IDs weg')
BN='Boah, Bahn! Wir sitzen alle im selben Zug.'
SB=f'/b/teile/{BN} (2025) {{imdb-tt36956506}}'; os.makedirs(SB); ST=f'/b/teile/Serie mit Staffel (2001)/Season 01'; os.makedirs(ST)
for e in (3,4):
    for t in ((' part1',' part2') if e==4 else ('',)): shutil.copy('/b/v.mkv',f'{SB}/{BN} - S01E0{e} - Fanpost für Lukas{t}.mkv')
open(f'{SB}/{BN} - S01E04 - Fanpost für Lukas part1.nfo','w').write('<episodedetails>\n  <title>Fanpost NFO</title>\n  <season>1</season>\n  <episode>4</episode>\n  <plot>Text aus part1.nfo</plot>\n</episodedetails>\n')
for t in (' part1',' part2',' part3'): shutil.copy('/b/v.mkv',f'{ST}/Serie mit Staffel S01E01{t}.mkv')
shutil.copy('/b/v.mkv',f'{ST}/Serie mit Staffel S01E02.mkv')
c('POST','/Library/VirtualFolders?name=teile&collectionType=tvshows&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':False,'MetadataSavers':[],'PathInfos':[{'Path':'/m/teile'}],'TypeOptions':[{'Type':y,'MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[],'ImageFetcherOrder':[]} for y in ('Series','Season','Episode')]}})
scan(); time.sleep(12)
for i in sorted(c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Episode&Fields=Path,Overview,MediaSources,RunTimeTicks')['Items'],key=lambda i:i['Path']):
    if '/teile/' not in i['Path']: continue
    x=c('GET',f"/Users/{U}/Items/{i['Id']}"); q=c('GET',f"/Videos/{i['Id']}/AdditionalParts?userId={U}")
    print('SE Teile |',os.path.basename(i['Path']),'|',i['Name'],'S',i.get('ParentIndexNumber'),'E',i.get('IndexNumber'),'|',i.get('Overview'),'| PartCount',x.get('PartCount'),'Versionen',len(x.get('MediaSources',[])),'| weitere',[(y['Name'],(y.get('RunTimeTicks')or 0)//10**7) for y in q['Items']],'Laufzeit',(x.get('RunTimeTicks')or 0)//10**7,x.get('CumulativeRunTimeTicks'),flush=True)

for t in (' - pt1',' - pt2'): shutil.copy('/b/v.mkv',f'{SB}/{BN} - S01E05 - Zweite Folge{t}.mkv')
open(f'{SB}/{BN} - S01E05 - Zweite Folge - pt1.nfo','w').write('<episodedetails>\n  <title>pt NFO</title>\n  <season>1</season>\n  <episode>5</episode>\n  <plot>Text aus pt1.nfo</plot>\n</episodedetails>\n')
TR={'serie':'/b/ro/tr/Better Call Saul (2015) {tmdb-60059}','film':'/b/ro/tf/Jaws (1975)'}
os.makedirs(TR['serie']); os.makedirs(TR['film']); shutil.copy('/b/v.mkv',TR['serie']+'/Better Call Saul S01E01.mkv'); shutil.copy('/b/v.mkv',TR['film']+'/Jaws (1975).mkv')
NF={'serie':(TR['serie']+'/tvshow.nfo','tvshow'),'film':(TR['film']+'/Jaws (1975).nfo','movie')}
for p,r in NF.values(): open(p,'w').write(f'<{r}>\n  <title>Mein Titel</title>\n  <plot>Mein Text</plot>\n  <tagline></tagline>\n</{r}>\n')
lib('tr',['/ro/tr'],F,True)
c('POST','/Library/VirtualFolders?name=tf&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'PreferredMetadataLanguage':'de','PathInfos':[{'Path':'/ro/tf'}],'TypeOptions':[{'Type':'Movie','MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':[],'ImageFetcherOrder':[]}]}})
def tr(w):
    for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Series,Movie&Fields=Path')['Items']:
        if '/tr/' in i['Path'] or '/tf/' in i['Path']:
            x=c('GET',f"/Users/{U}/Items/{i['Id']}"); k='serie' if '/tr/' in i['Path'] else 'film'; o=NF[k][0].replace('/b/',O+'/',1)
            print('SE Treffer',w,'|',x['Name'],'|',(x.get('Overview') or '-')[:20],'| Tagline',x.get('Taglines'),'| Leute',len(x['People']),'G',len(x['Genres']),list(x['ProviderIds']),'| Kopie',re.findall('<(?:title|plot|tagline|tmdbid|imdbid|imdb_id)>[^<]{0,25}',open(o).read()) if os.path.exists(o) else None,flush=True); yield i['Id']
scan(); time.sleep(25); ids=list(tr('Scan'))
for v in V:
    for p,_ in NF.values():
        o=p.replace('/b/',O+'/',1)
        if os.path.exists(o): os.remove(o)
    for i in ids: c('POST',f'/Items/{i}/Refresh?{V[v]}')
    time.sleep(15); list(tr('Kopie geloescht, '+v))
for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Episode&Fields=Path')['Items']:
    if 'Zweite Folge' in i['Path']:
        x=c('GET',f"/Users/{U}/Items/{i['Id']}"); print('SE pt |',os.path.basename(i['Path'])[-25:],'|',x['Name'],x.get('Overview'),'PartCount',x.get('PartCount'))
print('SE fertig')
