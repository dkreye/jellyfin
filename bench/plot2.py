exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']; x=c('GET',f'/Plugins/{P}/Configuration'); x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{P}/Configuration',x)
os.makedirs('/b/nfoout/aktiv',exist_ok=True); O='/b/nfoout/aktiv'
V={'scan':'MetadataRefreshMode=Default&ImageRefreshMode=Default&ReplaceAllMetadata=false','fehlende':'MetadataRefreshMode=FullRefresh&ImageRefreshMode=FullRefresh&ReplaceAllMetadata=false','alle':'MetadataRefreshMode=FullRefresh&ImageRefreshMode=FullRefresh&ReplaceAllMetadata=true'}
n='Dabei. Oil. Latex. (2022)'; A=('anders','leer','leer kurz','alles leer','weg')
K=[(a,v) for a in A for v in V]; key=lambda k:'-'.join(k).replace(' ','_')
src=lambda k:f'/b/ro/pq/{key(k)}/{n}/{n}.nfo'; out=lambda k:src(k).replace('/b/',O+'/',1)
def nfo(k,plot):
    i='' if k[0]=='ohne ID' else '  <theporndbid>movies/oil-1-Dabei</theporndbid>\n'
    return '<?xml version="1.0" encoding="utf-8" standalone="yes"?>\n<movie>\n  <title>Titel</title>\n'+('' if plot is None else f'  <plot>{plot}</plot>\n')+'  <year>2016</year>\n'+i+'</movie>\n'
for k in K:
    os.makedirs(os.path.dirname(src(k))); shutil.copy('/b/v.mkv',src(k)[:-3]+'mkv'); open(src(k),'w').write(nfo(k,None if k[0]=='neuer Eintrag' else 'ALT'))
