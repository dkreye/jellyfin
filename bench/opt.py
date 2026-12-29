exec(open('bench/tpdb.py').read().split("L=[(f'{k}{n}'")[0].replace("version=1.6.0.17","version=1.6.0.18"))
P=[p for p in c('GET','/Plugins') if 'Porn' in p['Name']][0]['Id']
def cfg(**k):
    x=c('GET',f'/Plugins/{P}/Configuration'); print('OPT Vorgabe' if not k.get('w') else 'OPT vorher',repr(x['OfficialRating']),repr(x['Genre']),x['TagStyle']); k.pop('w',0); x.update(MetadataAPIToken='test',**k); print('OPT gespeichert',c('POST',f'/Plugins/{P}/Configuration',x))
def show2(w,l):
    for i in items(l):
        n=i['Path'][:-4].replace('/m/','/b/')+'.nfo'; x=open(n).read() if os.path.exists(n) else ''
        print('OPT',w,'|',i['Path'].split(' ')[-1],i.get('OfficialRating'),'|',re.findall(r'<(mpaa|genre|tag)>([^<]*)',x))
make_K=K
cfg(); make('S0'); scan(); show2('Vorgabe','S0')
cfg(w=1,OfficialRating='X',Genre='Erotik',TagStyle='Genre'); make('S1'); scan(); show2('X/Erotik/Genre','S1'); show2('Vorgabe nach Scan','S0')
cfg(w=1,OfficialRating='',Genre='',TagStyle='Tag'); make('S2'); scan(); show2('leer','S2')
cfg(w=1,OfficialRating='XXX',Genre='Porno')
i=items('S2')[0]['Id']; c('POST',f'/Items/{i}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=false'); time.sleep(12); show2('fehlende ergaenzt','S2')
i=[i for i in items('S1')][0]['Id']; c('POST',f'/Items/{i}/Refresh?MetadataRefreshMode=FullRefresh&ImageRefreshMode=Default&ReplaceAllMetadata=true'); time.sleep(12); show2('alles ersetzt','S1')
