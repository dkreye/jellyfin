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


def ls(when):
    print('=====',when)
    for r in ('/b/media/Filme','/b/media/Heim2','/b/media/Nur','/b/media/Aus'):
        print('=====   ',r.split('/')[-1],sorted(os.path.relpath(os.path.join(d,f),r) for d,_,fs in os.walk(r) for f in fs if f.endswith('.nfo')))
def v(p): os.makedirs(os.path.dirname('/b/media/'+p),exist_ok=True); os.link('/b/media/src.mkv','/b/media/'+p)
for p in ('Filme/Solo (2001)/Solo (2001).mkv','Filme/inbox/Eins (2002).mkv','Filme/inbox/Zwei (2003).mkv','Heim2/inbox/clip1.mkv','Heim2/Einzel/clip2.mkv','Nur/inbox/ro1.mkv','Nur/inbox/ro2.mkv','Aus/inbox/a1.mkv','Aus/inbox/a2.mkv'): v(p)
os.system('chmod -R a+rwX /b/media')
off=[{'Type':t,'MetadataFetchers':[],'ImageFetchers':[],'MetadataFetcherOrder':[],'ImageFetcherOrder':[]} for t in ('Movie','Video')]
def lib(n,ct,path,savers): req('POST','/Library/VirtualFolders',{'name':n,'collectionType':ct,'refreshLibrary':'false'},{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':path}],'TypeOptions':off,'EnableRealtimeMonitor':False,'MetadataSavers':savers}})
lib('Filme','movies','/media/Filme',['Nfo']); lib('Heim2','homevideos','/media/Heim2',['Nfo']); lib('Nur','homevideos','/ro',['Nfo']); lib('Aus','homevideos','/media/Aus',[])
scan(); time.sleep(4); ls('nach dem ersten Scan')
def items(): return req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Video,Movie'})['Items']
def edit(x,**kw):
    d=req('GET','/Items/'+x['Id'],{'userId':uid}); d.update(kw)
    try: req('POST','/Items/'+x['Id'],None,d); return 'ok'
    except Exception as e: return str(e)[:80]
print('===== Bearbeiten',[ (x['Name'],x['Type'],edit(x,Overview='Neu',Name=x['Name']+' neu')) for x in items()])
time.sleep(5); ls('nach dem Bearbeiten')
for x in items(): edit(x,Overview='Zweite Aenderung')
time.sleep(4); print('===== zweite Aenderung in Datei:',{f:'Zweite' in open('/b/media/'+f).read() for f in ('Heim2/inbox/clip1.nfo',) if os.path.exists('/b/media/'+f)})
v('Heim2/inbox/spaet.mkv'); os.system('chmod -R a+rwX /b/media'); scan(); time.sleep(4); ls('neues Video dazu, Scan')
for x in items():
    if 'spaet' in x['Name']: req('POST','/Items/%s/Refresh'%x['Id'],{'MetadataRefreshMode':'FullRefresh','ImageRefreshMode':'FullRefresh','ReplaceAllMetadata':'false'})
time.sleep(5); ls('Metadaten aktualisieren (fehlende)')
for x in items():
    if 'spaet' in x['Name']: req('POST','/Items/%s/Refresh'%x['Id'],{'MetadataRefreshMode':'FullRefresh','ImageRefreshMode':'FullRefresh','ReplaceAllMetadata':'true'})
time.sleep(5); ls('Metadaten aktualisieren (alle ersetzen)')
