#!/usr/bin/env python3
"""Balance sanity check for Bust Wars.

Reads the starting balance values from the JSON block in docs/GDD.md (section 15),
so the GDD stays the single source of truth, then prints key derived numbers:
bust topple times, time-to-kill, structure break times and the gold economy.

Usage: python3 tools/balance_check.py [path/to/GDD.md]
"""

import json
import math
import re
import sys
from pathlib import Path

DEFAULT_GDD = Path(__file__).resolve().parent.parent / "docs" / "GDD.md"


def load_balance(gdd_path):
    """Extract the first ```json block found after the section 15 heading."""
    text = Path(gdd_path).read_text(encoding="utf-8")
    section = text.split("## 15.", 1)[1]
    match = re.search(r"```json\n(.*?)\n```", section, re.S)
    return json.loads(match.group(1))


def hits_to_reach(target, per_hit):
    """Number of hits needed to reach target (inclusive threshold)."""
    return math.ceil(target / per_hit - 1e-9)


def bust_report(cfg):
    bust = cfg["bust"]
    mallet = cfg["weapons"]["mallet"]
    fall = bust["fallAngleDeg"]
    cases = {
        "nu": 1.0,
        "socle renforcé": bust["reinforcedFactor"],
        "socle renforcé + cale": bust["reinforcedFactor"] * bust["wedgeFactor"],
        "mort subite": bust["suddenDeathFactor"],
    }
    print("== Buste : coups de maillet en haut pour atteindre", fall, "°")
    for name, factor in cases.items():
        per_hit = bust["malletTopDeg"] * factor
        hits = hits_to_reach(fall, per_hit)
        secs = (hits - 1) * mallet["cooldownSec"]
        print(f"  {name:<24} {per_hit:5.2f}°/coup  {hits:3d} coups  ~{secs:5.1f} s")

    light = bust["lightHitDeg"]
    print(f"  caisses lancées (buste nu) : {hits_to_reach(fall, light)} caisses")

    # One mallet attacker against one defender pushing back.
    attack_rate = bust["malletTopDeg"] / mallet["cooldownSec"]
    net = attack_rate - bust["pushBackDegPerSec"]
    print(f"  1 maillet ({attack_rate:.2f}°/s) contre 1 pousseur (-{bust['pushBackDegPerSec']}°/s) :", end=" ")
    print(f"net {net:+.2f}°/s, chute en ~{fall / net:.0f} s" if net > 0 else "le défenseur tient")
    bell_hits = hits_to_reach(cfg["structureHp"]["glassBell"], mallet["structureDamage"])
    print(f"  cloche de verre : {bell_hits} coups de maillet avant de pouvoir toucher le buste")


def ttk_report(cfg):
    hp = cfg["player"]["maxHp"]
    print("\n== Temps pour tuer un joueur à", hp, "PV (sans régénération)")
    for name, w in cfg["weapons"].items():
        if "cooldownSec" not in w:
            continue
        hits = hits_to_reach(hp, w["damage"])
        secs = (hits - 1) * w["cooldownSec"]
        print(f"  {name:<8} {hits:3d} coups  ~{secs:5.1f} s  (projection {w['knockbackM']} m)")
    bow = cfg["weapons"]["bow"]
    hits = hits_to_reach(hp, bow["damageMax"])
    print(f"  {'bow':<8} {hits:3d} flèches pleine charge  ~{(hits) * bow['chargeSec']:.1f} s")


def structure_report(cfg):
    w = cfg["weapons"]
    tools = {"main": w["hand"], "batte": w["bat"], "maillet": w["mallet"], "pioche": w["pickaxe"]}
    print("\n== Coups pour casser une construction")
    print("  " + " " * 14 + "".join(f"{t:>9}" for t in tools))
    for piece, hp in cfg["structureHp"].items():
        row = "".join(f"{hits_to_reach(hp, t['structureDamage']):>9}" for t in tools.values())
        print(f"  {piece:<14}{row}")


def economy_report(cfg):
    eco, match = cfg["economy"], cfg["match"]
    prep, tension, sudden = match["prepSec"], match["tensionAtSec"], match["suddenDeathAtSec"]
    print("\n== Économie (or par minute, générateur de base, par joueur)")
    per_player = 60 / eco["baseGenIntervalPerPlayerSec"]
    print(f"  base : {per_player:.0f} or/min par joueur, quel que soit le format")
    center_per_min = 60 / (eco["baseGenIntervalPerPlayerSec"] / 2) * eco["centerGenSpeedFactor"]
    print(f"  centre : {center_per_min:.0f} or/min à se partager")

    # Gold produced from end of prep to sudden death, tension multiplier after tensionAtSec.
    normal_min = (tension - prep) / 60
    tension_min = (sudden - tension) / 60
    f = eco["tensionGenFactor"]
    base_total = per_player * (normal_min + tension_min * f) + match["startGoldPerPlayer"]
    center_total = center_per_min * (normal_min + tension_min * f)
    print(f"  jusqu'à la mort subite : ~{base_total:.0f} or par joueur (base seule)")
    print(f"  jusqu'à la mort subite : ~{center_total:.0f} or produits au centre")
    mallet = cfg["weapons"]["mallet"]["price"]
    wait = max(0, mallet - match["startGoldPerPlayer"]) / per_player
    print(f"  premier maillet (base seule) : ~{wait:.1f} min après la préparation")

    rare = (tension - prep) / eco["rareSpawnSec"] + (sudden - tension) / eco["rareSpawnTensionSec"]
    pool = len(cfg["rareItems"]["pool"])
    print(f"  objets rares avant la mort subite : ~{rare:.0f} ({rare / pool:.0f} de chaque, pool de {pool})")


def main():
    gdd = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_GDD
    cfg = load_balance(gdd)
    bust_report(cfg)
    ttk_report(cfg)
    structure_report(cfg)
    economy_report(cfg)


if __name__ == "__main__":
    main()
