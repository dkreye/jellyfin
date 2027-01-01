exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
n='Dabei. Oil. Latex. (2022)'; W=('menue','nfo-gesperrt','nfo-vorher-gesperrt','nfo-offen','id-wieder')
f=lambda k: f'/b/weg/{k}/{n}/{n}.nfo'
ID='  <theporndbid>movies/oil-1-Dabei</theporndbid>\n'
def nfo(k,lock,i): open(f(k),'w').write('<movie>\n  <title>Mein Titel</title>\n  <plot>Mein Text</plot>\n'+(f'  <lockdata>{lock}</lockdata>\n' if lock else '')+(ID if i else '')+'  <actor>\n    <name>Meine Person</name>\n  </actor>\n</movie>\n'); t=time.time()+2; os.utime(f(k),(t,t))
for k in W: os.makedirs(os.path.dirname(f(k))); shutil.copy('/b/v.mkv',f(k)[:-3]+'mkv'); open(f(k),'w').write('<movie>\n'+ID+'</movie>\n')
c('POST','/Library/VirtualFolders?name=weg&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':False,'MetadataSavers':[],'PathInfos':[{'Path':'/m/weg'}],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':['ThePornDB'],'ImageFetcherOrder':['ThePornDB']}]}})
def show(w,ks=W):
    for k in ks:
        x=c('GET',f"/Users/{U}/Items/{I[k]}"); print('WG',w,'|',k,'|',x['Name'],'|',(x.get('Overview') or '-')[:25],'|',x.get('PremiereDate','-')[:10],x.get('ProductionYear'),'| Leute',[p['Name'] for p in x['People']],'| Genres',x['Genres'],'Studios',[s['Name'] for s in x['Studios']],'Tags',x['Tags'],'| IDs',x['ProviderIds'],'Sperre',x.get('LockData'),'Bilder',len(x['ImageTags'])+len(x['BackdropImageTags']),flush=True)
scan(); time.sleep(12); I={i['Path'].split('/')[3]:i['Id'] for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items']}; show('zugeordnet')
nfo('nfo-vorher-gesperrt','true',True); scan(); time.sleep(5)
nfo('menue','',False); nfo('menue','',True); scan(); time.sleep(5); print('WG Aufheben',c('POST',f"/Items/{I['menue']}/Unmatch")); nfo('menue','true',False)
nfo('nfo-gesperrt','true',False); nfo('nfo-vorher-gesperrt','true',False); nfo('nfo-offen','',False); nfo('id-wieder','true',False); scan(); time.sleep(12); show('IDs entfernt, Scan')
nfo('id-wieder','true',True); scan(); time.sleep(6); show('ID wieder da',['id-wieder']); nfo('id-wieder','true',False); scan(); time.sleep(6); show('ID wieder weg',['id-wieder'])
scan(); time.sleep(6); show('noch ein Scan'); print('WG fertig')
