import json,gzip,glob,sys,collections
def fights(f):
    d=json.load(gzip.open(f)); cur=None
    for x in d['sts2sim']['decisions']:
        if x['phase']=='Combat':
            b=x['offered'].get('board') or {}
            if cur is None or cur['floor']!=(x['act'],x['floor']):
                if cur: yield cur
                cur=dict(floor=(x['act'],x['floor']),hp0=x['hp'],enemies='+'.join(sorted({e['id'] for e in b.get('enemies',[])})),plays=[],hp1=x['hp'],r=1)
            cur['hp1']=x['hp']; cur['r']=max(cur['r'],b.get('round') or 0)
            if x['offered'].get('card'): cur['plays'].append(x['offered']['card'].replace('CARD.',''))
        elif cur: cur['hp1']=x['hp']; yield cur; cur=None
    if cur: cur['dead']=1; yield cur
if __name__=='__main__':
    for c in sys.argv[1:]:
        by=collections.defaultdict(list)
        for f in glob.glob(c+'/*.gz'):
            for x in fights(f):
                if x['floor'][0]==1: by[min(x['floor'][1]//4,4)].append((x['hp0']-x['hp1'],x['r']))
        print(c,{k:(len(v),'loss%.1f'%(sum(a for a,_ in v)/len(v)),'rounds%.1f'%(sum(b for _,b in v)/len(v))) for k,v in sorted(by.items())})
