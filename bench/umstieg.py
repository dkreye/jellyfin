import sys; sys.argv[2:3]=['x']+sys.argv[2:3]; exec(open('bench/plugin.py').read().split("up(); time.sleep(5)")[0]); M=sys.argv[3]
up(); time.sleep(5)
O='https://raw.githubusercontent.com/ThePornDatabase/Jellyfin.Plugin.ThePornDB/main/manifest.json'; F='https://raw.githubusercontent.com/dkreye/Jellyfin.Plugin.ThePornDB/jellyfin-plus/manifest-plus.json'
def inst(url,v): print('REPO',c('POST','/Repositories',[{'Name':'R','Url':url,'Enabled':True}])); print('INSTALL',v,c('POST',f'/Packages/Installed/ThePornDB?assemblyGuid=fb7580cf576d49918e560b4520c111d3&version={v}')); time.sleep(15); show()
if M=='original':
    for _ in range(40):
        if isinstance(c('GET','/Startup/User'),dict): break
        time.sleep(3)
    c('POST','/Startup/Configuration',{'UICulture':'de','MetadataCountryCode':'DE','PreferredMetadataLanguage':'de'}); c('POST','/Startup/User',{'Name':'u','Password':'pw'}); c('POST','/Startup/Complete'); login(); inst(O,'1.6.0.11')
else:
    login(); show()
    if M=='fork': inst(F,'1.6.0.14')
