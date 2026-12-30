exec(open('bench/dup.py').read().split("import json\n")[0])
import json
V={'Scan':('Default','false'),'Fehlende':('FullRefresh','false'),'Ersetzen':('FullRefresh','true'),'Bibliothek':None}
A='<movie>\n  <title>Alt</title>\n  <plot>Text alt</plot>\n  <tagline>Spruch</tagline>\n  <genre>GAlt</genre>\n  <tag>TAlt</tag>\n  <set><name>SAlt</name></set>\n  <edition>EAlt</edition>\n  <userrating>5</userrating>\n  <studio>StAlt</studio>\n</movie>\n'
Z=A.replace('alt<','neu<').replace('Alt<','Neu<').replace('>5<','>9<').replace('  <tagline>Spruch</tagline>\n','')+'';Z=Z.replace('</movie>','  <originaltitle>Dazu</originaltitle>\n</movie>')
def pf(v,k): return f'/b/les/{v}{k} (2001)/{v}{k} (2001).nfo'
for v in V:
    for k in '12':
        p=pf(v,k); os.makedirs(os.path.dirname(p)); shutil.copy('/b/v.mkv',p[:-3]+'mkv'); open(p,'w').write(A)
c('POST','/Library/VirtualFolders?name=les&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/les'}],'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'TypeOptions':[{'Type':'Movie','MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[]}]}})
def items(): return {i['Path'].split('/')[-2][:-7]:i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path,Overview,Genres,Tags,Studios,OriginalTitle,Taglines,Ratings,Edition,CollectionNames')['Items'] if '/m/les' in i['Path']}
def show(w,n):
    i=items()[n]; x=c('GET',f"/Users/{U}/Items/{i['Id']}"); print('LE',w,n,'|',x['Name'],'|',x.get('Overview'),'|',x.get('Taglines'),'|',x.get('Genres'),x.get('Tags'),[s['Name'] for s in x.get('Studios',[])],'|',x.get('OriginalTitle'),'|',{k:v for k,v in x.items() if k in('Ratings','EditionTitle','Edition','CollectionNames','VideoType')})
scan(); time.sleep(5); show('Anfang','Scan1'); I={k:v['Id'] for k,v in items().items()}
def boxes(): print('LE Sammlungen',[(b['Name'],[m['Name'] for m in c('GET',f"/Items?userId={U}&ParentId={b['Id']}")['Items']]) for b in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=BoxSet')['Items'] if b['Name'][:1]=='S'])
def ref(v,k): m,a=V[v]; c('POST',f'/Items/{I[v+k]}/Refresh?Recursive=true&ImageRefreshMode=Default&MetadataRefreshMode={m}&ReplaceAllMetadata={a}'); time.sleep(6)
# 1: neue Zeit der Datei, 2: Zeit bleibt alt (wie bei rsync -a oder mv)
for v in V:
    for k in '12':
        p=pf(v,k); t=os.stat(p).st_mtime; open(p,'w').write(Z); os.utime(p,(t+(300 if k=='1' else 0),)*2)
for v in ('Scan','Fehlende','Ersetzen'):
    for k in '12': ref(v,k); show('nach',v+k)
scan(); time.sleep(5)
for v in V:
    for k in '12': show('nach Bibliotheks-Scan',v+k)
boxes()
