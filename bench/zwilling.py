exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]; print('ZW Plugin',P['Version'],P['Status']); P=P['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
for p in c('GET','/Plugins'):
    if p['Name']=='TMDb': x=c('GET',f"/Plugins/{p['Id']}/Configuration"); print('ZW TMDb Erwachsene vorher',x.get('IncludeAdult')); x['IncludeAdult']=True; c('POST',f"/Plugins/{p['Id']}/Configuration",x); print('ZW TMDb Erwachsene',c('GET',f"/Plugins/{p['Id']}/Configuration").get('IncludeAdult'))
def lege(p): os.makedirs(os.path.dirname(p),exist_ok=True); shutil.copy('/b/v.mkv',p)
N=('Anal. Oil. Latex. (2022)','Anal. Oil. Latex. 2 (2022)','Amateur. Oil. Latex. (2022)','Amateur. Oil. Latex. 2 (2022)')
L={'tpdb':TF,'tmdb':['TheMovieDb'],'omdb':['The Open Movie Database'],'flach':['TheMovieDb','The Open Movie Database']+TF}
for l,F in L.items():
    for n in N: lege(f'/b/x{l}/{n}.mkv' if l=='flach' else f'/b/x{l}/{n}/{n}.mkv')
    c('POST',f'/Library/VirtualFolders?name=x{l}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/x'+l}],'EnableRealtimeMonitor':False,'PreferredMetadataLanguage':'de','MetadataCountryCode':'DE','TypeOptions':[{'Type':'Movie','MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':[],'ImageFetcherOrder':[]}]}})
def oel(w):
    r=[i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,ProviderIds')['Items'] if 'Latex' in i['Path']]
    for i in sorted(r,key=lambda i:i['Path']): print('ZW',w,i['Path'][3:].split('/')[0],'|',i['Path'].split('/')[-1],'->',i['Name'],i.get('ProductionYear'),i['ProviderIds'],flush=True)
    return {i['Path']:i['Id'] for i in r}
scan(); time.sleep(20); I=oel('Scan')
for i in I.values(): c('POST',f'/Items/{i}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=false')
time.sleep(25); oel('Fehlende')
f=list(I.values())[0]
for n in ('Anal. Oil. Latex.','Anal. Oil. Latex. 2','Anal.Oil.Latex.','Anal.Oil.Latex. 2','Amateur. Oil. Latex.','Amateur. Oil. Latex. 2'):
    for y in (2022,None):
        r=c('POST','/Items/RemoteSearch/Movie',{'ItemId':f,'IncludeDisabledProviders':True,'SearchInfo':{'Name':n,'Year':y,'MetadataLanguage':'de','MetadataCountryCode':'DE'}}); print('ZW Suche',n,y,'->',[(i['Name'],i.get('ProductionYear'),i['ProviderIds']) for i in r if 'ThePornDB' not in i['SearchProviderName']][:9] if isinstance(r,list) else r)
