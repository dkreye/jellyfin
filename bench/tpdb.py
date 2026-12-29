import sys; sys.argv[2:3]=['x']+sys.argv[2:3]; exec(open('bench/plugin.py').read().split("up(); time.sleep(5)")[0]); M=sys.argv[3]
import os,shutil,glob,re
up(); time.sleep(5)
if M=='install':
    for _ in range(40):
        if isinstance(c('GET','/Startup/User'),dict): break
        time.sleep(3)
    c('POST','/Startup/Configuration',{'UICulture':'de','MetadataCountryCode':'DE','PreferredMetadataLanguage':'de'}); c('POST','/Startup/User',{'Name':'u','Password':'pw'}); c('POST','/Startup/Complete'); login()
    c('POST','/Repositories',[{'Name':'R','Url':'https://raw.githubusercontent.com/dkreye/Jellyfin.Plugin.ThePornDB/jellyfin-plus/manifest-plus.json','Enabled':True}]); print('INSTALL',c('POST','/Packages/Installed/ThePornDB?assemblyGuid=fb7580cf576d49918e560b4520c111d3&version=1.6.0.15')); time.sleep(15); show(); sys.exit()
login(); show(); U=c('GET','/Users')[0]['Id']
V=[('fehlende ohne Bilder',False,False),('fehlende +Bilder',False,True),('alle ohne Bilder',True,False),('alle +Bilder',True,True)]
TF=['ThePornDB Scenes','ThePornDB Movies','ThePornDB JAV']
def scan():
    t=[t for t in c('GET','/ScheduledTasks') if t['Key']=='RefreshLibrary'][0]['Id']; c('POST','/ScheduledTasks/Running/'+t); time.sleep(3)
    while c('GET','/ScheduledTasks/'+t)['State']!='Idle': time.sleep(2)
    time.sleep(5)
L=[]
for k,art in (('P','Bibliothek'),('Q','einzeln')):
    for n,v in enumerate(V):
        l=f'{k}{n}'; L.append((l,art,v))
        for f in ('eins','nfo','id','ro'):
            d=('/b/ro' if f=='ro' else '/b')+f'/{l}/{l}-{f}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{l}-{f}.mkv')
            x='  <theporndbid>scenes/'+l+'-fest</theporndbid>\n' if f=='id' else ''
            if f!='eins': open(f'{d}/{l}-{f}.nfo','w').write(f'<movie>\n  <title>Hand {l}</title>\n{x}  <plot>Hand</plot>\n  <!-- Notiz -->\n  <eigenes>x</eigenes>\n  <set>\n    <name>Meine</name>\n  </set>\n</movie>\n')
        r=c('POST',f'/Library/VirtualFolders?name={l}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+l},{'Path':'/ro/'+l}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':['ThePornDB'],'ImageFetcherOrder':['ThePornDB']}]}})
        if r!=204: print('LIB',r)
R=lambda n: '/b/ro' if n=='ro' else '/b'
def lid(l): return [x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']==l][0]
def out(w):
    for l,art,v in L:
        f=lambda m: len(c('GET',f'/Items?userId={U}&ParentId={lid(l)}&Recursive=true&IncludeItemTypes=Movie&isMatched={m}')['Items'])
        its={i['Path'].split('/')[-2]:i for i in c('GET',f'/Items?userId={U}&ParentId={lid(l)}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,ProviderIds')['Items']}
        for n in ('eins','nfo','id','ro'):
            fs=sorted(os.path.basename(x) for x in glob.glob(f'{R(n)}/{l}/{l}-{n}/*') if not x.endswith('.mkv')); nf=f'{R(n)}/{l}/{l}-{n}/{l}-{n}.nfo'; i=its[f'{l}-{n}']
            print('ERG',w,'|',art,'|',v[0],'|',n,'|',i['Name'],i.get('ProviderIds'),[x for x in fs if not x.endswith('.nfo')],'|',re.sub(r'\s+',' ',open(nf).read())[:420] if os.path.exists(nf) else '-')
scan(); out('vorher')
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; cfg=c('GET',f'/Plugins/{P}/Configuration'); cfg['MetadataAPIToken']='test'; print('TOKEN',c('POST',f'/Plugins/{P}/Configuration',cfg))

L0=L; L=[]; l='S0'; L.append((l,'erster Scan',('scan',False,False)))
for f in ('eins','nfo','id','ro'):
    d=('/b/ro' if f=='ro' else '/b')+f'/{l}/{l}-{f}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{l}-{f}.mkv'); x='  <theporndbid>scenes/'+l+'-fest</theporndbid>\n' if f=='id' else ''
    if f!='eins': open(f'{d}/{l}-{f}.nfo','w').write(f'<movie>\n  <title>Hand {l}</title>\n{x}  <plot>Hand</plot>\n  <eigenes>x</eigenes>\n</movie>\n')
c('POST',f'/Library/VirtualFolders?name={l}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+l},{'Path':'/ro/'+l}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':['ThePornDB'],'ImageFetcherOrder':['ThePornDB']}]}})
scan(); out('scan'); L=L0
for l,art,v in L:
    print('AUFGEHOBEN',l,[c('POST',f"/Items/{i['Id']}/Unmatch") for i in c('GET',f'/Items?userId={U}&ParentId={lid(l)}&Recursive=true&IncludeItemTypes=Movie')['Items']])
print('NFO danach',re.sub(r'\s+',' ',open('/b/P2/P2-nfo/P2-nfo.nfo').read()))
scan(); out('scan2')
def ref(i,v): return c('POST',f'/Items/{i}/Refresh?Recursive=true&ImageRefreshMode=FullRefresh&MetadataRefreshMode=FullRefresh&ReplaceAllImages={v[2]}&RegenerateTrickplay=false&ReplaceAllMetadata={v[1]}')
for l,art,v in L:
    if art=='Bibliothek': print('REF',l,ref(lid(l),v))
    else: print('REF',l,[ref(i['Id'],v) for i in c('GET',f'/Items?userId={U}&ParentId={lid(l)}&Recursive=true&IncludeItemTypes=Movie')['Items']])
time.sleep(150); out('nachher')
