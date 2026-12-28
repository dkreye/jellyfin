import json,sys,time,urllib.request,urllib.error
B=sys.argv[1]; T=None
def c(m,p,b=None):
    h={'Content-Type':'application/json','Authorization':'MediaBrowser Client="t", Device="t", DeviceId="t", Version="1"'+(f', Token="{T}"' if T else '')}
    r=urllib.request.Request(B+p,method=m,headers=h,data=json.dumps(b).encode() if b is not None else None)
    try:
        with urllib.request.urlopen(r,timeout=120) as x: d=x.read(); return json.loads(d) if d and 'json' in x.headers.get('Content-Type','') else x.status
    except urllib.error.HTTPError as e: return f'HTTP {e.code} {e.read()[:200]}'
def up():
    for _ in range(90):
        try:
            if urllib.request.urlopen(B+'/health',timeout=3).status==200: return
        except Exception: pass
        time.sleep(2)
def login():
    global T; T=None; T=c('POST','/Users/AuthenticateByName',{'Username':'u','Pw':'pw'})['AccessToken']
def show(): print('PLUGIN',[(p['Name'],p['Version'],p['Status'],p['Id']) for p in c('GET','/Plugins') if 'Porn' in p['Name']],flush=True)
up(); time.sleep(5)
if sys.argv[2]=='install':
    for _ in range(40):
        if isinstance(c('GET','/Startup/User'),dict): break
        time.sleep(3)
    c('POST','/Startup/Configuration',{'UICulture':'de','MetadataCountryCode':'DE','PreferredMetadataLanguage':'de'}); c('GET','/Startup/User'); print('BENUTZER',c('POST','/Startup/User',{'Name':'u','Password':'pw'}),c('POST','/Startup/Complete')); login()
    print('REPO',c('POST','/Repositories',[{'Name':'Fork','Url':'https://raw.githubusercontent.com/dkreye/Jellyfin.Plugin.ThePornDB/jellyfin-plus/manifest-plus.json','Enabled':True}]))
    print('KATALOG',[(p['name'],p['owner'],[v['version'] for v in p['versions']]) for p in c('GET','/Packages')])
    print('INSTALL',c('POST','/Packages/Installed/ThePornDB?assemblyGuid=fb7580cf576d49918e560b4520c111d3&version=1.6.0.15')); time.sleep(15); show()
else:
    login(); show()
    import os,glob,xml.etree.ElementTree as ET
    P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']
    cfg=c('GET',f'/Plugins/{P}/Configuration'); print('VORGABE',{k:cfg[k] for k in ('CollectionAliases','CreateStudioCollections')})
    cfg['CollectionAliases']=open('bench/aliases.txt').read(); print('KONFIG',c('POST',f'/Plugins/{P}/Configuration',cfg)); print('GELESEN',repr(c('GET',f'/Plugins/{P}/Configuration')['CollectionAliases']))
    films={'A1':['BANG! Real Teens'],'A2':['BANG! Confessions','BANG!'],'A3':['Blacked Raw','Vixen Media Group'],'A4':['Tushy Raw'],'A5':['Wake Up N Play'],'A6':['Woodman Casting X'],'A7':['Angelo Godshack Original (Evil Angel)'],'A8':["Giorgio's Labs"],'A9':['Not Blacked'],'B1':[],'RO':['Tushy']}
    for n,st in films.items():
        d=('/b/ro/' if n=='RO' else '/b/media/')+n; os.makedirs(d,exist_ok=True); open(d+f'/{n}.mkv','wb').write(b'0'*2000)
        extra='  <!-- von Hand -->\n  <set><name>Meine</name></set>\n' if n=='A1' else ''
        open(d+f'/{n}.nfo','w').write(f'<movie>\n  <title>{n}</title>\n  <theporndbid>scenes/{n}</theporndbid>\n'+''.join(f'  <studio>{x}</studio>\n' for x in st)+extra+'</movie>\n')
    print('LIB',c('POST','/Library/VirtualFolders?name=Filme&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/media'},{'Path':'/ro'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':t,'MetadataFetchers':[],'ImageFetchers':[]} for t in ('Movie','BoxSet')]}}))
    def run(key):
        t=[t for t in c('GET','/ScheduledTasks') if t['Key']==key][0]['Id']; c('POST','/ScheduledTasks/Running/'+t); time.sleep(3)
        while c('GET','/ScheduledTasks/'+t)['State']!='Idle': time.sleep(2)
        time.sleep(6); r=c('GET','/ScheduledTasks/'+t)['LastExecutionResult']; print('TASK',key,r['Status'],r.get('ErrorMessage'))
    def cols(w):
        u=c('GET','/Users')[0]['Id']
        for b in c('GET',f'/Items?userId={u}&Recursive=true&IncludeItemTypes=BoxSet&SortBy=SortName')['Items']: print('SAMMLUNG',w,b['Name'],sorted(x['Name'] for x in c('GET',f"/Items?userId={u}&ParentId={b['Id']}")['Items']))
    def nfos(w):
        for f in sorted(glob.glob('/b/media/*/*.nfo')+glob.glob('/b/ro/*/*.nfo')): print('NFO',w,os.path.basename(f),[s.findtext('name') for s in ET.parse(f).getroot().findall('set')],int(os.path.getmtime(f)))
    print('AUFGABEN',[t['Name'] for t in c('GET','/ScheduledTasks') if 'Porn' in t['Category']])
    # A collection from before, without the NFO
    c('POST','/Collections?name=Tushy&ids='); time.sleep(5)
    run('RefreshLibrary'); cols('Scan1'); nfos('Scan1')
    ids1={b['Name']:b['Id'] for b in c('GET',f"/Items?userId={c('GET','/Users')[0]['Id']}&Recursive=true&IncludeItemTypes=BoxSet")['Items']}
    time.sleep(65); run('RefreshLibrary'); cols('Scan2'); nfos('Scan2')
    ids2={b['Name']:b['Id'] for b in c('GET',f"/Items?userId={c('GET','/Users')[0]['Id']}&Recursive=true&IncludeItemTypes=BoxSet")['Items']}; print('GLEICHE IDS',ids1==ids2)
    # A new film, only its library is scanned
    d='/b/media/C1'; os.makedirs(d); open(d+'/C1.mkv','wb').write(b'0'*2000); open(d+'/C1.nfo','w').write('<movie>\n  <title>C1</title>\n  <theporndbid>scenes/C1</theporndbid>\n  <studio>Blacked Raw</studio>\n  <studio>Neu</studio>\n</movie>\n')
    lib=[v['ItemId'] for v in c('GET','/Library/VirtualFolders') if v['Name']=='Filme'][0]
    print('BIBLIOTHEK',c('POST',f'/Items/{lib}/Refresh?Recursive=true&ImageRefreshMode=Default&MetadataRefreshMode=Default')); time.sleep(45); cols('Bibliothek'); nfos('Bibliothek')
    cfg=c('GET',f'/Plugins/{P}/Configuration'); cfg['CreateStudioCollections']=False; c('POST',f'/Plugins/{P}/Configuration',cfg)
    p='/b/media/C1/C1.nfo'; x=open(p).read(); open(p,'w').write(x.replace('<studio>Neu</studio>','<studio>Neu</studio>\n  <studio>Aus</studio>')); time.sleep(3); os.utime(p,(time.time()+120,)*2); run('RefreshLibrary'); cols('Abgeschaltet')
