"""Validate Unity release-player telemetry and render a standalone comparison."""
import argparse
import csv
import json
import math
from pathlib import Path
import statistics

reports = Path(__file__).resolve().parents[1] / 'Reports'


def read_run(name):
    logfile = reports / (name+'.log')
    lines = logfile.read_text().splitlines()
    start, = [line.split() for line in lines if line.startswith('SOAK start ')]
    if start[2] != '2560x1440' or start[5:] != ['scale','4','quality','2']:
        raise ValueError('Expected 1440p, time scale 4 and high preset')
    if any('Exception:' in line for line in lines):
        raise ValueError(f'Player exception in {logfile}')
    def pairs(tokens):
        if len(tokens)%2: raise ValueError('Missing value')
        record = {k:float(v) for k,v in zip(tokens[::2],tokens[1::2])}
        if not all(map(math.isfinite,record.values())): raise ValueError('Non-finite telemetry')
        return record
    slices = [pairs(line.split()[1:]) for line in lines if line.startswith('SOAK segment ')]
    finish, = [pairs(line.split()[2:]) for line in lines if line.startswith('SOAK complete ')]
    if not slices or abs(finish['wall']-int(start[4]))>.5 or abs(finish['frames']/finish['wall']-finish['fps'])>.1:
        raise ValueError('Incomplete session')
    if sum(x['frames'] for x in slices)!=finish['frames'] or slices[-1]['metres']!=finish['metres']:
        raise ValueError('Inconsistent totals')
    last=0
    for row in slices:
        if not (last < row['segment'] <= last+30.5 and 0 < row['p95'] <= row['p99'] <= row['max']
                and 0 <= row['over50'] <= row['over33'] <= row['frames']):
            raise ValueError(f'Invalid interval {row}')
        last=row['segment']
    if abs(last-finish['wall'])>.15 or not all(x['frames']>0 and x['fps']>0 for x in slices):
        raise ValueError('Missing or invalid segment timing')
    with (reports / (name+'.csv')).open() as f:
        os_samples = [{k:int(v) for k,v in row.items()} for row in csv.DictReader(f)]
    if not os_samples or any(x['games']!=1 for x in os_samples):
        raise ValueError('Concurrent or missing game process')
    if os_samples[-1]['seconds'] < finish['wall']-3:
        raise ValueError('Incomplete memory trace')
    # RSS is indexed from process launch, before engine warm-up. Keep it on a separate axis.
    rss = [[r['seconds'],round(r['rssKiB']/1024,1)] for r in os_samples]
    finish['peakRSS'] = max(s[1] for s in rss)
    finish['earlyRSS'] = statistics.median(v for t,v in rss if 10<=t<=30)
    finish['lateRSS'] = statistics.median(v for t,v in rss if rss[-1][0]-20<=t)
    finish.update({k:sum(x[k] for x in slices) for k in ['over33','over50','gc']})
    stalls=[]
    for line in lines:
        if line.startswith('STALL t '):
            raw,_,position=line.partition(' pos ')
            sample=pairs(raw.split()[1:])
            if position:
                x,_,z=map(float,position.strip('()').split(','))
                if math.isfinite(x) and math.isfinite(z):
                    sample.update(x=x,z=z)
            stalls.append(sample)
    return dict(rows=slices,summary=finish,rss=rss,stalls=stalls)


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--current',default='endurance',type=lambda s:Path(s).name)
    p.add_argument('--baseline',choices=('baseline-v5','baseline-v6','baseline-v7','gardenRun','quayRun','transferRun'),default='baseline-v7')
    p.add_argument('--timeline',action='store_true',help='Show elapsed-time traces with a warning if route progress differs')
    p.add_argument('--out',default='performance',type=lambda s:Path(s).name)
    args=p.parse_args()
    data=[read_run(args.baseline),read_run(args.current)]
    base,now=data
    if len(now['rows'])<len(base['rows']): raise ValueError('Current run shorter than baseline')
    mismatches=[]
    for a,b in zip(base['rows'],now['rows']):
        if abs(a['segment']-b['segment'])>1:raise ValueError('Segment timing mismatch')
        if abs(a['metres']-b['metres'])>max(60,a['metres']*.05):
            mismatches.append(round(b['segment']))
    if mismatches and not args.timeline:
        raise ValueError('Route mismatch, inspect logs before comparing. Use --timeline for separate traces.')
    warning='以实测时间对齐，行驶路段可能不同。'
    if mismatches:
        print('Route pairing failed at elapsed seconds',mismatches)
        warning=f'有 {len(mismatches)} 个采样点的里程差超出配对范围。下图按时间展示两次独立行程，不能据此判断同一路段的性能增减。'
    for item in data:
        print(item['summary'])
    template=Path(__file__).with_name('performance.html').read_text()
    template=template.replace('/*NOTICE*/',warning).replace('baseline-v7.',args.baseline+'.')
    labels={'gardenRun':'P1 · Garden','quayRun':'P1 · Quay','transferRun':'万安首轮'}
    label=labels.get(args.baseline,'0.'+args.baseline[-1]+'.0')
    template=template.replace('0.7.0',label)
    if args.current=='isleRun':
        template=template.replace('0.8.0','芙蓉岛版').replace('href="index.html"','href="isle/index.html"')
    if args.current=='quayRun':
        template=template.replace('0.8.0','Quay').replace('href="index.html"','href="quay/index.html"')
    if args.current in ('transferRun','transferRepeat'):
        name='万安复测' if args.current=='transferRepeat' else '万安'
        template=template.replace('0.8.0',name).replace('href="index.html"','href="transfer/index.html"')
        if args.baseline=='transferRun':
            template=template.replace('两版','两轮').replace('版本','轮次').replace('新版','复测').replace('基线','首轮').replace('万安首轮 首轮','万安首轮')
    import html
    template=template.replace('href="endurance.', 'href="'+html.escape(args.current,quote=True)+'.')
    (reports/(args.out+'.html')).write_text(template.replace('/*RUNS*/',json.dumps(data,separators=(',',':'))))


if __name__=='__main__':
    main()
