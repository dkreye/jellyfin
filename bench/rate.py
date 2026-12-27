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

def show(when):
    print('=====',when)
    for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Movie','SortBy':'SortName'})['Items']:
        d=req('GET','/Items/'+x['Id'],{'userId':uid})
        print(x['Name'],'| Liste',x.get('Ratings'),x['UserData'].get('Rating'),'| Detail',d.get('Ratings'),d['UserData'].get('Rating'))
for saver in ([],['Nfo']):
    for nfouser in (None,uid):
        print('#### NFO-Speichern',saver,'NFO-Benutzer',bool(nfouser))
        c=req('GET','/System/Configuration/xbmcmetadata'); c['UserId']=nfouser; req('POST','/System/Configuration/xbmcmetadata',None,c)
        n='Filme%d%d'%(len(saver),bool(nfouser))
        for v in req('GET','/Library/VirtualFolders'): req('DELETE','/Library/VirtualFolders',{'name':v['Name'],'refreshLibrary':'false'})
        off=[{'Type':'Movie','MetadataFetchers':[],'ImageFetchers':[],'MetadataFetcherOrder':[],'ImageFetcherOrder':[]}]
        req('POST','/Library/VirtualFolders',{'name':n,'collectionType':'movies','refreshLibrary':'false'},{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/media/Filme'}],'TypeOptions':off,'EnableRealtimeMonitor':False,'SaveLocalMetadata':bool(saver),'MetadataSavers':saver}})
        scan(); time.sleep(5); show('nach Scan')
        for k,x in enumerate(req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Movie','SortBy':'SortName'})['Items'][:2]):
            req('POST','/UserItems/%s/UserData'%x['Id'],{'userId':uid},{'Rating':10 if k else 5})
        time.sleep(3); show('nach eigener Bewertung (Film 0: 5, Film 1: 10)')
        scan(); time.sleep(5); show('nach weiterem Scan')
        for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Movie'})['Items']: req('POST','/Items/%s/Refresh'%x['Id'],{'MetadataRefreshMode':'FullRefresh','ImageRefreshMode':'Default'})
        time.sleep(8); show('nach Metadaten aktualisieren')
