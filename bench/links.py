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

import urllib.parse,hashlib
def w(p,x=''): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); open('/b/'+p,'w').write(x)
def v(p): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); shutil.copy('/b/v.mkv','/b/'+p)
NF=lambda t: '<movie>\n  <title>'+t+'</title>\n</movie>\n'
v('Filme/Kinofilm (2000)/Kinofilm (2000).mkv'); w('Filme/Kinofilm (2000)/Kinofilm (2000).nfo',NF('Kinofilm')); w('Filme/Kinofilm (2000)/Kinofilm (2000).de.srt','1\n00:00:01,000 --> 00:00:02,000\nHallo\n')
v('Filme/Doku (2010)/Doku (2010).mkv'); w('Filme/Doku (2010)/Doku (2010).nfo',NF('Doku'))
v('Filme/Einzeln (2005).mkv'); w('Filme/Einzeln (2005).nfo',NF('Einzeln Original'))
w('Filme/Kinofilm (2000)/featurettes/Die Doku.mkv.link','Doku (2010).mkv\n')
w('Zweite/Kinofilm (2000).link'); w('Zweite/Einzeln (2005).mkv.link'); w('Zweite/Fehlt.link','gibt es nicht'); w('Zweite/Relativ.link','../Filme/Doku (2010)')
def lib(n):
    TO=[{'Type':'Movie','MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':['Screen Grabber'],'ImageFetcherOrder':['Screen Grabber']}]
    print('LIB',n,c('POST',f'/Library/VirtualFolders?name={n}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+n}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':TO}}))
lib('Filme'); lib('Zweite')
def lid(n): return [x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']==n][0]
def items(n): return c('GET',f'/Items?userId={U}&ParentId={lid(n)}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,MediaSources,MediaStreams&SortBy=Path')['Items']
def raw(p,n=None):
    r=urllib.request.Request(B+p,headers={'Authorization':f'MediaBrowser Client="t", Device="t", DeviceId="t", Version="1", Token="{T}"'})
    try:
        with urllib.request.urlopen(r,timeout=90) as x: return x.status,len(x.read(n) if n else x.read())
    except urllib.error.HTTPError as e: return e.code,e.read()[:150]
def show2(wo):
    for n in ('Filme','Zweite'):
        for i in items(n):
            print('ITEM',wo,'|',n,'|',i['Name'],'|',i['Path'],'|',i['Id'][:6],'|',i.get('RunTimeTicks'),[s['Type']+(':'+s.get('Language','') if s['Type']=='Subtitle' else '') for s in i.get('MediaStreams',[])],i['ImageTags'].keys(),i['MediaSources'][0]['Path'])
            for e in c('GET',f"/Items/{i['Id']}/SpecialFeatures?userId={U}"): print('EXTRA',wo,'|',n,'|',i['Name'],'|',e['Name'],'|',e.get('ExtraType'),e.get('RunTimeTicks'),raw(f"/Videos/{e['Id']}/stream?static=true"))
def tree(wo):
    for n in ('Filme','Zweite'): print('BAUM',wo,n,sorted(os.path.relpath(os.path.join(d,f),'/b/'+n) for d,_,fs in os.walk('/b/'+n) for f in fs))
size=os.path.getsize('/b/v.mkv'); print('GROESSE',size)
scan(); show2('1'); tree('1')
for i in items('Zweite'):
    I=i['Id']; print('PLAY',i['Name'],'| direkt',raw(f'/Videos/{I}/stream?static=true')==(200,size),'| Download',raw(f'/Items/{I}/Download')==(200,size),'| Datei',raw(f'/Items/{I}/File')==(200,size),'| umgewandelt',raw(f'/Videos/{I}/stream.ts?videoCodec=h264&audioCodec=aac&maxHeight=180&videoBitRate=200000&mediaSourceId={I}',5000),'| Untertitel',[raw(f"/Videos/{I}/{I}/Subtitles/{s['Index']}/0/Stream.vtt") for s in i['MediaStreams'] if s['Type']=='Subtitle'])
os.makedirs('/b/Filme/K'); shutil.move('/b/Filme/Kinofilm (2000)','/b/Filme/K/Kinofilm (2000)'); scan(); show2('2 verschoben')
before={i['Path']:i['Id'] for i in items('Zweite')}; scan(); print('STABIL',before=={i['Path']:i['Id'] for i in items('Zweite')})
k=[i for i in items('Filme') if i['Name']=='Kinofilm'][0]
for e in c('GET',f"/Items/{k['Id']}/SpecialFeatures?userId={U}"): print('DEL Extra',c('DELETE','/Items/'+e['Id']))
for i in items('Zweite'): print('DEL',i['Name'],c('DELETE','/Items/'+i['Id']))
tree('3 geloescht'); scan(); show2('4')
print('DATEN',os.popen('docker exec jf sh -c "ls -lR /config/data/links | head -40"').read().replace('\n','\nDATEN '))
