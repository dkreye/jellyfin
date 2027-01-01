exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
import threading
D={'einfach':('Jaws (1975)','tt0073195'),'extras':('Alien (1979)','tt0078748'),'unbekannt':('Xyzzy Nichts (2002)',None)}
f=lambda k: f'/b/da/{k}/{D[k][0]}/{D[k][0]}.nfo'
def nfo(k,t): i=D[k][1]; open(f(k),'w').write(f'<movie>\n  <title>{t}</title>\n'+(f'  <imdbid>{i}</imdbid>\n' if i else '')+f'  <actor>\n    <name>Person {t}</name>\n  </actor>\n</movie>\n'); z=time.time()+2; os.utime(f(k),(z,z))
for k in D: d=os.path.dirname(f(k)); os.makedirs(d); shutil.copy('/b/v.mkv',f(k)[:-3]+'mkv'); nfo(k,'start')
e=os.path.dirname(f('extras'))+'/extras'; os.makedirs(e); [shutil.copy('/b/v.mkv',f'{e}/e{i}.mkv') for i in range(6)]
for j in range(300): d=f'/b/da/viele/F{j} (2001)'; os.makedirs(d); shutil.copy('/b/v.mkv',f'{d}/F{j} (2001).mkv')
TM=['TheMovieDb','The Open Movie Database']
def lib(n,paths,F,I): c('POST',f'/Library/VirtualFolders?name={n}&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':False,'MetadataSavers':[],'PathInfos':[{'Path':p} for p in paths],'TypeOptions':[{'Type':'Movie','MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':I,'ImageFetcherOrder':I}]}})
lib('da',[f'/m/da/{k}' for k in D],TM,['TheMovieDb']); lib('viele',['/m/da/viele'],[],[]); scan(); time.sleep(25)
I={i['Path'].split('/')[3]:i['Id'] for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items'] if '/viele/' not in i['Path']}
def messen(w,k,q,t):
    nfo(k,t); s=time.time(); c('POST',f'/Items/{I[k]}/Refresh?{q}'); p=time.time(); n=a=None
    while time.time()-s<60 and not (n and a):
        x=c('GET',f'/Users/{U}/Items/{I[k]}'); z=time.time()-s
        if not n and x['Name']==t: n=z
        if not a and any(y['Name']==f'Person {t}' for y in x['People']): a=z
        time.sleep(.03)
    print(f'DA {w} | {k} | Auftrag {p-s:.2f}s | Titel sichtbar {n and round(n,2)}s | Personen sichtbar {a and round(a,2)}s',flush=True); time.sleep(4)
S='MetadataRefreshMode=Default&ImageRefreshMode=Default&ReplaceAllMetadata=false'; F='MetadataRefreshMode=FullRefresh&ImageRefreshMode=FullRefresh&ReplaceAllMetadata='
for r in (1,2):
    for k in D: messen('Scan',k,S,f's{r}{k}')
for k in D: messen('fehlende',k,F+'false',f'f{k}')
for k in D: messen('alle ersetzen',k,F+'true',f'a{k}')
L=[v['ItemId'] for v in c('GET','/Library/VirtualFolders') if v['Name']=='viele'][0]
c('POST',f'/Items/{L}/Refresh?{F}true'); time.sleep(.3); messen('Scan, waehrend eine Bibliothek laeuft','einfach',S,'belegt')
print('DA fertig')
