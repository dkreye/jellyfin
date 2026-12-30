exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]; print('ZW Plugin',P['Version'],P['Status']); P=P['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
def film(n): d=f'/b/tw/{n}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{n}.mkv')
for k,s in (('A','Analized'),('B','Analized'),('C','Analized'),('D','Fremde Site'),('E','Teenage Anal Sluts'),('F','Analized')): film(f'{s} - 2017-01-04 - {{Riley Nixon, Tommy Pistol}} - Zwilling {k} Wants Something')
film('Zwilling G Ohne Datum')
for k in ('T1a','T3b'): film('Lubed - 2016-10-20 - {Crystal Rae} - Oiled In The Gym! '+k)
c('POST','/Library/VirtualFolders?name=tw&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/tw'}],'EnableRealtimeMonitor':False,'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':[],'ImageFetcherOrder':[]}]}}); scan(); time.sleep(10)
for i in sorted(c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,ProviderIds,Studios')['Items'],key=lambda i:i['Path']): print('ZW',i['Path'].split('/')[-1][:30],i['Path'][-24:-4],'|',i['Name'],'|',list(i['ProviderIds'].values()),[s['Name'] for s in i['Studios']])
f=[i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items'] if 'Zwilling A' in i['Path']][0]['Id']
def such(**k): return c('POST','/Items/RemoteSearch/Movie',{'ItemId':f,'SearchInfo':k})
for o in ('Default','DistanceByTitle'):
    x=c('GET',f'/Plugins/{P}/Configuration'); x['OrderStyle']=o; c('POST',f'/Plugins/{P}/Configuration',x); r=such(Name='Zwilling A'); print('ZW Liste',o,[(i['Name'],i['ProviderIds'],i.get('ProductionYear')) for i in r] if isinstance(r,list) else r)
r=such(Name='x',ProviderIds={'ThePornDB':'scenes/teenageanalsluts-A'}); print('ZW per ID',[i['Name'] for i in r])
a=[i for i in r if 'Teenage' in i['Name']][0]; print('ZW Apply',c('POST',f'/Items/RemoteSearch/Apply/{f}?replaceAllImages=false',a)); i=c('GET',f'/Users/{U}/Items/{f}'); print('ZW danach',i['Name'],i['ProviderIds'],[s['Name'] for s in i['Studios']])
x=c('GET',f'/Plugins/{P}/Configuration'); x['OrderStyle']='Default'; c('POST',f'/Plugins/{P}/Configuration',x)
for k in 'ABCDEF':
    for s in ('Analized','Teenage Anal Sluts'):
        n=f'{s} - 2017-01-04 - - Zwilling {k} Wants Something'; r=such(Name=n); print('ZW Identifizieren',n,'->',[i['Name'] for i in r] if isinstance(r,list) else r)
print('ZW nur Titel',[i['Name'] for i in such(Name='Zwilling A Wants Something')])
