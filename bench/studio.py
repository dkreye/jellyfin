exec(open('bench/tpdb.py').read().split("K=('eins'")[0].replace("version=1.6.0.17","version=1.6.0.18"))
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']
def cfg(**k): x=c('GET',f'/Plugins/{P}/Configuration'); x.update(MetadataAPIToken='test',**k); print('STU Einstellung',k,c('POST',f'/Plugins/{P}/Configuration',x))
KIND={'ohne':('rw',None),'mitnfo':('rw',''),'mitid':('rw','  <theporndbid>scenes/fest-L</theporndbid>\n'),'mitset':('rw','  <set>\n    <name>Meine</name>\n  </set>\n'),'gesperrt':('rw','  <lockdata>true</lockdata>\n'),'ronfo':('ro',''),'roohne':('ro',None),'fremd':('rw','  <studio>Handstudio</studio>\n')}
def nm(l,k): return (f'Unbekannt - 2016-10-20 - (X) - Nichts {l}{k}' if k=='fremd' else 'Lubed - 2016-10-20 - {Cyrstal Rae, Jada Stevens} - Oiled in the Gym '+l+k)
def base(k): return '/b/ro' if KIND[k][0]=='ro' else '/b'
def make(l):
    for k,(_,x) in KIND.items():
        d=f'{base(k)}/{l}/{nm(l,k)}'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/{nm(l,k)}.mkv')
        if x is not None: open(f'{d}/{nm(l,k)}.nfo','w').write(f'<movie>\n  <title>Hand {l}{k}</title>\n'+x.replace('-L','-'+l+k)+'</movie>\n')
    print('STU LIB',c('POST',f'/Library/VirtualFolders?name={l}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+l},{'Path':'/ro/'+l}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':TF,'MetadataFetcherOrder':TF,'ImageFetchers':[],'ImageFetcherOrder':[]}]}}))
def lid(l): return [x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']==l][0]
def show2(w,l):
    its={i['Path'].split('/')[-2]:i for i in c('GET',f'/Items?userId={U}&ParentId={lid(l)}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,ProviderIds,Studios')['Items']}
    for k in KIND:
        n=f'{base(k)}/{l}/{nm(l,k)}/{nm(l,k)}.nfo'; o='/b/nfoout'+n.replace('/b/ro','/ro'); q=o if os.path.exists(o) else n; x=open(q).read() if os.path.exists(q) else None; i=its[nm(l,k)]
        print('STU',w,'|',k,'| Studio',[s['Name'] for s in i['Studios']],'|','keine NFO' if x is None else ('Ausgang' if q==o else 'NFO')+' studio='+str(re.findall('<studio>(.*?)<',x))+' set='+str(re.findall(r'<set[^>]*>\s*(?:<name>)?([^<]*)',x)))
W=[('scan','Default','Default','false'),('fehlende','FullRefresh','FullRefresh','false'),('ersetzen','FullRefresh','FullRefresh','true')]
def ref(i,v): return c('POST',f'/Items/{i}/Refresh?Recursive=true&ImageRefreshMode={v[2]}&MetadataRefreshMode={v[1]}&ReplaceAllImages=false&RegenerateTrickplay=false&ReplaceAllMetadata={v[3]}')
cfg(CreateStudioCollections=False)
for n in range(6): make(f'S{n}')
scan(); cfg(CreateStudioCollections=True)
for n in range(6):
    l=f'S{n}'; v=W[n%3]
    if n<3: ref(lid(l),v)
    else:
        for i in c('GET',f'/Items?userId={U}&ParentId={lid(l)}&Recursive=true&IncludeItemTypes=Movie')['Items']: ref(i['Id'],v)
time.sleep(100)
for n in range(6): show2(('Bibliothek ' if n<3 else 'einzeln ')+W[n%3][0],f'S{n}')
