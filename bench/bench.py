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
if mode=='setup':
    off=[{'Type':t,'MetadataFetchers':[],'ImageFetchers':[],'MetadataFetcherOrder':[],'ImageFetcherOrder':[]} for t in ['Movie','Series','Season','Episode','BoxSet']]
    for n,ct in [('Filme','movies'),('Kurzfilme','movies'),('Fan-Edits','movies'),('Serien','tvshows')]:
        req('POST','/Library/VirtualFolders',{'name':n,'collectionType':ct,'refreshLibrary':'false'},{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/media/'+n}],'TypeOptions':off,'EnableRealtimeMonitor':False}})
    scan(); scan(); time.sleep(60)
    eps=req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Episode,Movie','Limit':20000,'Fields':''})['Items']
    random.seed(2)
    for e in random.sample(eps,1200): req('POST','/UserPlayedItems/'+e['Id'],{'userId':uid})
    print('items',req('GET','/Items/Counts')); sys.exit()
views={v['Name']:v['Id'] for v in req('GET','/UserViews',{'userId':uid})['Items']}
BF='RecursiveItemCount,ChildCount,OriginalTitle,SortName,Overview,DateCreated'; HF='Overview,DateCreated'
IMG={'EnableImageTypes':'Primary,Backdrop,Logo','ImageTypeLimit':'3'}
DET='Overview,Genres,People,Studios,ProductionLocations,Tags,Taglines,DateCreated,DateLastSaved,RecursiveItemCount,ChildCount,MediaSources,OriginalTitle,SortName,Chapters,ProviderIds,Trickplay'
def lst(lib,typ,start=0,n=72,**k):
    q={'userId':uid,'ParentId':views[lib],'Recursive':'true','StartIndex':start,'Limit':n,'EnableTotalRecordCount':'true','IncludeItemTypes':typ,'Fields':BF,'SortBy':'SortName','SortOrder':'Ascending',**IMG}; q.update(k); return ('GET','/Items',q)
def hub(p,**k): return ('GET',p,{'userId':uid,'Fields':HF,'Limit':20,**IMG,**k})
box=req(*lst('Filme','BoxSet'))['Items']; mv=req(*lst('Filme','Movie',2000))['Items']; sr=req(*lst('Serien','Series'))['Items']
mv=[m for m in mv if m['Type']=='Movie']
inset=[]
for m in mv:
    try:
        c=req('GET','/Items/%s/Collections'%m['Id'],{'userId':uid})['Items']
    except Exception: c=[]
    if len(c)==2: inset.append((m,c))
    if len(inset)>=3: break
M=inset[0][0] if inset else mv[0]
T={'Filme Seite 1':lst('Filme','Movie'),'Filme Seite Mitte':lst('Filme','Movie',2000),'Filme Mitte ohne Count':lst('Filme','Movie',2000,EnableTotalRecordCount='false'),'Filme Mitte ohne Felder':lst('Filme','Movie',2000,Fields='',EnableUserData='false'),
'Filme Mitte ohne Bilder':lst('Filme','Movie',2000,EnableImages='false'),
'Filme nach Datum':lst('Filme','Movie',0,SortBy='DateCreated,SortName',SortOrder='Descending,Ascending'),
'Filme ungruppiert':lst('Filme','Movie',2000,CollapseBoxSetItems='false'),
'Serien Seite 1':lst('Serien','Series'),'Serien ohne Counts':lst('Serien','Series',Fields=HF),'Serien ohne UserData':lst('Serien','Series',Fields=HF,EnableUserData='false'),
'Folgen Mitte':lst('Serien','Episode',3000),
'Sammlungen (36)':lst('Filme','BoxSet',0,36),'Sammlungen ohne Counts':lst('Filme','BoxSet',0,36,Fields=HF),'Sammlungen ohne UserData':lst('Filme','BoxSet',0,36,Fields=HF,EnableUserData='false'),
'Latest Filme':hub('/Users/%s/Items/Latest'%uid,ParentId=views['Filme']),'Latest Serien':hub('/Users/%s/Items/Latest'%uid,ParentId=views['Serien']),
'Resume':hub('/UserItems/Resume',MediaTypes='Video',Recursive='true',EnableTotalRecordCount='false'),
'NextUp':hub('/Shows/NextUp',EnableResumable='false',EnableTotalRecordCount='false',NextUpDateCutoff='2025-12-27T00:00:00Z'),
'Filter':('GET','/Items/Filters',{'userId':uid,'ParentId':views['Filme'],'IncludeItemTypes':'Movie'}),
'Detail Film':('GET','/Users/%s/Items/%s'%(uid,M['Id']),{'Fields':DET}),
'Detail Serie':('GET','/Users/%s/Items/%s'%(uid,sr[5]['Id']),{'Fields':DET}),
'Staffeln':('GET','/Shows/%s/Seasons'%sr[5]['Id'],{'userId':uid,'Fields':BF,**IMG}),
'Folgen einer Serie, People':('GET','/Shows/%s/Episodes'%sr[5]['Id'],{'userId':uid,'Fields':'People'}),
'Aehnliche':('GET','/Items/%s/Similar'%M['Id'],{'userId':uid,'limit':10,'Fields':HF,**IMG}),
'Aehnliche Serie':('GET','/Items/%s/Similar'%sr[5]['Id'],{'userId':uid,'limit':10,'Fields':HF,**IMG}),
'Titelmelodie':('GET','/Items/%s/ThemeSongs'%M['Id'],{'userId':uid,'InheritFromParent':'true'}),
'Editionen':('GET','/Movies/%s/Editions'%M['Id'],{'userId':uid,'Fields':BF,**IMG}),
'Item-Sammlungen':('GET','/Items/%s/Collections'%M['Id'],{'userId':uid}),
'Sammlung Inhalt':('GET','/Items',{'userId':uid,'ParentId':box[0]['Id'],'Fields':BF,'StartIndex':0,'Limit':200,**IMG}),
'Views':('GET','/UserViews',{'userId':uid}),
}
def check(m):
    t=time.perf_counter(); d=req('GET','/Items/%s/Collections/Items'%m['Id'],{'userId':uid,'Fields':HF,**IMG}); ms=(time.perf_counter()-t)*1000
    c=req('GET','/Items/%s/Collections'%m['Id'],{'userId':uid})['Items']
    assert {x['Id']:x['Name'] for x in c}=={x['Id']:x['Name'] for x in d['Collections']},(c,d['Collections'])
    allids=[]
    for g in d['Collections']:
        ids=[x['Id'] for x in req('GET','/Items',{'userId':uid,'ParentId':g['Id'],'Limit':500})['Items']]
        assert ids==g['ItemIds'],(ids,g['ItemIds']); allids+=ids
    assert set(allids)=={x['Id'] for x in d['Items']} and len(d['Items'])==len(set(allids))
    libs={g['Id']:set(g['ItemIds']) for g in d['Libraries']}
    for n,v in views.items():
        if n not in ('Filme','Kurzfilme','Fan-Edits','Serien'): continue
        ids={x['Id'] for x in req('GET','/Items',{'userId':uid,'ParentId':v,'Recursive':'true','Ids':','.join(set(allids))})['Items']} if allids else set()
        assert ids==libs.get(v,set()),(n,len(ids),len(libs.get(v,())))
    return ms,len(c),len(set(allids))
r=[check(m) for m in mv[:40]]
print('GLEICH',len(r),'Filme;', 'ms',[round(x[0]) for x in r][:12],'Sammlungen',[x[1] for x in r][:12],'Titel',[x[2] for x in r][:12]); print(list(req('GET','/Items/%s/Collections/Items'%M['Id'],{'userId':uid})))
