exec(open('bench/tpdb.py').read().split("K=('eins'")[0])
import re
BN='Boah, Bahn! Wir sitzen alle im selben Zug.'
SB=f'/b/teile/{BN} (2025) {{imdb-tt36956506}}'; os.makedirs(SB)
for t in ('pt1','pt2','pt3'): shutil.copy('/b/v.mkv',f'{SB}/{BN} - S01E04 - Fanpost für Lukas - {t}.mkv')
shutil.copy('/b/v.mkv',f'{SB}/{BN} - S01E05 - Einzeln.mkv')
open(f'{SB}/{BN} - S01E04 - Fanpost für Lukas - pt1.nfo','w').write('<episodedetails>\n  <title>Fanpost NFO</title>\n  <season>1</season>\n  <episode>4</episode>\n  <plot>Text aus pt1.nfo</plot>\n</episodedetails>\n')
k=c('GET','/System/Configuration'); k['MinResumeDurationSeconds']=0; c('POST','/System/Configuration',k)
c('POST','/Library/VirtualFolders?name=teile&collectionType=tvshows&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':False,'MetadataSavers':[],'PathInfos':[{'Path':'/m/teile'}]}})
scan(); time.sleep(15)
E={i['IndexNumber']:i['Id'] for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Episode')['Items']}
S=10**7
def it(): return c('GET',f"/Users/{U}/Items/{E[4]}")
def show(w):
    x=it(); d=x['UserData']; r=[i['Name'] for i in c('GET',f'/UserItems/Resume?userId={U}')['Items']]
    print('TE',w,'| Laufzeit',x['RunTimeTicks']/S,'Quelle',x['MediaSources'][0]['RunTimeTicks']/S,'Teile',[(a['Id'][:6],a['RunTimeTicks']/S,len(a['MediaStreams']),a['Container']) for a in x['MediaSources'][0].get('AdditionalParts',[])],'| Position',d['PlaybackPositionTicks']/S,'Prozent',round(d.get('PlayedPercentage',0),1),'gesehen',d['Played'],'Anzahl',d['PlayCount'],'| Weiterschauen',r,flush=True)
show('Start')
P=[a['Id'] for a in it()['MediaSources'][0]['AdditionalParts']]
def spiel(i,pos,stop=True,src=None,p0=0):
    b={'ItemId':i,'MediaSourceId':src or i,'PositionTicks':int(p0*S),'CanSeek':True,'PlayMethod':'DirectPlay'}
    c('POST','/Sessions/Playing',b); c('POST','/Sessions/Playing/Progress',{**b,'PositionTicks':int(pos*S)})
    for s in c('GET','/Sessions'):
        if s.get('NowPlayingItem'): print('TE   Sitzung',s['NowPlayingItem']['Name'],s['NowPlayingItem']['RunTimeTicks']/S,s['PlayState'].get('PositionTicks',0)/S)
    if stop: c('POST','/Sessions/Playing/Stopped',{**b,'PositionTicks':int(pos*S)})
L=it()['MediaSources'][0]['RunTimeTicks']/S
spiel(E[4],5); show('Web: Teil 1 bei 5 s')
spiel(E[4],L); show('Web: Teil 1 zu Ende')
spiel(P[0],7); show('Web: Teil 2 bei 7 s')
spiel(P[1],3); show('Web: Teil 3 bei 3 s')
spiel(P[1],L); show('Web: Teil 3 zu Ende')
c('DELETE',f'/UserPlayedItems/{E[4]}?userId={U}'); show('zurueckgesetzt')
spiel(E[4],2*L+4,p0=L+1); show('Plezy: Gesamtposition in Teil 3')
spiel(E[4],3*L); show('Plezy: zu Ende')
q=c('POST',f'/Items/{P[0]}/PlaybackInfo?userId={U}',{'DeviceProfile':{}}); print('TE PlaybackInfo Teil 2',[(m['Id']==P[0],m['RunTimeTicks']/S) for m in q['MediaSources']])
import urllib.request
for a in P: 
    r=urllib.request.urlopen(f'{B}/Videos/{a}/stream?Static=true&MediaSourceId={a}&api_key={T}'); print('TE Stream',r.status,r.headers['Content-Length'])
spiel(E[5],5); x=c('GET',f"/Users/{U}/Items/{E[5]}"); print('TE Einzelne Folge',x['RunTimeTicks']/S,x['UserData']['PlaybackPositionTicks']/S,'AdditionalParts' in x['MediaSources'][0])
V={'scan':'MetadataRefreshMode=Default&ImageRefreshMode=Default&ReplaceAllMetadata=false','fehlende':'MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=false','alle':'MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=true'}

F=['TheMovieDb','The Open Movie Database']
os.makedirs('/b/neu')
for n in ('Xqzwv Unbekannter Titel Blorf (2011)','Jaws (1975)'): os.makedirs('/b/neu/'+n); shutil.copy('/b/v.mkv',f'/b/neu/{n}/{n}.mkv')
c('POST','/Library/VirtualFolders?name=neu&collectionType=movies&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'EnableRealtimeMonitor':False,'SaveLocalMetadata':True,'MetadataSavers':['Nfo'],'PathInfos':[{'Path':'/m/neu'}],'TypeOptions':[{'Type':'Movie','MetadataFetchers':F,'MetadataFetcherOrder':F,'ImageFetchers':[],'ImageFetcherOrder':[]}]}})
def nfos(w):
    for d,_,fs in os.walk('/b/neu'):
        for f in fs:
            if f.endswith('.nfo'): print('TE NFO',w,f,re.findall(r'<(?:title|lockdata|tmdbid|year|runtime)>[^<]*',open(d+'/'+f).read()),flush=True)
    print('TE NFO',w,'Ende')
scan(); time.sleep(15); nfos('Scan')
for v in V:
    for i in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=Path')['Items']: c('POST',f"/Items/{i['Id']}/Refresh?{V[v]}")
    time.sleep(12); nfos(v)
print('TE fertig')
