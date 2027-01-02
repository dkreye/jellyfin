import re
exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
F=['TheMovieDb']; M={'Jaws (1975)':578,'Primer (2004)':14337,'Stalker (1979)':1398,'Coherence (2013)':220289}
for l in ('de','is','en'):
    for n,i in M.items():
        d=f'/b/sp{l}/{n}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{n}.mkv'); open(f'{d}/{n}.nfo','w').write(f'<movie>\n  <tmdbid>{i}</tmdbid>\n</movie>\n')
    s=f'/b/st{l}/Breaking Bad (2008)/Season 01'; os.makedirs(s); open(f'/b/st{l}/Breaking Bad (2008)/tvshow.nfo','w').write('<tvshow>\n  <tmdbid>1396</tmdbid>\n</tvshow>\n')
    for e in ('S01E01','S01E02-E03'): shutil.copy('/b/v.mkv',f'{s}/Breaking Bad {e}.mkv')
    for a,t,y in (('sp','movies',['Movie']),('st','tvshows',['Series','Season','Episode'])):
        c('POST',f'/Library/VirtualFolders?name={a}{l}&collectionType={t}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'PreferredMetadataLanguage':l,'MetadataCountryCode':'DE','PathInfos':[{'Path':f'/m/{a}{l}'}],'TypeOptions':[{'Type':x,'MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':[],'ImageFetcherOrder':[]} for x in y]}})
def show(w,lg):
    for d,_,fs in os.walk('/b'):
        for f in sorted(fs):
            if f.endswith('.nfo') and re.match(r'/b/s[pt]('+lg+')(/|$)',d):
                x=open(d+'/'+f).read(); print('SP',w,d.split('/')[2],f[:28],{t:(re.findall(f'<{t}>([^<]*)',x) or ['-'])[0][:60] for t in ('title','plot','tagline')},flush=True)
scan(); time.sleep(10); show('Scan','de|is|en')
# leerer Eintrag bleibt leer
n='/b/spis/Jaws (1975)/Jaws (1975).nfo'; x=open(n).read(); open(n,'w').write(re.sub(r'<plot>.*?</plot>','<plot></plot>',x,flags=re.S)); scan(); time.sleep(10)
i=[i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,Overview')['Items'] if '/spis/Jaws' in i['Path']][0]
c('POST',f"/Items/{i['Id']}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=FullRefresh&ReplaceAllMetadata=false&ReplaceAllImages=false"); time.sleep(8); x=c('GET',f"/Users/{U}/Items/{i['Id']}"); print('SP leer bleibt leer:',repr(x.get('Overview')),re.findall('<plot[^\n]*',open(n).read()))
print('SP fertig')
