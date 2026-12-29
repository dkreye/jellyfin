import sys; sys.argv[2:3]=['x']+sys.argv[2:3]; exec(open('bench/plugin.py').read().split("up(); time.sleep(5)")[0]); M=sys.argv[3]
import os,shutil,glob,re
up(); time.sleep(5)
if M=='install':
    for _ in range(40):
        if isinstance(c('GET','/Startup/User'),dict): break
        time.sleep(3)
    c('POST','/Startup/Configuration',{'UICulture':'de','MetadataCountryCode':'DE','PreferredMetadataLanguage':'de'}); c('POST','/Startup/User',{'Name':'u','Password':'pw'}); c('POST','/Startup/Complete'); login()
    c('POST','/Repositories',[{'Name':'R','Url':'https://raw.githubusercontent.com/dkreye/Jellyfin.Plugin.ThePornDB/jellyfin-plus/manifest-plus.json','Enabled':True}]); print('INSTALL',c('POST','/Packages/Installed/ThePornDB?assemblyGuid=fb7580cf576d49918e560b4520c111d3&version=1.6.0.17')); time.sleep(15); show(); sys.exit()
login(); show(); U=c('GET','/Users')[0]['Id']
V=[('fehlende ohne Bilder',False,False),('fehlende +Bilder',False,True),('alle ohne Bilder',True,False),('alle +Bilder',True,True)]
TF=['ThePornDB Scenes','ThePornDB Movies','ThePornDB JAV']
def scan():
    t=[t for t in c('GET','/ScheduledTasks') if t['Key']=='RefreshLibrary'][0]['Id']; c('POST','/ScheduledTasks/Running/'+t); time.sleep(3)
    while c('GET','/ScheduledTasks/'+t)['State']!='Idle': time.sleep(2)
    time.sleep(5)

import json
import subprocess
def v(p,z=None):
    os.makedirs(os.path.dirname('/b/'+p),exist_ok=True)
    if not z: return shutil.copy('/b/v.mkv','/b/'+p)
    subprocess.check_call(['docker','exec','jf','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v','error','-y','-f','lavfi','-i',f'testsrc=d=1:s={z}','-c:v','libx264','/m/'+p])
v('Filme/Zwei (2000)/Zwei (2000) - 1080p.mkv','1920x1080'); v('Filme/Zwei (2000)/Zwei (2000) - 4K.mkv'); v('Filme/Eins (2001)/Eins (2001).mkv')
v('Filme/Editionen (2002)/Editionen (2002) {edition-Kino}.mkv'); v("Filme/Editionen (2002)/Editionen (2002) {edition-Lang}.mkv")
v('Serien/Doppelt/Season 01/Doppelt S01E01 - 1080p.mkv'); v('Serien/Doppelt/Season 01/Doppelt S01E01 - 4K.mkv'); v('Serien/Doppelt/Season 01/Doppelt S01E02.mkv'); v('Serien/Einfach/Season 01/Einfach S01E01.mkv')
for z in ('720x480','720x576','1280x534','1920x800','1920x1070','3840x1600'): v(f'Filme/F{z} (2005)/F{z} (2005).mkv',z)
def hdr(p,vf,x265): os.makedirs(os.path.dirname('/b/'+p),exist_ok=True); subprocess.check_call(['docker','exec','jf','/usr/lib/jellyfin-ffmpeg/ffmpeg','-v','error','-y','-f','lavfi','-i','testsrc=d=1:s=1280x720','-pix_fmt','yuv420p10le','-c:v','libx265','-x265-params','log-level=error:'+x265,'/m/'+p])
hdr('Filme/HDR (2006)/HDR (2006).mkv','','colorprim=bt2020:transfer=smpte2084:colormatrix=bt2020nc'); hdr('Filme/HLG (2006)/HLG (2006).mkv','','colorprim=bt2020:transfer=arib-std-b67:colormatrix=bt2020nc')
open('/b/Filme/Eins (2001)/Eins (2001).nfo','w').write('<movie>\n  <title>Eins</title>\n  <plot>Ein Mord auf der INSEL. Übrig bleibt niemand.</plot>\n  <tag>Film Noir</tag>\n  <studio>Warner Bros. Pictures</studio>\n</movie>\n')
for n,ty in (('Filme','movies'),('Serien','tvshows')): print('LIB',c('POST',f'/Library/VirtualFolders?name={n}&collectionType={ty}&refreshLibrary=false',{'LibraryOptions':{'Enabled':True,'PathInfos':[{'Path':'/m/'+n}],'EnableRealtimeMonitor':False,'TypeOptions':[{'Type':x,'MetadataFetchers':[],'ImageFetchers':[]} for x in ('Movie','Series','Season','Episode')]}}))
scan()
for k in ('Movie','Series','Episode'):
    for q in ('','true','false'): print('DUP',k,q or '-',[(x['Name'],x.get('MediaSourceCount',1)) for x in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes={k}&Fields=MediaSourceCount&SortBy=SortName'+(f'&hasMultipleVersions={q}' if q else ''))['Items']])
for k in ('Movie','Series'):
    for q in ('480','576','720','1080','2160','576,2160'): print('RES',k,q,[x['Name'] for x in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes={k}&SortBy=SortName&resolutions={q}')['Items']])
for q in ('hasEdition=true','hasEdition=false','editionContains=LANG','editionContains=k'): print('EDI',q,[(x['Name'],x.get('Edition')) for x in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&SortBy=SortName&{q}')['Items']])
for q in ('hasStudio=true','hasStudio=false','tagContains=NOIR','studioContains=bros.%20pic','overviewContains=insel%20mord','overviewContains=%C3%BCbrig','overviewContains=insel%20fehlt','dynamicRanges=SDR','dynamicRanges=HDR10','dynamicRanges=HLG,HDR10','dynamicRanges=DolbyVision','resolutions=720&dynamicRanges=HDR10&hasMultipleVersions=false'): print('TXT',q,[x['Name'] for x in c('GET',f'/Items?userId={U}&Recursive=true&IncludeItemTypes=Movie&SortBy=SortName&{q}')['Items']])
print('DUP Filme',[x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']=='Filme'][0]); open('/b/lib','w').write([x['ItemId'] for x in c('GET','/Library/VirtualFolders') if x['Name']=='Filme'][0])
