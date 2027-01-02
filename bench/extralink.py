exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
def w(p,x=''): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); open('/b/'+p,'w').write(x)
def v(p): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); shutil.copy('/b/v.mkv','/b/'+p)
for n in ('Bla (2000)','Gamma (2003)','Zeta (2006)','Eta (2007)','Theta (2008)','Iota (2009)'): v(f'Filme/{n}/{n}.mkv')
v('Filme/Bla (2000)/trailers/Erster.mkv'); v('Filme/Bla (2000)/trailers/Zweiter.mkv'); v('Filme/Bla (2000)/featurettes/Making.mkv')
w('Filme/Gamma (2003)/trailers.link','../Bla (2000)/trailers'); w('Filme/Gamma (2003)/featurettes.link','../Bla (2000)/featurettes\n')
w('Filme/Zeta (2006)/extras.link','../Bla (2000)/featurettes')
w('Filme/Eta (2007)/trailers.link','Bla (2000)/trailers')
w('Filme/Theta (2008)/trailers.link')
v('Filme/Iota (2009)/trailers/Eigener.mkv'); w('Filme/Iota (2009)/trailers.link','../Bla (2000)/trailers')
w('Zweite/Gamma (2003).link')
for n in ('Filme','Zweite'):
    c('POST',f'/Library/VirtualFolders?name={n}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+n}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':t,'MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[],'ImageFetcherOrder':[]} for t in ('Movie','Video')]}})
L={x['Name']:x['ItemId'] for x in c('GET','/Library/VirtualFolders')}
def get(p):
    r=urllib.request.Request(B+p,headers={'Authorization':f'MediaBrowser Client="t", Device="t", DeviceId="t", Version="1", Token="{T}"'})
    try:
        with urllib.request.urlopen(r,timeout=60) as x: return x.status,len(x.read())
    except urllib.error.HTTPError as e: return e.code
def show(wo):
    for n in L:
        for i in c('GET',f'/Items?userId={U}&ParentId={L[n]}&Recursive=true&Fields=Path&SortBy=Path&collapseBoxSetItems=false')['Items']:
            if i['Type']=='Folder' and i['Name'] in L: continue
            tr=c('GET',f"/Items/{i['Id']}/LocalTrailers?userId={U}"); sf=c('GET',f"/Items/{i['Id']}/SpecialFeatures?userId={U}")
            print('LW',wo,'|',n,'|',i['Type'],i['Name'],'| Trailer',[(x['Name'],get(f"/Videos/{x['Id']}/stream?static=true")) for x in tr],'| Extras',[(x['Name'],x.get('ExtraType')) for x in sf],flush=True)
import urllib.request,urllib.error
scan(); show('1'); scan(); show('2')
for f in ('trailers','featurettes'): os.remove(f'/b/Filme/Gamma (2003)/{f}.link')
scan(); show('geloescht')
print('LW Baum',sorted(os.path.relpath(os.path.join(d,f),'/b/Filme') for d,_,fs in os.walk('/b/Filme') for f in fs))
print('LW',os.popen("docker logs jf 2>&1 | grep -i 'link' | head -20").read().replace('\n','\nLW '))
print('LW fertig')
