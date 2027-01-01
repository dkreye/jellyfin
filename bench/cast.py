exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
n='Serial Fucker 2 (2002)'
for k,t in (('nfo','<movie>\n  <title>T</title>\n  <year>2002</year>\n  <imdbid>tt1119159</imdbid>\n</movie>\n'),('ohne',None),('kontrolle','<movie>\n  <title>Jaws</title>\n  <year>1975</year>\n  <imdbid>tt0073195</imdbid>\n</movie>\n')):
    d=f'/b/cast/{k}/{n if k!="kontrolle" else "Jaws (1975)"}'; os.makedirs(d); f=d+'/'+os.path.basename(d); shutil.copy('/b/v.mkv',f+'.mkv')
    if t: open(f+'.nfo','w').write(t)
def lib(name,F): c('POST',f'/Library/VirtualFolders?name={name}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/cast'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':False,'MetadataSavers':[],'PreferredMetadataLanguage':'de','MetadataCountryCode':'DE','TypeOptions':[{'Type':'Movie','MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':[],'ImageFetcherOrder':[]}]}})
def show(w):
    for i in sorted(c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,People,ProviderIds,Overview')['Items'],key=lambda i:i['Path']):
        print('CA',w,'|',i['Path'].split('/')[3],'|',i['Name'],i.get('ProductionYear'),i.get('ProviderIds'),'| Personen',len(i['People']),[(p['Name'],p['Type']) for p in i['People']][:16],flush=True)
OM=[p for p in c('GET','/Plugins') if 'OMDb' in p['Name']][0]['Id']; print('CA OMDb',c('GET',f'/Plugins/{OM}/Configuration')); print('CA TMDb',c('GET','/Plugins/'+[p for p in c('GET','/Plugins') if 'TMDb' in p['Name']][0]['Id']+'/Configuration'))
def crew(on): x=c('GET',f'/Plugins/{OM}/Configuration'); x['CastAndCrew']=on; c('POST',f'/Plugins/{OM}/Configuration',x)
def step(w,F,on):
    crew(on); lib('cast',F); scan(); time.sleep(12); show(w); c('DELETE','/Library/VirtualFolders?name=cast&refreshLibrary=false'); scan(); time.sleep(3)
step('nur TMDb',['TheMovieDb'],False); step('nur OMDb, Schalter aus',['The Open Movie Database'],False); step('nur OMDb, Schalter an',['The Open Movie Database'],True); step('beide, Schalter an',['TheMovieDb','The Open Movie Database'],True)
print('CA Suche',json.dumps(c('POST','/Items/RemoteSearch/Movie',{'SearchInfo':{'Name':'x','ProviderIds':{'Imdb':'tt1119159'}},'IncludeDisabledProviders':True}))[:900]); print('CA Suche Titel',json.dumps(c('POST','/Items/RemoteSearch/Movie',{'SearchInfo':{'Name':'Serial Fucker 2','Year':2002},'IncludeDisabledProviders':True}))[:1500]); print('CA fertig')
