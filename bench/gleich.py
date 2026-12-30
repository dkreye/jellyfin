import sys; sys.argv[2:3]=['x']+sys.argv[2:3]; exec(open('bench/plugin.py').read().split("up(); time.sleep(5)")[0])
import os,shutil,subprocess,hashlib,urllib.request as q
G='fb7580cf-576d-4991-8e56-0b4520c111d3'; NEU='https://raw.githubusercontent.com/dkreye/Jellyfin.Plugin.ThePornDB/jellyfin-plus/manifest-plus.json'
m=json.load(q.urlopen(NEU)); v={x['version']:x for x in m[0]['versions']}; os.makedirs('/b/repo',exist_ok=True)
z=q.urlopen(v['1.6.0.18']['sourceUrl']).read(); open('/b/repo/alt.zip','wb').write(z)
a=dict(v['1.6.0.19'],checksum=hashlib.md5(z).hexdigest(),sourceUrl='https://api.theporndb.net/repo/alt.zip',timestamp='2026-12-30T05:00:00Z'); json.dump([dict(m[0],versions=[a])],open('/b/repo/alt.json','w'))
def restart(): subprocess.run(['docker','restart','jf'],stdout=subprocess.DEVNULL); time.sleep(3); up(); time.sleep(6); login()
def repo(n): c('POST','/Repositories',[{'Name':'R','Url':NEU if n else 'https://api.theporndb.net/repo/alt.json','Enabled':True}]); c('GET','/Packages'); time.sleep(3)
def inst(): r=c('POST',f'/Packages/Installed/ThePornDB?assemblyGuid={G}&version=1.6.0.19'); time.sleep(12); return r
def weg(): return c('DELETE',f'/Plugins/{G}/1.6.0.19')
def sh(x): return subprocess.run(['docker','exec','jf','sh','-c',x],capture_output=True,text=True).stdout.strip().replace(chr(10),' ')
def zeig(w):
    P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']]
    print('GL',w,'|',[(p['Version'],p['Status']) for p in P],'| Datum laut Jellyfin',sh("grep -ho 'timestamp[^,]*' /config/*/plugins/ThePornDB*/meta.json /config/plugins/ThePornDB*/meta.json 2>/dev/null | sort -u"),'| DLL',sh("find / -name '*ThePornDB.dll' -not -path '/proc/*' 2>/dev/null | xargs md5sum | cut -c1-8"),flush=True)
    if P:
        x=c('GET',f'/Plugins/{G}/Configuration')
        if isinstance(x,dict): x['MetadataAPIToken']='test'; c('POST',f'/Plugins/{G}/Configuration',x)
    r=c('POST','/Items/RemoteSearch/Movie',{'IncludeDisabledProviders':True,'SearchInfo':{'Name':'Analized - 2017-01-04 - - Zwilling A Wants Something'}}); print('GL    Treffer',[i['Name'] for i in r if 'Zwilling' in i['Name']] if isinstance(r,list) else r,flush=True)
def alt(): weg(); restart(); repo(0); inst(); restart()
up(); time.sleep(5); login()
alt(); zeig('alte Datei installiert')
repo(1); zeig('Katalog geoeffnet, nichts installiert'); restart(); zeig('danach Neustart')
print('GL inst',inst()); zeig('direkt darueber installiert, ohne Neustart'); restart(); zeig('danach Neustart')
alt(); repo(1); print('GL weg',weg(),'inst',inst()); restart(); zeig('deinstalliert, sofort installiert, ein Neustart')
alt(); repo(1); weg(); restart(); inst(); restart(); zeig('deinstalliert, Neustart, installiert, Neustart')
