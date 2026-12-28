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
    c('POST','/Startup/Configuration',{'UICulture':'de','MetadataCountryCode':'DE','PreferredMetadataLanguage':'de'}); c('GET','/Startup/User'); c('POST','/Startup/User',{'Name':'u','Password':'pw'}); c('POST','/Startup/Complete'); login()
    print('REPO',c('POST','/Repositories',[{'Name':'Fork','Url':'https://raw.githubusercontent.com/dkreye/Jellyfin.Plugin.ThePornDB/main/manifest.json','Enabled':True}]))
    print('KATALOG',[(p['name'],p['owner'],[v['version'] for v in p['versions']]) for p in c('GET','/Packages')])
    print('INSTALL',c('POST','/Packages/Installed/ThePornDB?assemblyGuid=fb7580cf576d49918e560b4520c111d3&version=1.6.0.12')); time.sleep(15); show()
else:
    login(); show()
    p=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']]
    print('EINSTELLUNGEN',str(c('GET',f"/Plugins/{p[0]['Id']}/Configuration"))[:400])
    print('ANBIETER',[(o['ItemType'],[f['Name'] for f in o['MetadataFetchers']]) for o in c('GET','/Libraries/AvailableOptions?libraryContentType=movies&isNewLibrary=true')['TypeOptions']])
