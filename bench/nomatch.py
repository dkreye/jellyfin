exec(open('bench/dup.py').read().split("import json\n")[0])
import json
N=('Metropolis (1927)','Casablanca (1942)','Alt (2001)')
for n in N:
    d=f'/b/neu/{n}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{n}.mkv')
ALT='<movie>\n  <title>Alt</title>\n</movie>\n'; open('/b/neu/Alt (2001)/Alt (2001).nfo','w').write(ALT)
s='/b/neus/Dark (2017)/Season 01'; os.makedirs(s); shutil.copy('/b/v.mkv',s+'/Dark S01E01.mkv'); os.system('chmod -R 777 /b/neu /b/neus')
TO=[{'Type':x,'MetadataFetchers':['TheMovieDb'],'MetadataFetcherOrder':['TheMovieDb'],'ImageFetchers':[]} for x in ('Movie','Series','Season','Episode')]
for n,ty in (('neu','movies'),('neus','tvshows')): print('NM LIB',c('POST',f'/Library/VirtualFolders?name={n}&collectionType={ty}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+n}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':TO}}))
def items(): return {i['Path'].split('/')[-1] if i['Type']=='Series' else i['Path'].split('/')[-2]:i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie,Series&Fields=Path,ProviderIds,Overview')['Items'] if '/m/neu' in i['Path']}
def out(w):
    for p,i in sorted(items().items()): print('NM',w,'|',p,'|',i['Name'],i['ProviderIds'].get('Tmdb'),'gesperrt' if i.get('IsUnmatched') else 'frei')
    for p in sorted(glob.glob('/b/neu*/**/*.nfo',recursive=True)): print('NM   NFO',p[3:],re.findall(r'\n.*nomatch.*',open(p).read()))
M='/b/neu/Metropolis (1927)/Metropolis (1927).nfo'; t=[180]
def sett(a,b): x=open(M).read(); assert a in x; open(M,'w').write(x.replace(a,b)); os.utime(M,(time.time()+t[0],)*2); t[0]+=180
scan(); time.sleep(10); out('Neu'); print('NM Alt unveraendert',open('/b/neu/Alt (2001)/Alt (2001).nfo').read()==ALT)
sett('<nomatch>false','<nomatch>true'); scan(); time.sleep(5); out('von Hand true')
sett('<nomatch>true','<nomatch>false'); scan(); time.sleep(10); out('von Hand false')
i=items()['Casablanca (1942)']['Id']; print('NM Unmatch',c('POST',f'/Items/{i}/Unmatch')); out('Zuordnung aufgehoben')
print('NM Apply',c('POST',f'/Items/RemoteSearch/Apply/{i}?replaceAllImages=false',{'Name':'Casablanca','ProviderIds':{'Tmdb':'289'},'SearchProviderName':'TheMovieDb'})); out('Identifiziert')
