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
    for c in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'BoxSet','SortBy':'SortName'})['Items']:
        k=req('GET','/Items',{'userId':uid,'ParentId':c['Id']})['Items']
        print(c['Name'],'|',', '.join(sorted(x['Name'] for x in k)),'| Cover',bool(c['ImageTags'].get('Primary')))
if mode=='setup':
    for n,ct in [('Filme','movies'),('Serien','tvshows')]:
        off=[{'Type':x,'MetadataFetchers':[],'ImageFetchers':[],'MetadataFetcherOrder':[],'ImageFetcherOrder':[]} for x in ['Movie','Series','Season','Episode']]
        req('POST','/Library/VirtualFolders',{'name':n,'collectionType':ct,'refreshLibrary':'false'},{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/media/'+n}],'TypeOptions':off,'EnableRealtimeMonitor':False}})
    scan(); time.sleep(10)
    ids={x['Name']:x['Id'] for x in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'Movie,Series'})['Items']}
    req('POST','/Collections',{'name':'Von Hand','ids':ids['Film 1']+','+ids['Film 5']}); req('POST','/Collections',{'name':'Leer von Hand'})
    b=[c for c in req('GET','/Items',{'userId':uid,'Recursive':'true','IncludeItemTypes':'BoxSet'})['Items'] if c['Name']=='Bleibt'][0]['Id']
    req('POST','/Collections/%s/Items'%b,{'ids':ids['Film 5']}); time.sleep(70); show('vorher')
else:
    scan(); time.sleep(10); show('nach dem Scan'); scan(); time.sleep(5); show('nach noch einem Scan')
