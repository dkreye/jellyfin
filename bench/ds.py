exec(open('bench/dup.py').read().split("import json\n")[0])
import json,subprocess
def v(p,z,*a):
    os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); x=['docker','exec','jf','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v','error','-y','-f','lavfi','-i',f'testsrc=d=1:s={z}','-f','lavfi','-i','sine=d=1','-map','0']
    for _ in a: x+=['-map','1']
    x+=['-c:v','libx264','-c:a','aac']
    for i,l in enumerate(a):
        g,_,t=l.partition(':'); x+=[f'-metadata:s:a:{i}','language='+g]+([f'-metadata:s:a:{i}','title='+t] if t else [])
    subprocess.check_call(x+['/m/'+p])
def m(n,*vs): 
    for s,z,*a in vs: v(f'Filme/{n}/{n}{s}.mkv',z,*a)
m('D Deutsch (2000)',('','1920x1080','eng','ger')); m('C Englisch (2000)',('','1920x800','eng')); m('B Stumm (2000)',('','1280x720','zxx')); m('A Tag & Co (2000)',('','720x576','eng'))
open('/b/Filme/A Tag & Co (2000)/A Tag & Co (2000).nfo','w').write('<movie>\n  <title>A Tag</title>\n  <tag>flag-NoGerman</tag>\n</movie>\n')
m('E Versionen (2000)',(' - 480p','720x480','ger'),(' - 1080p','1440x1080','eng')); m('F Kommentar (2000)',('','1920x1070','eng','ger:Commentary by X')); m('G Ohne Ton (2000)',('','640x360')); m('H Ohne Sprache (2000)',('','640x360','und'))
m('I Editionen (2000) {edition-Lang}',('','1920x1080','eng')); m('I Editionen (2000) {edition-Kurz}',('','1280x720','deu')); m('J Uhd (2000)',('','3840x1600','fre'))
v('Filme/D Deutsch (2000)/extras/Bonus.mkv','640x360','eng'); v('Filme/D Deutsch (2000)/D Deutsch (2000)-trailer.mkv','640x360','eng')
for s in ('Mit','Ohne'):
    for e in (1,2,10): v(f'Serien/{s}/Season 01/{s} S01E{e:02}.mkv','1280x720' if e<3 else '1920x1080','eng')
open('/b/Serien/Mit/tvshow.nfo','w').write('<tvshow>\n  <title>Mit</title>\n  <tag>flag-NoGerman</tag>\n</tvshow>\n')
for n,ty in (('Filme','movies'),('Serien','tvshows')): c('POST',f'/Library/VirtualFolders?name={n}&collectionType={ty}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+n}],'EnableRealtimeMonitor':False,'TypeOptions':[{'Type':x,'MetadataFetchers':[],'ImageFetchers':[]} for x in ('Movie','Series','Season','Episode')]}})
scan(); c('POST','/Auth/Keys?app=ds'); K=c('GET','/Auth/Keys')['Items'][0]['AccessToken']
print('DS Sprachen',[(x['Name'],[s.get('Language') for q in x['MediaSources'] for s in q['MediaStreams'] if s['Type']=='Audio']) for x in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&Fields=MediaSources&SortBy=SortName')['Items']])
for f in ('no-german','no-hd'):
    s=open(f'ds/{f}.sh').read().replace('http://localhost:9096',B).replace('HIER_API_SCHLUESSEL_EINTRAGEN',K); open('/tmp/x.sh','w').write(s)
    for l in ('Filme','Serien','Gibtsnicht'):
        r=subprocess.run(['bash','/tmp/x.sh',l],capture_output=True,text=True); print('DS',f,l,r.returncode)
        for z in (r.stdout+r.stderr).splitlines(): print('DS    ',z)
