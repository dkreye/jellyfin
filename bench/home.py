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
def nfo(p,t): open('/b/media/'+p,'w').write(t)
av=req('GET','/Libraries/AvailableOptions',{'libraryContentType':'homevideos','isNewLibrary':'true'})
print('Reader',av.get('MetadataReaders'),'Saver',av.get('MetadataSavers'))


os.makedirs('/b/media/Filme',exist_ok=True); os.makedirs('/b/media/Zwei',exist_ok=True)
for lib,n,st in (('Filme','A','Bond Reihe'),('Filme','B','Bond Reihe'),('Zwei','C','Zwei Reihe'),('Zwei','D','Zwei Reihe')):
    d='/b/media/%s/%s'%(lib,n); os.makedirs(d,exist_ok=True); os.link('/b/media/src.mkv',d+'/%s.mkv'%n); open(d+'/%s.nfo'%n,'w').write('<movie><title>%s</title><set><name>%s</name></set></movie>'%(n,st))
off=[{'Type':t,'MetadataFetchers':[],'ImageFetchers':[],'MetadataFetcherOrder':[],'ImageFetcherOrder':[]} for t in ('Movie','BoxSet')]
for n in ('Filme','Zwei'): req('POST','/Library/VirtualFolders',{'name':n,'collectionType':'movies','refreshLibrary':'false'},{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/media/'+n}],'TypeOptions':off,'EnableRealtimeMonitor':False}})
scan(); time.sleep(5)
views={v['Name']:v['Id'] for v in req('GET','/Users/%s/Views'%uid)['Items']}; print('=====',list(views))
for lib in ('Filme','Zwei'):
    for term in ('Bond','reihe','Zwei','xyz'):
        for t in ('Movie','BoxSet'):
            print('=====',lib,term,t,[x['Name'] for x in req('GET','/Items',{'userId':uid,'SearchTerm':term,'Recursive':'true','Limit':'100','IncludeItemTypes':t,'ParentId':views[lib],'EnableTotalRecordCount':'false'})['Items']])
