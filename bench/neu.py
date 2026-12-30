exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
def lib(n,p): c('POST',f'/Library/VirtualFolders?name={n}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':p}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':TF,'ImageFetcherOrder':TF}]}})
n='Dabei. Oil. Latex. (2022)'
for a,b in (('/b/neu','/m/neu'),('/b/ro/neu','/ro/neu')): os.makedirs(f'{a}/{n}'); shutil.copy('/b/v.mkv',f'{a}/{n}/{n}.mkv')
os.makedirs('/b/nfoout/aktiv',exist_ok=True); lib('neu','/m/neu'); lib('roneu','/ro/neu'); scan(); time.sleep(15)
for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,People')['Items']:
    p=i['Path']; f=p.replace('/m/','/b/') if p.startswith('/m') else '/b/nfoout/aktiv'+p; f=f[:-3]+'nfo'
    print('NEU',p,i['Name'],[(x['Name'],x['Type']) for x in i['People']],'NFO',re.sub(r'\s+',' ',open(f).read()) if os.path.exists(f) else None,flush=True)
