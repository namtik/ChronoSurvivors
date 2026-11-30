"""Docs/Benchmark 의 CSV로 최적화 전후 비교 그래프(PNG)를 만든다."""
import csv
import os
import sys

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib import font_manager

ROOT = sys.argv[1] if len(sys.argv) > 1 else "."
DIR = os.path.join(ROOT, "Docs", "Benchmark")

SURFACE = "#fcfcfb"
TEXT = "#0b0b0b"
TEXT2 = "#52514e"
GRID = "#e6e5e0"
BEFORE = "#eb6834"
AFTER = "#2a78d6"

font_manager.fontManager.addfont(r"C:\Windows\Fonts\malgun.ttf")
plt.rcParams.update({
    "font.family": "Malgun Gothic",
    "axes.edgecolor": GRID,
    "axes.labelcolor": TEXT2,
    "xtick.color": TEXT2,
    "ytick.color": TEXT2,
    "text.color": TEXT,
    "figure.facecolor": SURFACE,
    "axes.facecolor": SURFACE,
})


def load(name):
    with open(os.path.join(DIR, name), encoding="utf-8") as f:
        return list(csv.DictReader(f))


def col(rows, key):
    return [float(r[key]) for r in rows]


def frame(ax, title, ylabel=None, xlabel=None, gridaxis="y"):
    ax.set_title(title, loc="left", fontsize=12, color=TEXT, pad=10)
    if ylabel:
        ax.set_ylabel(ylabel)
    if xlabel:
        ax.set_xlabel(xlabel)
    ax.grid(True, axis=gridaxis, color=GRID, linewidth=0.8)
    ax.set_axisbelow(True)
    for s in ("top", "right"):
        ax.spines[s].set_visible(False)


def compare(ax, before, after, key, labels, title):
    x = col(before, "enemies")
    ax.set_xscale("log")
    for rows, color, name in ((before, BEFORE, labels[0]), (after, AFTER, labels[1])):
        y = col(rows, key)
        ax.plot(x, y, color=color, linewidth=2, marker="o", markersize=5, label=name)
        ax.text(x[-1], y[-1], f"  {y[-1]:.2f}", color=TEXT2, va="center", fontsize=9)
    ax.set_xticks(x)
    ax.set_xticklabels([f"{int(v):,}" for v in x], fontsize=8)
    ax.minorticks_off()
    ax.legend(frameon=False, loc="upper left")
    frame(ax, title, "ms / 프레임", "적 수")


brute_h, grid_h = load("bench_brute-200.csv"), load("bench_grid-200.csv")
cull_off, cull_on = load("bench_grid-culloff-0.csv"), load("bench_grid-cullon-0.csv")

fig, axes = plt.subplots(2, 2, figsize=(14, 9.5))

compare(axes[0][0], brute_h, grid_h, "combat_ms", ("전수 검사", "균일 격자"),
        "1. 피격 판정 비용 (판정 205개/프레임)")
compare(axes[0][1], cull_off, cull_on, "render_ms", ("전부 그리기", "화면 컬링"),
        "2. 스프라이트 동기화 비용")
compare(axes[1][0], cull_off, cull_on, "avg_frame_ms", ("컬링 전", "컬링 후"),
        "3. 전체 프레임 시간 (일반 상황)")

ax = axes[1][1]
b, a = cull_off[-1], cull_on[-1]
parts = [("스프라이트 동기화", "render_ms"), ("피격 판정", "combat_ms"), ("적 이동", "move_ms"), ("조준 탐색", "target_ms")]


def breakdown(row):
    vals = [float(row[k]) for _, k in parts]
    return vals + [max(0.0, float(row["avg_frame_ms"]) - sum(vals))]


labels = [n for n, _ in parts] + ["기타"]
vb, va = breakdown(b), breakdown(a)
y = list(range(len(labels)))[::-1]
h = 0.36
ax.barh([v + h / 2 for v in y], vb, height=h, color=BEFORE, label=f"컬링 전 ({float(b['avg_frame_ms']):.2f} ms)")
ax.barh([v - h / 2 for v in y], va, height=h, color=AFTER, label=f"컬링 후 ({float(a['avg_frame_ms']):.2f} ms)")
ax.set_yticks(y)
ax.set_yticklabels(labels)
for yi, v in zip(y, vb):
    ax.text(v + 0.03, yi + h / 2, f"{v:.2f}", va="center", color=TEXT2, fontsize=8)
for yi, v in zip(y, va):
    ax.text(v + 0.03, yi - h / 2, f"{v:.2f}", va="center", color=TEXT2, fontsize=8)
ax.set_xlim(0, max(vb) * 1.2)
ax.legend(frameon=False, loc="lower right")
frame(ax, f"4. 적 {int(b['enemies']):,}마리 프레임 구성", xlabel="ms / 프레임", gridaxis="x")

fig.text(0.01, 0.008, "측정: Windows 빌드, -batchmode -nographics (GPU 렌더링 제외), 16:9 카메라, 적 정지와 무적 상태, 구간별 4초 평균",
         color=TEXT2, fontsize=8)
fig.tight_layout(rect=(0, 0.025, 1, 1), h_pad=2.5, w_pad=3)
out = os.path.join(DIR, "benchmark.png")
fig.savefig(out, dpi=150)
print(out)
