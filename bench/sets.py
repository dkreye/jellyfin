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

P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; cfg=c('GET',f'/Plugins/{P}/Configuration'); cfg['MetadataAPIToken']='test'; print('TOKEN',c('POST',f'/Plugins/{P}/Configuration',cfg),'CollectionMinSize' in cfg)
S=lambda *n: ''.join('  <set'+(f' tmdbcolid="{i}"' if i else '')+f'>\n    <name>{x}</name>\n  </set>\n' for x,i in n)
F={'c1':None,'c2':S(('Favoriten','')),'c3':'  <theporndbid>scenes/fest-c3</theporndbid>\n'+S(('Lubed','1110272'),('Lubed','')),'c4':'  <theporndbid>scenes/zweit-c4</theporndbid>\n','c5':'  <theporndbid>scenes/fest-c5</theporndbid>\n','c6':'  <theporndbid>scenes/fest-c6</theporndbid>\n'+S(('Allein',''))}
R=lambda k: '/b/ro' if k=='c5' else '/b'
N=lambda k: 'Lubed - 2016-10-20 - {Jada Stevens} - Oiled in the Gym S0'+{'c1':'ca','c2':'cb'}.get(k,k)
nfo=lambda k: f'{R(k)}/C/{N(k)}/{N(k)}.nfo'
for k,x in F.items():
    os.makedirs(f'{R(k)}/C/{N(k)}'); shutil.copy('/b/v.mkv',f'{R(k)}/C/{N(k)}/{N(k)}.mkv')
    if x is not None: open(nfo(k),'w').write('<movie>\n  <title>Hand</title>\n'+x+'</movie>\n')
print('LIB',c('POST','/Library/VirtualFolders?name=C&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/C'},{'Path':'/ro/C'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':[],'ImageFetcherOrder':[]}]}}))
L=[x for x in c('GET','/Library/VirtualFolders') if x['Name']=='C'][0]; lid=L['ItemId']; print('MINSIZE',L['LibraryOptions'].get('MinCollectionSize'))
def ids(): return {i['Path'].split('/')[-2]:i['Id'] for i in c('GET',f'/Items?userId={U}&ParentId={lid}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items']}
def show2(w):
    for k in F: print('SET',w,'|',k,'|',re.findall(r'<set[ >].*?</set>',re.sub(r'\s+',' ',open(nfo(k)).read()) if os.path.exists(nfo(k)) else ''),re.findall(r'<theporndbid>(.*?)<',open(nfo(k)).read()) if os.path.exists(nfo(k)) else '-')
def cols(w):
    for b in c('GET',f'/Items?userId={U}&IncludeItemTypes=BoxSet&Recursive=true')['Items']: print('COL',w,'|',b['Name'],'|',sorted(i['Path'].split('/')[-2][-4:] for i in c('GET',f"/Items?userId={U}&ParentId={b['Id']}&Fields=Path")['Items']))
def ref(i,all): r=c('POST',f'/Items/{i}/Refresh?Recursive=true&ImageRefreshMode=FullRefresh&MetadataRefreshMode=FullRefresh&ReplaceAllImages=false&ReplaceAllMetadata={all}'); time.sleep(8); return r
scan(); show2('1 Scan'); cols('1 Scan')
I=ids()
x=open(nfo('c6')).read(); open(nfo('c6'),'w').write(re.sub(r'\s*<set>\s*<name>Lubed</name>\s*</set>','',x)); print('REF',ref(I[N('c6')],'false')); show2('2 einzeln aktualisiert')
print('FIX',c('POST',f"/Items/RemoteSearch/Apply/{I[N('c2')]}?replaceAllImages=false",{'Name':'x','ProviderIds':{'ThePornDB':'scenes/zweit-neu'}})); time.sleep(3); show2('3 Fix nach Zweitstudio'); scan(); cols('3 danach')
print('AUF',c('POST',f"/Items/{I[N('c2')]}/Unmatch")); time.sleep(3); show2('4 aufgehoben'); scan(); cols('4 danach')
print('REF',ref(lid,'true')); time.sleep(20); show2('5 Bibliothek alle ersetzen'); cols('5 danach')
a={k:open(nfo(k)).read() for k in F}; scan(); print('STABIL',all(open(nfo(k)).read()==v for k,v in a.items()))

def size(n): L=[x for x in c('GET','/Library/VirtualFolders') if x['Name']=='C'][0]; o=L['LibraryOptions']; o['MinCollectionSize']=n; print('SIZE',n,c('POST','/Library/VirtualFolders/LibraryOptions',{'Id':lid,'LibraryOptions':o})); scan(); cols(f'Mindestgroesse {n}')
print('HAND',c('POST',f"/Collections?name=Handgemacht&ids={I[N('c1')]}")); size(1); size(2); size(50); size(2)
