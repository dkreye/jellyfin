exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
def lib(n,p): c('POST',f'/Library/VirtualFolders?name={n}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':p}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':['ThePornDB'],'ImageFetcherOrder':['ThePornDB']}]}})
for n in ('Dabei. Oil. Latex. (2022)','Anal. Oil. Latex. (2022)'): os.makedirs(f'/b/neu/{n}'); shutil.copy('/b/v.mkv',f'/b/neu/{n}/{n}.mkv')
os.makedirs('/b/nfoout/aktiv',exist_ok=True); lib('neu','/m/neu'); scan(); time.sleep(15)
for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,People')['Items']:
    p=i['Path']; f=p.replace('/m/','/b/') if p.startswith('/m') else '/b/nfoout/aktiv'+p; f=f[:-3]+'nfo'
    print('NEU',p,i['Name'],[(x['Name'],x['Type']) for x in i['People']],'BILDER',sorted(os.path.basename(z) for z in glob.glob(glob.escape(os.path.dirname(f))+'/*')),i.get('BackdropImageTags'),'NFO',re.sub(r'\s+',' ',open(f).read()) if os.path.exists(f) else None,flush=True)
