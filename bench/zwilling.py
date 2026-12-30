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