SR=os.path.join('/b/ro/ps','Serie (2001)'); os.makedirs(SR+'/Season 01'); open(SR+'/tvshow.nfo','w').write('<tvshow>\n  <title>Serie</title>\n  <plot>ALT</plot>\n</tvshow>\n'); E=SR+'/Season 01/Serie S01E01'; shutil.copy('/b/v.mkv',E+'.mkv'); open(E+'.nfo','w').write('<episodedetails>\n  <title>Folge</title>\n  <season>1</season>\n  <episode>1</episode>\n  <plot>ALT</plot>\n</episodedetails>\n')
def lib(nm,t,p,F): c('POST',f'/Library/VirtualFolders?name={nm}&collectionType={t}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'PathInfos':[{'Path':p}],'TypeOptions':[{'Type':y,'MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':[],'ImageFetcherOrder':[]} for y in ('Movie','Series','Season','Episode')]}})
lib('pq','movies','/ro/pq',TF); lib('ps','tvshows','/ro/ps',[]); scan(); time.sleep(20)
# Kopien wie mit einem Verschiebeskript zum Original bringen
def zurueck():
    z=0
    for d,_,fs in os.walk(O+'/ro'):
        for f in fs:
            p=os.path.join(d,f); z+=1; q=p.replace(O+'/','/b/',1); shutil.copy2(p,q); os.remove(p)
    print('PQ verschoben',z)
zurueck(); scan(); time.sleep(12); zurueck()
def get(t='Movie'): return {i['Path']:i for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes={t}&Fields=Path,Overview,People,Genres,Studios,Tags')['Items']}
I=get(); it=lambda k,I:I[src(k).replace('/b/','/',1)[:-3]+'mkv']
pl=lambda p: re.findall('<(?:plot|review)[^>]*>[^<]*',open(p).read()) if os.path.exists(p) else None
for k in K:
    print('PQ vorher |',key(k),'|',it(k,I).get('Overview'),'|',pl(src(k)),pl(out(k))); t=open(src(k)).read(); s=os.stat(src(k))
    if k[0]=='leer': t=re.sub('<plot>[^<]*','<plot>',t)
    elif k[0]=='leer kurz': t=re.sub('<plot>[^<]*</plot>','<plot/>',t)
    elif k[0]=='weg': t=re.sub(r'\n *<plot>[^<]*</plot>','',t); t=re.sub(r'\n *<actor>.*?</actor>','',t,flags=re.S); t=re.sub(r'\n *<genre>[^<]*</genre>','',t)
    elif k[0]=='alles leer': t=re.sub(r'\n *<(actor)>.*?</\1>','',t,flags=re.S); t=re.sub(r'\n *<(plot|genre|studio|tag|premiered|releasedate|director)>[^<]*</\1>','',t); t=t.replace('</title>\n','</title>\n  <plot></plot>\n  <genre></genre>\n  <studio></studio>\n  <tag></tag>\n  <premiered></premiered>\n  <actor></actor>\n  <director></director>\n',1)
    else: t=re.sub('<plot>[^<]*','<plot>NEU',t)
    open(src(k),'w').write(t)
    if k[0]=='alte Zeit': os.utime(src(k),ns=(s.st_atime_ns,s.st_mtime_ns))
    if k[0]=='Kleinstzeit': os.utime(src(k),ns=(s.st_atime_ns,s.st_mtime_ns+50))
for k in K: c('POST',f"/Items/{it(k,I)['Id']}/Refresh?{V[k[1]]}")

def voll(i): return [i.get('Overview'),i.get('PremiereDate','-')[:10],i.get('Genres'),[x['Name'] for x in i.get('Studios',[])],i.get('Tags'),[x['Name'] for x in i.get('People',[])]]
time.sleep(25); I=get()
for k in K: print('PQ nachher |',key(k),'|',voll(it(k,I)),'| Original',pl(src(k)),'| Kopie',pl(out(k)),flush=True)
for v in V:
    for p in (SR+'/tvshow.nfo',E+'.nfo'): t=open(p).read(); open(p,'w').write(re.sub('<plot>[^<]*','<plot>NEU '+v,t))
    S=get('Series'); F=get('Episode'); [c('POST',f"/Items/{i['Id']}/Refresh?Recursive=true&{V[v]}") for i in S.values()]; time.sleep(8)
    print('PQ Serie |',v,'|',[i.get('Overview') for i in get('Series').values()],[i.get('Overview') for i in get('Episode').values()],flush=True)

B='Boah, Bahn! Wir sitzen alle im selben Zug.'
SB=f'/b/teile/{B} (2025) {{imdb-tt36956506}}'; os.makedirs(SB); ST=f'/b/teile/Serie mit Staffel (2001)/Season 01'; os.makedirs(ST)
for e in (3,4):
    for t in ((' part1',' part2') if e==4 else ('',)): shutil.copy('/b/v.mkv',f'{SB}/{B} - S01E0{e} - Fanpost für Lukas{t}.mkv')
open(f'{SB}/{B} - S01E04 - Fanpost für Lukas part1.nfo','w').write('<episodedetails>\n  <title>Fanpost NFO</title>\n  <season>1</season>\n  <episode>4</episode>\n  <plot>Text aus part1.nfo</plot>\n</episodedetails>\n')
for t in (' part1',' part2',' part3'): shutil.copy('/b/v.mkv',f'{ST}/Serie mit Staffel S01E01{t}.mkv')
shutil.copy('/b/v.mkv',f'{ST}/Serie mit Staffel S01E02.mkv')
c('POST','/Library/VirtualFolders?name=teile&collectionType=tvshows&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':False,'MetadataSavers':[],'PathInfos':[{'Path':'/m/teile'}],'TypeOptions':[{'Type':y,'MetadataFetchers':[],'MetadataFetcherOrder':[],'ImageFetchers':[],'ImageFetcherOrder':[]} for y in ('Series','Season','Episode')]}})
scan(); time.sleep(12)
for i in sorted(c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Episode&Fields=Path,Overview,MediaSources,RunTimeTicks')['Items'],key=lambda i:i['Path']):
    if '/teile/' not in i['Path']: continue
    x=c('GET',f"/Users/{U}/Items/{i['Id']}"); q=c('GET',f"/Videos/{i['Id']}/AdditionalParts?userId={U}")
    print('PQ Teile |',os.path.basename(i['Path']),'|',i['Name'],'S',i.get('ParentIndexNumber'),'E',i.get('IndexNumber'),'|',i.get('Overview'),'| PartCount',x.get('PartCount'),'Versionen',len(x.get('MediaSources',[])),'| weitere',[(y['Name'],(y.get('RunTimeTicks')or 0)//10**7) for y in q['Items']],'Laufzeit',(x.get('RunTimeTicks')or 0)//10**7,x.get('CumulativeRunTimeTicks'),flush=True)
print('PQ fertig')
