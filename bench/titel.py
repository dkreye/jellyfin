exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']
def cfg(**k): x=c('GET',f'/Plugins/{P}/Configuration'); print('TIT vorher',{i:x.get(i) for i in ('UseCustomTitle','CustomTitle','CustomTitleMovie','CustomTitleJAV')}); x.update(MetadataAPIToken='test',**k); print('TIT gespeichert',c('POST',f'/Plugins/{P}/Configuration',x))
def make(l):
    for t in ('scenes','movies','jav'):
        n=f'Datei {l} {t}'; d=f'/b/{l}/{n}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{n}.mkv'); open(f'{d}/{n}.nfo','w').write(f'<movie>\n  <theporndbid>{t}/{"ohne" if l=="T4" else "fest"}-{l}{t}</theporndbid>\n</movie>\n')
    c('POST',f'/Library/VirtualFolders?name={l}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+l}],'EnableRealtimeMonitor':False,'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':[],'ImageFetcherOrder':[]}]}}); scan()
    for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items']:
        if f'/{l}/' in i['Path']: print('TIT',l,'|',i['Path'].split(' ')[-1],'|',i['Name'])
x=c('GET',f'/Plugins/{P}/Configuration'); print('TIT Einstellungen',len(x),sorted(x))
cfg(UseCustomTitle=True); make('T1')
cfg(CustomTitle='{title} ({actors}) {release_date}',CustomTitleMovie='',CustomTitleJAV='{studios}: {title}'); make('T2')
for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=People,Genres')['Items'][:1]: print('TIT Personen',[(p['Name'],p['Type']) for p in i['People']],i['Genres'])
q=urllib.request.urlopen(B+'/web/ConfigurationPage?name=ThePornDB').read().decode(); print('TIT Seite',len(q),q.count('fieldDescription'),'Unmatched' in q)
