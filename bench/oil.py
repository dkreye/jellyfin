exec(open('bench/dup.py').read().split("import json\n")[0])
import json
N=['Amateur. Oil. Latex. (2022)','Amateur. Oil. Latex. 2 (2022)']
for n in N: d=f'/b/oil/{n}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{n}.mkv')
F=['TheMovieDb','The Open Movie Database']
c('POST','/Library/VirtualFolders?name=oil&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/oil'}],'EnableRealtimeMonitor':False,'PreferredMetadataLanguage':'de','MetadataCountryCode':'DE','TypeOptions':[{'Type':'Movie','MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':[]}]}})
scan(); time.sleep(12)
def show(w):
    for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,ProviderIds,OriginalTitle')['Items']:
        if '/oil/' in i['Path']: print('OIL',w,i['Path'].split('/')[-1],'->',i['Name'],'|',i.get('OriginalTitle'),i.get('ProductionYear'),i['ProviderIds'],flush=True)
show('Scan')
ids=[i['Id'] for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items'] if '/oil/' in i['Path']]
for i in ids: c('POST',f'/Items/{i}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=false')
time.sleep(15); show('Fehlende')
for i in ids: c('POST',f'/Items/{i}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=true')
time.sleep(15); show('Ersetzen')
for n in ('Amateur. Oil. Latex.','Amateur Oil Latex'):
    r=c('POST','/Items/RemoteSearch/Movie',{'ItemId':ids[0],'SearchInfo':{'Name':n,'Year':2022,'MetadataLanguage':'de','MetadataCountryCode':'DE'}}); print('OIL Liste',n,[(i['Name'],i.get('ProductionYear'),i['ProviderIds'],i['SearchProviderName']) for i in r][:8] if isinstance(r,list) else r)
