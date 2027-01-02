import re
exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
def w(p,x=''): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); open('/b/'+p,'w').write(x)
def v(p): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); shutil.copy('/b/v.mkv','/b/'+p)
for n in ('Alpha (2001)','Gamma (2003)','Delta (2004)','Zeta (2006)'): v(f'Filme/{n}/{n}.mkv')
for e in ('Kino','Lang','Kurz'): v(f'Filme/Beta (2002)/Beta (2002) {{edition-{e}}}.mkv')
v('Filme/Delta (2004)/featurettes/Making.mkv'); v('Filme/Einzeln (2005).mkv')
for lb in ('Zweite','Dritte'):
    w(f'{lb}/Alpha (2001).link'); w(f'{lb}/Beta (2002).link'); w(f'{lb}/Delta (2004).link'); w(f'{lb}/Einzeln (2005).mkv.link'); w(f'{lb}/Unter/Gamma (2003).link'); w(f'{lb}/Zeta Ordner/Zeta (2006).mkv.link')
    if lb=='Dritte': continue
    v(f'{lb}/Echt (2010)/Echt (2010) {{edition-Kino}}.mkv'); w(f'{lb}/Echt (2010)/Echt (2010) {{edition-Lang}}.mkv.link','Alpha (2001).mkv'); w(f'{lb}/Echt (2010)/featurettes/Bonus.mkv.link','Zeta (2006).mkv')
for n in ('Filme','Zweite','Dritte'):
    c('POST',f'/Library/VirtualFolders?name={n}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+n}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':False,'MetadataSavers':[],'TypeOptions':[{'Type':'Movie','MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[],'ImageFetcherOrder':[]}]}})
L={x['Name']:x['ItemId'] for x in c('GET','/Library/VirtualFolders')}
def show(wo):
    for n in ('Filme','Zweite','Dritte'):
        r=[]
        for i in c('GET',f'/Items?userId={U}&ParentId={L[n]}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,MediaSources&SortBy=Path&collapseBoxSetItems=false')['Items']:
            e=[x['Name'] for x in c('GET',f"/Items/{i['Id']}/SpecialFeatures?userId={U}")]
            r.append(f"{i['Name']}:{len(i['MediaSources'])}V"+(f":Extras{e}" if e else ''))
        print('LW',wo,'|',n,len(r),r,flush=True)
    print('LW',wo,'| Daten',sorted(os.popen("docker exec jf sh -c 'cd /config/data/links && find . -type l'").read().split('\n'))[1:],flush=True)
scan(); scan(); show('Anfang')
W=int(os.environ.get('WEG','0'))
for lb in ('Zweite','Dritte'):
    for d,_,fs in os.walk('/b/'+lb):
        for f in fs:
            if f.endswith('.link'): os.remove(d+'/'+f)
for k in (1,2,3): scan(); show(f'geloescht, Scan {k}')
# wieder anlegen, dann nur die Bibliothek aktualisieren
w('Zweite/Beta (2002).link'); w('Zweite/Alpha (2001).link'); scan(); show('wieder da')
os.remove('/b/Zweite/Beta (2002).link'); c('POST',f"/Items/{L['Zweite']}/Refresh?Recursive=true&MetadataRefreshMode=Default&ImageRefreshMode=Default"); time.sleep(20); show('nur Bibliothek')
print('LW fertig')
