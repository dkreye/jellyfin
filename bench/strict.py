exec(open('bench/dup.py').read().split("import json\n")[0])
import json,subprocess
def film(n,f=None,nfo=None,lib='Filme'):
    d=f'/b/ro/{lib}/{n}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{f or n}.mkv')
    if nfo is not None: open(f'{d}/{f or n}.nfo','w').write('<movie>\n  <title>'+(f or n)+'</title>\n'+nfo+'</movie>\n')
R='  <userrating>8</userrating>\n'
film('Sorcerer (1977)','Atemlos vor Angst (1977)',R); film('Erfundener Titel Xyzzy (2003)',None,''); film('Casablanca (1999)',None,''); film('Casablanca (1942)',None,'  <unmatched>true</unmatched>\n'); film('Titanic Unbekannt (1997)',None,'')
film('Metropolis (1927)',None,''); film('Eigener Film (2001)',None,''); film('Alien - Covenant (2017)',None,None); film('The Matrix',None,''); film('Der Weisse Hai (1975)',None,''); film('Jaws (1975)','Der weiße Hai (1975)','')
os.makedirs('/b/ro/Zwei'); open('/b/ro/Zwei/Sorcerer (1977).link','w').write('../Filme/Sorcerer (1977)')
for s in ('Babylon Berlin','Dark','Erfundene Serie Xyzzy'):
    d=f'/b/ro/Serien/{s}/Season 01'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{s} S01E01.mkv'); open(f'/b/ro/Serien/{s}/tvshow.nfo','w').write(f'<tvshow>\n  <title>{s}</title>\n</tvshow>\n')
TO=[{'Type':x,'MetadataFetchers':['TheMovieDb','The Open Movie Database'],'MetadataFetcherOrder':['TheMovieDb','The Open Movie Database'],'ImageFetchers':[]} for x in ('Movie','Series','Season','Episode')]
for n,ty in (('Filme','movies'),('Zwei','movies'),('Serien','tvshows')): print('ST LIB',c('POST',f'/Library/VirtualFolders?name={n}&collectionType={ty}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/ro/'+n}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':TO}}))
def items(): return {(i['Path'].split('/ro/')+[i['Path']])[1]:i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie,Series&Fields=Path,ProviderIds,Overview&SortBy=SortName')['Items']}
def out(w):
    for p,i in sorted(items().items()): print('ST',w,'|',p,'|',i['Name'],{k:v for k,v in i['ProviderIds'].items()},'gesperrt' if i.get('IsUnmatched') else '','Text' if i.get('Overview') else '-')
def find(p): return [i for k,i in items().items() if k.startswith(p)][0]
def lib(n): return [x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']==n][0]
def full(i,alles,w=25): c('POST',f'/Items/{i}/Refresh?Recursive=true&ImageRefreshMode=FullRefresh&MetadataRefreshMode=FullRefresh&ReplaceAllMetadata={alles}'); time.sleep(w)
c('POST','/Auth/Keys?app=ds'); K=c('GET','/Auth/Keys')['Items'][0]['AccessToken']
def sh(*a):
    s=open('ds/nfo-ids.sh').read().replace('http://localhost:9096',B).replace('HIER_API_SCHLUESSEL_EINTRAGEN',K).replace('MEDIA_JELLYFIN="/media"','MEDIA_JELLYFIN="/ro"').replace('/volume1/data/media','/b/ro'); open('/tmp/x.sh','w').write(s)
    r=subprocess.run(['bash','/tmp/x.sh',*a],capture_output=True,text=True); print('ST SKRIPT',a,r.returncode)
    for z in (r.stdout+r.stderr).splitlines(): print('ST    ',z)
scan(); out('Scan')
F='/b/ro/Filme/'
print('ST Unmatch',c('POST',f"/Items/{find('Filme/Metropolis')['Id']}/Unmatch"))
print('ST Apply',c('POST',f"/Items/RemoteSearch/Apply/{find('Filme/Eigener')['Id']}?replaceAllImages=false",{'Name':'Fight Club','ProviderIds':{'Tmdb':'550'},'SearchProviderName':'TheMovieDb'}))
full(lib('Filme'),'false'); full(lib('Filme'),'true'); out('Aktualisiert')
sh(); sh('--write'); time.sleep(20)
x=open(F+'Casablanca (1942)/Casablanca (1942).nfo').read(); open(F+'Casablanca (1942)/Casablanca (1942).nfo','w').write(x.replace('  <unmatched>true</unmatched>\n',''))
p=F+'Erfundener Titel Xyzzy (2003)/Erfundener Titel Xyzzy (2003).nfo'; x=open(p).read(); open(p,'w').write(x.replace('</movie>','  <tmdbid>11</tmdbid>\n</movie>'))
os.utime(p,(time.time()+180,)*2); os.utime(F+'Casablanca (1942)/Casablanca (1942).nfo',(time.time()+180,)*2); scan(); time.sleep(15); out('Sperre weg, ID von Hand')
sh('--write'); time.sleep(30); sh('--write'); time.sleep(20); scan(); out('Ende'); sh(); os.system("sed -i 's,=./ro.,=/falsch,' /tmp/x.sh"); print('ST FALSCH',subprocess.run(['bash','/tmp/x.sh'],capture_output=True,text=True).stderr)
for n in ('Sorcerer (1977)/Atemlos vor Angst (1977)','Casablanca (1942)/Casablanca (1942)'): print('ST NFO',repr(open(F+n+'.nfo').read()))
print('ST NFO',repr(open('/b/ro/Serien/Babylon Berlin/tvshow.nfo').read()))
