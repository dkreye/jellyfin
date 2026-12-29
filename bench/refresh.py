import sys; sys.argv[2:3]=['x']+sys.argv[2:3]; exec(open('bench/plugin.py').read().split("up(); time.sleep(5)")[0])
import os,shutil,glob
up(); time.sleep(5)
for _ in range(40):
    if isinstance(c('GET','/Startup/User'),dict): break
    time.sleep(3)
c('POST','/Startup/Configuration',{'UICulture':'de','MetadataCountryCode':'DE','PreferredMetadataLanguage':'de'}); c('POST','/Startup/User',{'Name':'u','Password':'pw'}); c('POST','/Startup/Complete'); login()
F=[('Inception (2010)','FullRefresh',False,False),('Heat (1995)','FullRefresh',False,True),('Alien (1979)','FullRefresh',True,False),('Fargo (1996)','FullRefresh',True,True)]
def lab(f): return ('alle ersetzen' if f[2] else 'fehlende')+(' +Bilder' if f[3] else ' ohne Bilder')
def files(l,n): return sorted(os.path.relpath(x,f'/b/{l}/{n}') for x in glob.glob(f'/b/{l}/{n}/**',recursive=True) if os.path.isfile(x) and not x.endswith('.mkv'))
def scan():
    t=[t for t in c('GET','/ScheduledTasks') if t['Key']=='RefreshLibrary'][0]['Id']; c('POST','/ScheduledTasks/Running/'+t); time.sleep(3)
    while c('GET','/ScheduledTasks/'+t)['State']!='Idle': time.sleep(2)
    time.sleep(8)
ON=[{'Type':'Movie','MetadataFetchers':['TheMovieDb'],'ImageFetchers':['TheMovieDb','Embedded Image Extractor','Screen Grabber'],'MetadataFetcherOrder':['TheMovieDb'],'ImageFetcherOrder':['TheMovieDb','Embedded Image Extractor','Screen Grabber']}]
OFF=[{'Type':'Movie','MetadataFetchers':[],'ImageFetchers':['Screen Grabber'],'MetadataFetcherOrder':['TheMovieDb'],'ImageFetcherOrder':['TheMovieDb','Screen Grabber']}]
def opt(l,to,local): return {'Enabled':True,'PathInfos':[{'Path':'/m/'+l}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':local,'MetadataSavers':['Nfo'] if local else [],'TypeOptions':to}
def lib(l,to,local):
    for f in F: os.makedirs(f'/b/{l}/{f[0]}'); shutil.copy('/b/v.mkv',f'/b/{l}/{f[0]}/{f[0]}.mkv')
    print('LIB',l,c('POST',f'/Library/VirtualFolders?name={l}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':opt(l,to,local)}))
def change(l,to,local):
    i=[v['ItemId'] for v in c('GET','/Library/VirtualFolders') if v['Name']==l][0]; print('OPT',l,c('POST','/Library/VirtualFolders/LibraryOptions',{'Id':i,'LibraryOptions':opt(l,to,local)}))
def item(l,n):
    for i in c('GET','/Items?Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items']:
        if i['Path'].startswith(f'/m/{l}/{n}/'): return i
def imgs(l,n): return sorted((i['ImageType'],i['Path'].replace(f'/m/{l}/{n}/','')[:14]) for i in c('GET',f"/Items/{item(l,n)['Id']}/Images"))
def refresh(l):
    for f in F: c('POST',f"/Items/{item(l,f[0])['Id']}/Refresh?Recursive=true&ImageRefreshMode={f[1]}&MetadataRefreshMode={f[1]}&ReplaceAllImages={f[3]}&RegenerateTrickplay=false&ReplaceAllMetadata={f[2]}")
    time.sleep(40)
def out(l,w):
    for f in F: print('ERG',l,w,'|',lab(f),'|',files(l,f[0]),'|',imgs(l,f[0]))
lib('A',ON,True); lib('B',OFF,True); lib('C',ON,False); lib('D',ON,True); scan()
for l in 'ABCD': out(l,'vorher')
# A: files deleted by hand
for f in F:
    for x in files('A',f[0]):
        if x.endswith('.nfo') or 'poster' in x or 'logo' in x: os.remove(f'/b/A/{f[0]}/{x}')
change('B',ON,True); change('C',ON,True)
# D: an NFO kept by hand
D={}
for f in F:
    p=glob.glob(f'/b/D/{f[0]}/*.nfo')[0]; open(p,'w').write('<movie>\n  <title>Von Hand</title>\n  <tmdbid>'+item('D',f[0]).get('ProviderIds',{}).get('Tmdb','')+'</tmdbid>\n</movie>\n'); os.utime(p,(1e9,1e9)); D[p]=open(p).read()
for l in 'ABCD': refresh(l); out(l,'nachher')
for p in D: print('NFO',p,open(p).read()==D[p],os.path.getmtime(p)==1e9)
