import sys; sys.argv[2:3]=['x']+sys.argv[2:3]; exec(open('bench/plugin.py').read().split("up(); time.sleep(5)")[0]); M=sys.argv[3]
import os,shutil,glob,re
up(); time.sleep(5)
if M=='install':
    for _ in range(40):
        if isinstance(c('GET','/Startup/User'),dict): break
        time.sleep(3)
    c('POST','/Startup/Configuration',{'UICulture':'de','MetadataCountryCode':'DE','PreferredMetadataLanguage':'de'}); c('POST','/Startup/User',{'Name':'u','Password':'pw'}); c('POST','/Startup/Complete'); login()
    c('POST','/Repositories',[{'Name':'R','Url':'https://raw.githubusercontent.com/dkreye/Jellyfin.Plugin.ThePornDB/jellyfin-plus/manifest-plus.json','Enabled':True}]); print('INSTALL',c('POST','/Packages/Installed/ThePornDB?assemblyGuid=fb7580cf576d49918e560b4520c111d3&version=1.6.0.17')); time.sleep(15); show(); sys.exit()
login(); show(); U=c('GET','/Users')[0]['Id']
V=[('fehlende ohne Bilder',False,False),('fehlende +Bilder',False,True),('alle ohne Bilder',True,False),('alle +Bilder',True,True)]
TF=['ThePornDB Scenes','ThePornDB Movies','ThePornDB JAV']
def scan():
    t=[t for t in c('GET','/ScheduledTasks') if t['Key']=='RefreshLibrary'][0]['Id']; c('POST','/ScheduledTasks/Running/'+t); time.sleep(3)
    while c('GET','/ScheduledTasks/'+t)['State']!='Idle': time.sleep(2)
    time.sleep(5)
K=('eins','nfo','id','tmdb','ro')
R=lambda n: '/b/ro' if n=='ro' else '/b'
name=lambda l,f: 'Lubed - 2016-10-20 - {Cyrstal Rae, Jada Stevens} - Oiled in the Gym '+l+f
def nfo(l,f): return '<movie>\n  <title>Hand '+l+'</title>\n'+('  <theporndbid>scenes/fest-'+l+'</theporndbid>\n' if f=='id' else '  <tmdbid>4711</tmdbid>\n' if f=='tmdb' else '')+'  <plot>Hand</plot>\n  <!-- Notiz -->\n  <eigenes>x</eigenes>\n  <set>\n    <name>Meine</name>\n  </set>\n</movie>\n'
def lib(l):
    r=c('POST',f'/Library/VirtualFolders?name={l}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+l},{'Path':'/ro/'+l}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':['ThePornDB'],'ImageFetcherOrder':['ThePornDB']}]}})
    if r!=204: print('LIB',r)
def make(l):
    for f in K:
        d=f'{R(f)}/{l}/{name(l,f)}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{name(l,f)}.mkv')
        if f!='eins': open(f'{d}/{name(l,f)}.nfo','w').write(nfo(l,f))
    lib(l)
def lid(l): return [x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']==l][0]
def items(l): return c('GET',f'/Items?userId={U}&ParentId={lid(l)}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,ProviderIds')['Items']
def out(w,l,t):
    its={i['Path'].split('/')[-2]:i for i in items(l)}
    for f in K:
        d=f'{R(f)}/{l}/{name(l,f)}'; n=f'{d}/{name(l,f)}.nfo'; i=its[name(l,f)]; x=open(n).read() if os.path.exists(n) else ''
        print('ERG',w,'|',t,'|',f,'|',i['Name'],i.get('ProviderIds'),sorted(os.path.basename(p) for p in glob.glob(glob.escape(d)+'/*') if p[-3:] not in ('mkv','nfo')),'| UNVERAENDERT' if x==nfo(l,f) else '| '+re.sub(r'\s+',' ',x)[:520])
L=[(f'{k}{n}',art,v) for k,art in (('P','Bibliothek'),('Q','einzeln')) for n,v in enumerate(V)]
for l,_,_ in L: make(l)
scan(); out('ohne Token','P0','scan')
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; cfg=c('GET',f'/Plugins/{P}/Configuration'); cfg['MetadataAPIToken']='test'; cfg['CollectionAliases']='Wake Up N Play:Woodman\nWoodman.*:Woodman'; print('TOKEN',c('POST',f'/Plugins/{P}/Configuration',cfg))
make('S0')
REG=['Lubed - 2016-10-20 - {Jada Stevens} - Darsteller Fall','Lubed - 2016-10-20 - {Jada Stevens} - Niemand','Lubed - 2016-10-20 - {Jada Stevens} - Hashfall','Wake Up N Play - 2016-10-20 - {X} - Aliasfall','Zweitstudio - 2016-10-20 - {X} - Zweite Suche','Ohne Datum Genau','Ohne Datum Andere']
for t in REG:
    d='/b/T/'+t; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{t}.mkv'); open(f'{d}/{t}.nfo','w').write('<movie>\n  <title>'+t+'</title>\n</movie>\n')
os.makedirs('/b/ro/T'); lib('T'); scan(); out('erster Scan','S0','scan')
for i in sorted(items('T'),key=lambda i:i['Path']): print('REGEL',i['Path'].split('/')[-2],'->',i['Name'],i.get('ProviderIds'))
print('AUFGEHOBEN',[c('POST',f"/Items/{i['Id']}/Unmatch") for l,_,_ in L for i in items(l)])
scan(); out('nach Aufheben + Scan','P2','scan')
def ref(i,v): return c('POST',f'/Items/{i}/Refresh?Recursive=true&ImageRefreshMode=FullRefresh&MetadataRefreshMode=FullRefresh&ReplaceAllImages={v[2]}&RegenerateTrickplay=false&ReplaceAllMetadata={v[1]}')
for l,art,v in L: print('REF',l,ref(lid(l),v) if art=='Bibliothek' else [ref(i['Id'],v) for i in items(l)])
time.sleep(150)
for l,art,v in L: out('nachher',l,art+' '+v[0])
a={(l,f):open(n).read() for l,_,_ in L for f in K for n in [f'{R(f)}/{l}/{name(l,f)}/{name(l,f)}.nfo'] if os.path.exists(n)}
scan(); time.sleep(5); print('STABIL',all(open(f'{R(f)}/{l}/{name(l,f)}/{name(l,f)}.nfo').read()==x for (l,f),x in a.items()))
