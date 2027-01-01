"""compare.sh の記録から、キャラごとの被ダメージと進んだ所をまとめる。使い方: fights.py <出力先>"""
import glob
import gzip
import json
import pathlib
import sys

BOSS_FLOOR = 16


def fights(path):
    """1回の通しプレイの戦闘を、(幕, 階, 減ったHP) の順に返す。"""
    current = None
    for d in json.load(gzip.open(path))["sts2sim"]["decisions"]:
        place = (d["act"], d["floor"])
        if current and (d["phase"] != "Combat" or current[0] != place):
            yield (*current[0], current[1] - d["hp"])
            current = None
        if d["phase"] == "Combat" and current is None:
            current = [place, d["hp"]]
    if current:
        yield (*current[0], current[1])  # ここで負けた


def mean(values):
    return sum(values) / len(values) if values else 0.0


print("キャラ\t回数\t1〜3階\t4〜15階\t2幕\t3幕\t1幕ボス到達\t2幕到達\t3幕到達\tクリア")
for report in sorted(pathlib.Path(sys.argv[1]).glob("*.jsonl")):
    rows = [json.loads(line) for line in report.open()]
    runs = [list(fights(p)) for p in glob.glob(f"{report.with_suffix('')}/*.gz")]
    every = [f for run in runs for f in run]
    loss = [mean([x for act, floor, x in every if keep(act, floor)]) for keep in (
        lambda a, f: a == 1 and f <= 3, lambda a, f: a == 1 and 3 < f < BOSS_FLOOR, lambda a, _: a == 2, lambda a, _: a == 3)]
    share = lambda ok: f"{100 * mean([bool(v) for v in ok]):.0f}%"
    print(report.stem, len(rows), *(f"{v:.1f}" for v in loss),
          share([any(a > 1 or f >= BOSS_FLOOR for a, f, _ in run) for run in runs]),
          share([r["won"] or r["act_index"] >= 2 for r in rows]), share([r["won"] or r["act_index"] >= 3 for r in rows]),
          share([r["won"] for r in rows]), sep="\t")
