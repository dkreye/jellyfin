exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]; print('ZW Plugin',P['Version'],P['Status']); P=P['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
def film(n): d=f'/b/tw/{n}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{n}.mkv')
for k,s in (('A','Analized'),('B','Analized'),('C','Analized'),('D','Fremde Site'),('E','Teenage Anal Sluts'),('F','Analized')): film(f'{s} - 2017-01-04 - {{Riley Nixon, Tommy Pistol}} - Zwilling {k} Wants Something')
film('Zwilling G Ohne Datum')
for k in ('T1a','T3b'): film('Lubed - 2016-10-20 - {Crystal Rae} - Oiled In The Gym! '+k)
c('POST','/Library/VirtualFolders?name=tw&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/tw'}],'EnableRealtimeMonitor':False,'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':[],'ImageFetcherOrder':[]}]}}); scan(); time.sleep(10)
for i in sorted(c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,ProviderIds,Studios')['Items'],key=lambda i:i['Path']): print('ZW',i['Path'].split('/')[-1][:30],i['Path'][-24:-4],'|',i['Name'],'|',list(i['ProviderIds'].values()),[s['Name'] for s in i['Studios']])
f=c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie')['Items'][0]['Id']
for n in ('Analized - 2017-01-04 - - Zwilling A Wants Something','Teenage Anal Sluts - 2017-01-04 - - Zwilling A Wants Something','Anderswo - 2019-02-03 - - Niemand kennt das','jav Studio - 2018-05-06 - - Echter Film','movies Studio - 2018-05-06 - - Echter Film','Zwilling A Wants Something','ABC-123'):
    r=c('POST','/Items/RemoteSearch/Movie',{'ItemId':f,'SearchInfo':{'Name':n}}); print('ZW Suche',n,'->',[(i['Name'],i['SearchProviderName'][10:]) for i in r] if isinstance(r,list) else r)

def lege(p): os.makedirs(os.path.dirname(p),exist_ok=True); shutil.copy('/b/v.mkv',p)
for w in ('Amateur','Hasch','Dabei'):
    n=f'{w}. Oil. Latex. (2022)'; lege(f'/b/oel/{n}/{n}.mkv'); lege(f'/b/flach/{n}.mkv')
n='Amateur. Oil. Latex. 2 (2022)'; lege(f'/b/oel/{n}/{n}.mkv'); lege(f'/b/flach/{n}.mkv')
for l in ('oel','flach'): c('POST',f'/Library/VirtualFolders?name={l}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+l}],'EnableRealtimeMonitor':False,'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':[],'ImageFetcherOrder':[]}]}})
def oel(w):
    r=[i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,ProviderIds')['Items'] if 'Latex' in i['Path']]
    for i in sorted(r,key=lambda i:i['Path']): print('ZW OEL',w,i['Path'],'->',i['Name'],list(i['ProviderIds'].values()),flush=True)
    return {i['Path']:i['Id'] for i in r}
scan(); time.sleep(10); I=oel('Scan')
f=I['/m/flach/Amateur. Oil. Latex. (2022).mkv']; x=c('GET',f'/Users/{U}/Items/{f}'); x.update(Name='Amateur. Oil. Latex. 2'); c('POST',f'/Items/{f}',x)
c('POST',f'/Items/{f}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=false'); time.sleep(8); oel('alter Titel, Fehlende')
for n in ('Amateur. Oil. Latex.','Amateur. Oil. Latex. 2','Amateur Oil Latex 3','Dabei. Oil. Latex.','Hasch. Oil. Latex.'):
    r=c('POST','/Items/RemoteSearch/Movie',{'ItemId':f,'SearchInfo':{'Name':n,'Year':2022}}); print('ZW OEL Suche',n,'->',[i['Name'] for i in r] if isinstance(r,list) else r)
