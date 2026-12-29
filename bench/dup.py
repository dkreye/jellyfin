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

import json
def v(p): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); shutil.copy('/b/v.mkv','/b/'+p)
v('Filme/Zwei (2000)/Zwei (2000) - 1080p.mkv'); v('Filme/Zwei (2000)/Zwei (2000) - 4K.mkv'); v('Filme/Eins (2001)/Eins (2001).mkv')
v('Filme/Editionen (2002)/Editionen (2002) {edition-Kino}.mkv'); v("Filme/Editionen (2002)/Editionen (2002) {edition-Lang}.mkv")
v('Serien/Doppelt/Season 01/Doppelt S01E01 - 1080p.mkv'); v('Serien/Doppelt/Season 01/Doppelt S01E01 - 4K.mkv'); v('Serien/Doppelt/Season 01/Doppelt S01E02.mkv'); v('Serien/Einfach/Season 01/Einfach S01E01.mkv')
for n,ty in (('Filme','movies'),('Serien','tvshows')): print('LIB',c('POST',f'/Library/VirtualFolders?name={n}&collectionType={ty}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+n}],'EnableRealtimeMonitor':False,'TypeOptions':[{'Type':x,'MetadataFetchers':[],'ImageFetchers':[]} for x in ('Movie','Series','Season','Episode')]}}))
scan()
for k in ('Movie','Series','Episode'):
    for q in ('','true','false'): print('DUP',k,q or '-',[(x['Name'],x.get('MediaSourceCount',1)) for x in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes={k}&Fields=MediaSourceCount&SortBy=SortName'+(f'&hasMultipleVersions={q}' if q else ''))['Items']])
print('DUP Filme',[x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']=='Filme'][0]); open('/b/lib','w').write([x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']=='Filme'][0])
