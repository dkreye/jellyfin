cd /tmp; B=https://datasets.imdbws.com
for f in title.principals title.basics name.basics title.crew; do curl -sSfL -o $f.gz $B/$f.tsv.gz && echo "IM $f $(stat -c %s $f.gz) Bytes"; done
zcat title.basics.gz | grep -m1 -P '^tt1119159\t' | sed 's/^/IM basics /'
zcat title.crew.gz | grep -m1 -P '^tt1119159\t' | sed 's/^/IM crew /'
zcat title.principals.gz | head -1 | sed 's/^/IM kopf /'
time zcat title.principals.gz | grep -P '^(tt1119159|tt0073195)\t' > p.txt
cut -f3 p.txt | sort -u > n.txt; zcat name.basics.gz | awk -F'\t' 'NR==FNR{a[$1];next} ($1 in a){print $1"\t"$2}' n.txt - > names.txt
awk -F'\t' 'NR==FNR{n[$1]=$2;next}{print "IM",$1,$2,$4,n[$3],$6}' names.txt p.txt
zcat title.principals.gz | awk -F'\t' '$4=="actor"||$4=="actress"||$4=="self"{c[$1]++} END{for(i in c)h[c[i]>40?40:c[i]]++; for(k=1;k<=40;k++) printf "IM anzahl %d: %d\n",k,h[k]}'
echo IM fertig
