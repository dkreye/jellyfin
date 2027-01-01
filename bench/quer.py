import re,base64,urllib.request
exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
F=['TheMovieDb']
FI={'Jaws (1975)':(578,'Zwei'),'Alien (1979)':(348,'Zwei'),'Heat (1995)':(949,'Vier'),'Fargo (1996)':(275,'Vier'),'Memento (2000)':(77,'Vier'),'Avatar (2009)':(19995,'Vier')}
for n,(i,s) in FI.items():
    os.makedirs('/b/quer/'+n); shutil.copy('/b/v.mkv',f'/b/quer/{n}/{n}.mkv'); open(f'/b/quer/{n}/{n}.nfo','w').write(f'<movie>\n  <title>{n[:-7]}</title>\n  <year>{n[-5:-1]}</year>\n  <tmdbid>{i}</tmdbid>\n  <set>\n    <name>{s}</name>\n  </set>\n</movie>\n')
c('POST','/Library/VirtualFolders?name=quer&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':False,'MetadataSavers':[],'PathInfos':[{'Path':'/m/quer'}],'TypeOptions':[{'Type':'Movie','MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':F,'ImageFetcherOrder':F}]}})
def show(w):
    r={}
    for b in c('GET',f'/Items?userId={U}&IncludeItemTypes=BoxSet&Recursive=true')['Items']:
        im=[(i['ImageType'],os.path.basename(i['Path']),i.get('Width'),i.get('Height')) for i in c('GET',f"/Items/{b['Id']}/Images")]; r[b['Name']]=b['Id']; print('QU',w,'|',b['Name'],im,flush=True)
    return r
scan(); time.sleep(10); show('Scan 1'); scan(); time.sleep(10); I=show('Scan 2')
def bild(n,t):
    try: d=urllib.request.urlopen(f"{B}/Items/{I[n]}/Images/{t}?maxWidth=480&quality=70&format=Jpg&api_key={T}").read()
    except Exception as e: print('QU Fehler',n,t,e); return
    x=base64.b64encode(d).decode()
    for k in range(0,len(x),600): print('B64',n+t,x[k:k+600])
for n in ('Zwei','Vier'): bild(n,'Thumb'); bild(n,'Primary')
for v in ('false','true'):
    for n in ('Zwei','Vier'): c('POST',f"/Items/{I[n]}/Refresh?ImageRefreshMode=FullRefresh&MetadataRefreshMode=FullRefresh&ReplaceAllImages={v}&ReplaceAllMetadata={v}")
    time.sleep(12); show('Aktualisiert '+v)
# eigener Hintergrund
d=urllib.request.urlopen(f"{B}/Items/{I['Zwei']}/Images/Primary?api_key={T}").read()
q=urllib.request.Request(f"{B}/Items/{I['Zwei']}/Images/Backdrop?api_key={T}",base64.b64encode(d),{'Content-Type':'image/jpeg'},method='POST'); print('QU Hintergrund',urllib.request.urlopen(q).status)
scan(); time.sleep(10); show('mit Hintergrund')
c('DELETE',f"/Items/{I['Zwei']}/Images/Backdrop/0"); scan(); time.sleep(10); show('Hintergrund weg')
print('QU fertig')
