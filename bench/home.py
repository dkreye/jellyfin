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


import subprocess,os
def items(): return req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Video,Movie','SortBy':'SortName'})['Items']
def show(when):
    print('=====',when)
    for x in items():
        d=req('GET','/Items/'+x['Id'],{'userId':uid})
        print(' ',d['Type'],os.path.basename(d['Path']),'| Name',d['Name'],'| Sort',d.get('ForcedSortName'),d.get('SortName'),'| Plot',d.get('Overview'),'| Jahr',d.get('ProductionYear'),'| Tags',d.get('Tags'),'| Genres',d.get('Genres'),'| Leute',[p['Name'] for p in d.get('People',[])],'| Locked',d.get('LockData'))

def film(lib,ordner,datei,ids,edition=''):
    d='/b/media/%s/%s'%(lib,ordner); os.makedirs(d,exist_ok=True); os.link('/b/media/src.mkv',d+'/%s.mkv'%datei)
    open(d+'/%s.nfo'%datei,'w').write('<movie><title>%s</title><year>2000</year>%s%s</movie>'%(ordner.split(' (')[0],ids,'<edition>%s</edition>'%edition if edition else ''))
U=lambda t,i:'<uniqueid type="tmdb" default="true">%s</uniqueid><uniqueid type="imdb">%s</uniqueid>'%(t,i)
K=lambda t,i:'<id>%s</id><tmdbid>%s</tmdbid>'%(i,t)
film('Filme','Alpha (2000)','Alpha (2000)',U(11,'tt0000011')); film('Filme','Beta (2000)','Beta (2000)',U(12,'tt0000012')); film('Filme','Gamma (2000)','Gamma (2000)',U(13,'tt0000013'))
film('Mehr','Alpha (2000)','Alpha (2000) - Directors Cut',U(11,'tt0000011'),'Directors Cut')
film('Mehr','Beta (2000)','Beta (2000) - 4K',K(12,'tt0000012'),'4K')
film('Mehr','Gamma (2000)','Gamma (2000) - A',U(13,'tt0000013'),'A'); film('Mehr','Gamma (2000)','Gamma (2000) - B',U(13,'tt0000013'),'B')
off=[{'Type':'Movie','MetadataFetchers':[],'ImageFetchers':[],'MetadataFetcherOrder':[],'ImageFetcherOrder':[]}]
def lib(n,ct='movies'): req('POST','/Library/VirtualFolders',dict(name=n,refreshLibrary='false',**({'collectionType':ct} if ct else {})),{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/media/'+n}],'TypeOptions':off,'EnableRealtimeMonitor':False}})
def q(when):
    print('=====',when)
    for v in req('GET','/Users/%s/Views'%uid)['Items']:
        r=req('GET','/Items',{'userId':uid,'ParentId':v['Id'],'Recursive':'true','StartIndex':'0','Limit':'500','EnableTotalRecordCount':'true','IncludeItemTypes':'Movie','Fields':'ProviderIds','SortBy':'SortName','CollapseBoxSetItems':'false','ExcludeLocationTypes':'Virtual'})
        print('===== ',v['Name'],v.get('CollectionType'),v['Type'],r['TotalRecordCount'])
        for x in r['Items']: print('=====    ',x['Name'],x.get('Edition'),x.get('ProviderIds'),'Played',x['UserData']['Played'],'PlayCount',x['UserData'].get('PlayCount'),'Rating',x['UserData'].get('Rating'),'Quellen',x.get('MediaSourceCount'))
lib('Filme'); scan(); time.sleep(3)
for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Movie'})['Items']:
    req('POST','/UserPlayedItems/'+x['Id'],{'userId':uid,'datePlayed':'2020-01-01T00:00:00Z'}); req('POST','/UserItems/%s/UserData'%x['Id'],{'userId':uid},{'Rating':8})
q('erste Bibliothek, alles gesehen')
lib('Mehr'); scan(); time.sleep(4); q('zweite Bibliothek dazu')
lib('Mehr2',None) if False else None
