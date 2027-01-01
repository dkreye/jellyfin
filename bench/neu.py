import re
exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
F=['TheMovieDb','The Open Movie Database']; X='Xqzwv Unbekannter Blorf'
def film(d,n,teile=('',)):
    os.makedirs(f'{d}/{n}')
    for t in teile: shutil.copy('/b/v.mkv',f'{d}/{n}/{n}{t}.mkv')
film('/b/neu',X+' (2011)'); film('/b/neu','Jaws (1975)'); film('/b/neu',X+' Zwei (2012)',(' - pt1',' - pt2')); film('/b/ro/neu',X+' Ro (2013)')
os.makedirs('/b/neu/Jaws (1975)/trailers'); shutil.copy('/b/v.mkv','/b/neu/Jaws (1975)/trailers/Trailer.mkv')
for s in ('/b/neutv/'+X+' Serie (2014)/Season 01','/b/neutv/Friends (1994)/Season 01'):
    os.makedirs(s); shutil.copy('/b/v.mkv',s+'/'+s.split('/')[3].split(' (')[0]+' S01E01.mkv')
def lib(n,t,paths,typen):
    c('POST',f'/Library/VirtualFolders?name={n}&collectionType={t}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':True,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'PreferredMetadataLanguage':'de','PathInfos':[{'Path':p} for p in paths],'TypeOptions':[{'Type':y,'MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':[],'ImageFetcherOrder':[]} for y in typen]}})
film('/b/neu',X+' Drei (2013) {edition-Lang}')
TS='/b/neutv/Boah (2025)'; os.makedirs(TS)
for t in ('pt1','pt2'): shutil.copy('/b/v.mkv',f'{TS}/Boah - S01E04 - Folge - {t}.mkv')
RS='/b/ro/neutv/Brav (2025)'; os.makedirs(RS)
for t in ('pt1','pt2'): shutil.copy('/b/v.mkv',f'{RS}/Brav - S01E04 - Folge - {t}.mkv')
lib('neu','movies',['/m/neu','/ro/neu'],['Movie']); lib('neutv','tvshows',['/m/neutv','/ro/neutv'],['Series','Season','Episode'])
M={}
def nfos(w):
    global M; N={}
    for r in ('/b/neu','/b/neutv','/b/ro','/b/nfoout'):
        for d,_,fs in os.walk(r):
            for f in fs:
                p=d+'/'+f
                if f.endswith('.nfo'): N[p]=os.stat(p).st_mtime_ns
                elif not f.endswith('.mkv'): print('NE Bild',w,p)
    for p in sorted(N):
        if M.get(p)!=N[p]: print('NE',w,'neu' if p not in M else 'geaendert',p.replace(X,'X'),re.findall(r'<(?:title|lockdata|tmdbid|year|sorttitle|season|episode)>[^<]*',open(p).read()),flush=True)
    print('NE',w,'Ende, NFO gesamt',len(N)); M=N
scan(); time.sleep(20); nfos('Scan 1'); scan(); time.sleep(10); nfos('Scan 2')
n=f'/b/neu/{X} (2011)/{X} (2011).nfo'
if os.path.exists(n):
    os.remove(n); M.pop(n); scan(); time.sleep(10); nfos('NFO geloescht, Scan')
    s=open(n).read(); open(n,'w').write(s.replace('</title>','</title>\n  <tmdbid>578</tmdbid>',1)); scan(); time.sleep(15); nfos('ID von Hand, Scan')
    for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items']:
        x=c('GET',f"/Users/{U}/Items/{i['Id']}"); print('NE Anzeige',x['Name'].replace(X,'X'),x.get('ProductionYear'),(x.get('Overview') or '-')[:25],len(x['People']),x['ProviderIds'])
import glob
for l in glob.glob('/b/**/log_*.log',recursive=True)+glob.glob('/b/**/*.log',recursive=True): print('NE Log',l,[x[:200] for x in open(l,errors='replace') if 'metadata saver' in x or 'DllNotFound' in x or 'EntryPoint' in x][:5])
print('NE fertig')
