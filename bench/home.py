import json,sys,time,urllib.request,urllib.parse,random,statistics,concurrent.futures as cf
base=sys.argv[1]; mode=sys.argv[2]; tok=None
def req(m,p,q=None,b=None):
    u=base+p+('?'+urllib.parse.urlencode(q) if q else '')
    h={'Authorization':'MediaBrowser Client="b", Device="b", DeviceId="b", Version="1"'+(', Token="%s"'%tok if tok else ''),'Content-Type':'application/json'}
    r=urllib.request.Request(u,method=m,headers=h,data=json.dumps(b).encode() if b is not None else (b'' if m=='POST' else None))
    try:
        with urllib.request.urlopen(r,timeout=300) as f: d=f.read()
    except urllib.error.HTTPError as e:
        if mode=='setup' : print(m,p,e.code,e.read()[:300])
        raise
    return json.loads(d) if d[:1] in b'[{' and d else d
def wait():
    for _ in range(150):
        try:
            i=req('GET','/System/Info/Public')
            req('GET','/health'); return i
        except Exception: time.sleep(2)
    raise SystemExit('server not up')
wait()
if mode=='setup':
    for _ in range(30):
        try: req('GET','/Startup/User'); break
        except Exception: time.sleep(2)
    req('POST','/Startup/Configuration',b={'ServerName':'b','UICulture':'de','MetadataCountryCode':'DE','PreferredMetadataLanguage':'de'})
    req('POST','/Startup/User',b={'Name':'u','Password':'pw'}); req('POST','/Startup/Complete')
a=req('POST','/Users/AuthenticateByName',b={'Username':'u','Pw':'pw'}); tok=a['AccessToken']; uid=a['User']['Id']
def scan():
    t0=time.time(); tid=[t for t in req('GET','/ScheduledTasks') if t['Key']=='RefreshLibrary'][0]['Id']
    st=req('GET','/ScheduledTasks/'+tid)['State']
    if st=='Idle': req('POST','/ScheduledTasks/Running/'+tid); time.sleep(3)
    while True:
        t=req('GET','/ScheduledTasks/'+tid)
        if t['State']=='Idle': break
        time.sleep(10)
        if int(time.time()-t0)%60<10: print(int(time.time()-t0),t.get('CurrentProgressPercentage'),flush=True)
    print('scan',int(time.time()-t0),flush=True)



import os,difflib
M='/b/media/'
def rd(p): return open(M+p).read()
def req2(*a,**k):
    try: return req(*a,**k)
    except Exception as e: print('FEHLER',a[:2],e)
def items(t='Movie'): return req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':t,'Fields':'Path'})['Items']
def find(part,t='Movie'): return [x for x in items(t) if part in x['Path']][0]
def get(i): return req('GET','/Items/'+i,{'userId':uid})
def edit(i,**kw): d=get(i); d.update(kw); req2('POST','/Items/'+i,None,d); time.sleep(1)
def show(when,p,old):
    new=rd(p); print('=====',when,'(unveraendert)' if new==old else '')
    for l in difflib.unified_diff(old.splitlines(),new.splitlines(),lineterm='',n=0):
        if l[:2] not in ('--','++','@@'): print('   ',l)
    return new
def info(i):
    d=get(i); print('      DB:',d['Name'],d.get('ProductionYear'),d.get('ProviderIds',{}).get('Tmdb'),'| Tags',d.get('Tags'),'| Edition',d.get('Edition'),'| Ratings',[r for r in (d.get('Ratings') or []) if r.get('Source')=='nfo'],'| Genres',d.get('Genres'),'| Sort',d.get('ForcedSortName'),'| Leute',len(d.get('People') or []))
def refresh(i,all_): req2('POST','/Items/%s/Refresh'%i,{'MetadataRefreshMode':'FullRefresh','ImageRefreshMode':'FullRefresh','ReplaceAllMetadata':all_,'ReplaceAllImages':'false'}); time.sleep(12)
def identify(i,kind,tid,name):
    r=req2('POST','/Items/RemoteSearch/'+kind,None,{'ItemId':i,'SearchInfo':{'Name':name,'ProviderIds':{'Tmdb':tid}}}) or []
    print('      Treffer',[(x['Name'],x.get('ProductionYear')) for x in r][:3])
    req2('POST','/Items/RemoteSearch/Apply/'+i,{'replaceAllImages':'true'},r[0]); time.sleep(3)
def lib(n,ct,path): req('POST','/Library/VirtualFolders',{'name':n,'collectionType':ct,'refreshLibrary':'false'},{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':path}],'EnableRealtimeMonitor':True,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'AutomaticallyAddToCollection':True}})
lib('Filme','movies','/media/Filme'); lib('Serien','tvshows','/media/Serien')
E,A='Filme/Edit (2001)/Edit (2001).nfo','Filme/Alien (1979)/movie.nfo'
S,F='Serien/Firefly/tvshow.nfo','Serien/Firefly/Season 01/Firefly S01E01.nfo'
o={p:rd(p) for p in (E,A,S,F)}
scan(); time.sleep(5)
for p in o: o[p]=show('Scan '+p,p,o[p])
e=find('Edit')['Id']; info(e)
edit(e); o[E]=show('Speichern ohne Aenderung',E,o[E])
edit(e,Name='Mein Titel',Genres=['Drama','Neu'],Tags=['fav-Test']); o[E]=show('Titel, Genre, Tags bearbeitet',E,o[E]); info(e)
d=get(e); edit(e,People=(d.get('People') or [])+[{'Name':'Neue Person','Role':'Rolle','Type':'Actor'}]); o[E]=show('Person ergaenzt',E,o[E])
refresh(e,'true'); o[E]=show('Alle Metadaten ersetzen',E,o[E]); info(e)
scan(); time.sleep(3); o[E]=show('Scan',E,o[E]); info(e)
a=find('Alien')['Id']; info(a)
identify(a,'Movie','348','Alien'); o[A]=show('Identifiziert',A,o[A]); info(a)
print('      Dateien',sorted(os.listdir(M+'Filme/Alien (1979)')))
refresh(a,'true'); o[A]=show('Alle Metadaten ersetzen',A,o[A]); info(a)
scan(); time.sleep(3); o[A]=show('Scan',A,o[A]); info(a)
n=find('Neu/')['Id']; print('===== Film ohne NFO',sorted(os.listdir(M+'Filme/Neu'))); identify(n,'Movie','603','Matrix'); print('      danach',sorted(os.listdir(M+'Filme/Neu'))); info(n)
if os.path.exists(M+'Filme/Neu/Neu.nfo'): print(rd('Filme/Neu/Neu.nfo')[:900],'... actor:',rd('Filme/Neu/Neu.nfo').count('<actor>'))
s=find('Firefly','Series')['Id']; edit(s,Tags=['topic-Serie']); o[S]=show('Serie: Tag',S,o[S]); o[F]=show('Serie: Tag in der Folge',F,o[F])
identify(s,'Series','1399','Game of Thrones'); time.sleep(8); o[S]=show('Serie identifiziert',S,o[S]); o[F]=show('Folge danach',F,o[F])
