import sys; sys.argv[2:3]=['x']+sys.argv[2:3]; exec(open('bench/plugin.py').read().split("up(); time.sleep(5)")[0]); M=sys.argv[3]
import os,shutil,glob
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
        for f in ('eins','zwei','nfo'):
            d=f'/b/{l}/{l}-{f}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{l}-{f}.mkv')
            if f=='nfo': open(f'{d}/{l}-{f}.nfo','w').write(f'<movie>\n  <title>Hand {l}</title>\n</movie>\n')
        r=c('POST',f'/Library/VirtualFolders?name={l}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+l}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':['ThePornDB'],'ImageFetcherOrder':['ThePornDB']}]}})
        if r!=204: print('LIB',r)
def lid(l): return [x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']==l][0]
def out(w):
    for l,art,v in L:
        f=lambda m: len(c('GET',f'/Items?userId={U}&ParentId={lid(l)}&Recursive=true&IncludeItemTypes=Movie&isMatched={m}')['Items'])
        print('ERG',w,'|',art,'|',v[0],'| zugeordnet',f('true'),'nicht',f('false'),'|',[sorted(os.path.basename(x) for x in glob.glob(f'/b/{l}/{l}-{n}/*') if not x.endswith('.mkv')) for n in ('eins','nfo')],repr(open(f'/b/{l}/{l}-nfo/{l}-nfo.nfo').read())[:60])
scan(); out('vorher')
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; cfg=c('GET',f'/Plugins/{P}/Configuration'); cfg['MetadataAPIToken']='test'; print('TOKEN',c('POST',f'/Plugins/{P}/Configuration',cfg))
scan(); out('scan')
def ref(i,v): return c('POST',f'/Items/{i}/Refresh?Recursive=true&ImageRefreshMode=FullRefresh&MetadataRefreshMode=FullRefresh&ReplaceAllImages={v[2]}&RegenerateTrickplay=false&ReplaceAllMetadata={v[1]}')
for l,art,v in L:
    if art=='Bibliothek': print('REF',l,ref(lid(l),v))
    else: print('REF',l,[ref(i['Id'],v) for i in c('GET',f'/Items?userId={U}&ParentId={lid(l)}&Recursive=true&IncludeItemTypes=Movie')['Items']])
time.sleep(150); out('nachher')
