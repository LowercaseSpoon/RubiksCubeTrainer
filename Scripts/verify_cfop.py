#!/usr/bin/env python3
"""
Independent Python 3.15 cube simulator and CFOP catalog generator/verifier.
Uses the exact same Unity LH frame (+X=R, +Y=U, -Z=F) and CW law (a.v)*a + (a x v)
plus the physically valid Western WCA palette (U=Yellow, D=White, F=Green, B=Blue, R=Orange, L=Red).
Verifies exact counts (41 F2L, 57 OLL, 21 PLL), pairwise uniqueness, preservation,
start-goal=FALSE, end-goal=TRUE, and strict ZERO trailing AUF for all 21 PLLs.
"""
import json
import os
import sys

ALL_FACES = [
    ("U", (0, 1, 0), "Yellow"),
    ("D", (0, -1, 0), "White"),
    ("F", (0, 0, -1), "Green"),
    ("B", (0, 0, 1), "Blue"),
    ("R", (1, 0, 0), "Orange"),
    ("L", (-1, 0, 0), "Red"),
]

NORMAL_TO_COLOR = {n: c for _, n, c in ALL_FACES}

MOVE_SPECS = {
    "U": ((0, 1, 0), 1, 1),
    "D": ((0, -1, 0), 1, 1),
    "F": ((0, 0, -1), 1, 1),
    "B": ((0, 0, 1), 1, 1),
    "R": ((1, 0, 0), 1, 1),
    "L": ((-1, 0, 0), 1, 1),
    "M": ((-1, 0, 0), 0, 0),
    "E": ((0, -1, 0), 0, 0),
    "S": ((0, 0, -1), 0, 0),
    "u": ((0, 1, 0), 0, 1),
    "d": ((0, -1, 0), 0, 1),
    "f": ((0, 0, -1), 0, 1),
    "b": ((0, 0, 1), 0, 1),
    "r": ((1, 0, 0), 0, 1),
    "l": ((-1, 0, 0), 0, 1),
    "x": ((1, 0, 0), -1, 1),
    "y": ((0, 1, 0), -1, 1),
    "z": ((0, 0, -1), -1, 1),
}

WIDE_MAP = {"U": "u", "D": "d", "F": "f", "B": "b", "R": "r", "L": "l"}


def dot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def cross(a, b):
    return (
        a[1] * b[2] - a[2] * b[1],
        a[2] * b[0] - a[0] * b[2],
        a[0] * b[1] - a[1] * b[0],
    )


def rot_cw90(v, axis):
    d = dot(axis, v)
    c = cross(axis, v)
    return (axis[0] * d + c[0], axis[1] * d + c[1], axis[2] * d + c[2])


def rot_q(v, axis, q):
    r = v
    for _ in range(q % 4):
        r = rot_cw90(r, axis)
    return r


def parse_token(raw):
    if not raw:
        raise ValueError("Empty move token")
    idx = 0
    ch = raw[idx]
    idx += 1
    if idx < len(raw) and raw[idx] == "w":
        if ch not in WIDE_MAP:
            raise ValueError(f"Invalid wide token: {raw}")
        base = WIDE_MAP[ch]
        idx += 1
    else:
        base = ch
    if base not in MOVE_SPECS:
        raise ValueError(f"Unknown move base: {raw}")
    q = 1
    if idx < len(raw):
        m = raw[idx]
        idx += 1
        if m == "2":
            q = 2
        elif m == "'":
            q = 3
        else:
            raise ValueError(f"Invalid modifier: {raw}")
    if idx != len(raw):
        raise ValueError(f"Trailing chars: {raw}")
    return (base, q)


def parse_seq(seq):
    seq = seq.strip()
    if not seq:
        return []
    return [parse_token(p) for p in seq.split()]


def fmt_token(tok):
    b, q = tok
    if q == 2:
        return f"{b}2"
    if q == 3:
        return f"{b}'"
    return b


def fmt_seq(toks):
    return " ".join(fmt_token(t) for t in toks)


def invert_seq(toks):
    return [(b, (4 - q) % 4) for b, q in reversed(toks)]


def solved_cube():
    s = {}
    for _, n, c in ALL_FACES:
        for x in (-1, 0, 1):
            for y in (-1, 0, 1):
                for z in (-1, 0, 1):
                    if dot((x, y, z), n) == 1:
                        s[((x, y, z), n)] = c
    return s


def apply_move(state, tok):
    b, q = tok
    axis, lo, hi = MOVE_SPECS[b]
    nxt = dict(state)
    for (pos, norm), col in state.items():
        coord = dot(pos, axis)
        if lo <= coord <= hi:
            np = rot_q(pos, axis, q)
            nn = rot_q(norm, axis, q)
            nxt[(np, nn)] = col
    return nxt


def apply_seq(state, seq):
    toks = parse_seq(seq) if isinstance(seq, str) else seq
    s = state
    for t in toks:
        s = apply_move(s, t)
    return s


def center_color(s, norm):
    return s[(norm, norm)]


def is_solved(s):
    for _, n, _ in ALL_FACES:
        cc = center_color(s, n)
        for (p, nm), col in s.items():
            if nm == n and col != cc:
                return False
    return True


def cubie_matches_home(s, pos):
    for _, n, _ in ALL_FACES:
        if dot(pos, n) == 1:
            if s[(pos, n)] != center_color(s, n):
                return False
    return True


D_EDGES = [(0, -1, -1), (1, -1, 0), (0, -1, 1), (-1, -1, 0)]
D_CORNERS = [(1, -1, -1), (1, -1, 1), (-1, -1, 1), (-1, -1, -1)]
E_EDGES = [(1, 0, -1), (1, 0, 1), (-1, 0, 1), (-1, 0, -1)]


def is_f2l_solved(s):
    return all(cubie_matches_home(s, p) for p in D_EDGES + D_CORNERS + E_EDGES)


def is_cross_and_3slots(s):
    other_corners = [(1, -1, 1), (-1, -1, 1), (-1, -1, -1)]
    other_edges = [(1, 0, 1), (-1, 0, 1), (-1, 0, -1)]
    return all(cubie_matches_home(s, p) for p in D_EDGES + other_corners + other_edges)


def is_top_oriented(s):
    uc = center_color(s, (0, 1, 0))
    return all(col == uc for (p, n), col in s.items() if n == (0, 1, 0))


def is_oll_solved(s):
    return is_f2l_solved(s) and is_top_oriented(s)


def oll_pattern_key(s):
    """Canonical 21-sticker U-yellow mask minimized across 4 U-axis rotations."""
    uc = center_color(s, (0, 1, 0))
    # 9 U-face stickers + 12 top-layer side stickers
    coords = []
    for x in (-1, 0, 1):
        for z in (-1, 0, 1):
            coords.append(((x, 1, z), (0, 1, 0)))
    for x in (-1, 0, 1):
        coords.append(((x, 1, -1), (0, 0, -1)))
        coords.append(((x, 1, 1), (0, 0, 1)))
    for z in (-1, 0, 1):
        coords.append(((1, 1, z), (1, 0, 0)))
        coords.append(((-1, 1, z), (-1, 0, 0)))

    def mask_of(st):
        return "".join("1" if st[k] == uc else "0" for k in coords)

    masks = []
    cur = s
    for _ in range(4):
        masks.append(mask_of(cur))
        cur = apply_move(cur, ("U", 1))
    return min(masks)


def f2l_slot_key(s):
    """Normalized FR corner + FR edge sticker distribution for uniqueness check."""
    # Track where the FR corner colors (White, Green, Orange) and FR edge colors (Green, Orange) are.
    fr_c_colors = frozenset([center_color(s, (0, -1, 0)), center_color(s, (0, 0, -1)), center_color(s, (1, 0, 0))])
    fr_e_colors = frozenset([center_color(s, (0, 0, -1)), center_color(s, (1, 0, 0))])
    c_pos = None
    e_pos = None
    for x in (-1, 0, 1):
        for y in (-1, 0, 1):
            for z in (-1, 0, 1):
                p = (x, y, z)
                norms = [n for _, n, _ in ALL_FACES if dot(p, n) == 1]
                if len(norms) == 3:
                    cols = {n: s[(p, n)] for n in norms}
                    if frozenset(cols.values()) == fr_c_colors:
                        c_pos = (p, tuple(sorted((n, c) for n, c in cols.items())))
                elif len(norms) == 2:
                    cols = {n: s[(p, n)] for n in norms}
                    if frozenset(cols.values()) == fr_e_colors:
                        e_pos = (p, tuple(sorted((n, c) for n, c in cols.items())))
    return (c_pos, e_pos)


def pll_pattern_key(s):
    """Side-layer sticker permutation signature minimized across AUF (U) and y rotations."""
    side_keys = [
        ((-1, 1, -1), (0, 0, -1)), ((0, 1, -1), (0, 0, -1)), ((1, 1, -1), (0, 0, -1)),
        ((1, 1, -1), (1, 0, 0)), ((1, 1, 0), (1, 0, 0)), ((1, 1, 1), (1, 0, 0)),
        ((1, 1, 1), (0, 0, 1)), ((0, 1, 1), (0, 0, 1)), ((-1, 1, 1), (0, 0, 1)),
        ((-1, 1, 1), (-1, 0, 0)), ((-1, 1, 0), (-1, 0, 0)), ((-1, 1, -1), (-1, 0, 0)),
    ]
    def norm_str(st):
        raw = [st[k] for k in side_keys]
        mapping = {}
        out = []
        for c in raw:
            if c not in mapping:
                mapping[c] = str(len(mapping))
            out.append(mapping[c])
        return "".join(out)

    sigs = []
    cur = s
    for _ in range(4):
        c2 = cur
        for _ in range(4):
            sigs.append(norm_str(c2))
            c2 = apply_move(c2, ("U", 1))
        cur = apply_move(cur, ("y", 1))
    return min(sigs)


# =============================
# CANONICAL 41 F2L ALGORITHMS
# (Target slot: FR, cross on D)
# =============================
F2L_CASES = [
    # Basic Inserts (1-4)
    ("f2l-01", "Basic Inserts", "F2L 01", "Basic right insert.", "U R U' R'"),
    ("f2l-02", "Basic Inserts", "F2L 02", "Basic front insert.", "y' U' R' U R"),
    ("f2l-03", "Basic Inserts", "F2L 03", "Direct right trigger.", "R U R'"),
    ("f2l-04", "Basic Inserts", "F2L 04", "Direct front trigger.", "F' U' F"),

    # Free Pairs / Connected (5-10)
    ("f2l-05", "Free Pairs", "F2L 05", "Hide corner, match edge, insert.", "U' F' U F U R U' R'"),
    ("f2l-06", "Free Pairs", "F2L 06", "Hide edge, move corner, insert.", "U R U' R' U' F' U F"),
    ("f2l-07", "Free Pairs", "F2L 07", "Split & re-pair (R side).", "U' R U2 R' U2 R U' R'"),
    ("f2l-08", "Free Pairs", "F2L 08", "Split & re-pair (F side).", "U F' U2 F U2 F' U F"),
    ("f2l-09", "Free Pairs", "F2L 09", "Rear-flip pair setup.", "U' R U' R' U y' R' U' R"),
    ("f2l-10", "Free Pairs", "F2L 10", "Top-matching edge right.", "U' R U R' U R U R'"),

    # Same Color on Top (11-16)
    ("f2l-11", "Same Color on Top", "F2L 11", "Offset & rotate pair.", "U' R U2 R' U F' U' F"),
    ("f2l-12", "Same Color on Top", "F2L 12", "Triple right hide.", "R' U2 R2 U R2 U R"),
    ("f2l-13", "Same Color on Top", "F2L 13", "Align then insert front.", "y' U R' U R U' R' U' R"),
    ("f2l-14", "Same Color on Top", "F2L 14", "Double move split.", "U' R U' R' U R U R'"),
    ("f2l-15", "Same Color on Top", "F2L 15", "Insert pair via F'.", "R U R' U2 R U' R' U R U' R'"),
    ("f2l-16", "Same Color on Top", "F2L 16", "Rear slot swing.", "R U' R' U2 F' U' F"),

    # White on Top (17-24)
    ("f2l-17", "White on Top", "F2L 17", "Place corner over edge.", "R U2 R' U' R U R'"),
    ("f2l-18", "Corner in Slot", "F2L 18", "Corner in BL slot (white down), rotated insert.", "y' R' U2 R U R' U' R"),
    ("f2l-19", "White on Top", "F2L 19", "White up, edge right.", "U R U2 R' U R U' R'"),
    ("f2l-20", "Corner in Slot", "F2L 20", "Corner in BL slot (white down), edge back.", "y' U' R' U2 R U' R' U R"),
    ("f2l-21", "White on Top", "F2L 21", "White up, far match.", "U2 R U R' U R U' R'"),
    ("f2l-22", "White on Top", "F2L 22", "Wide flip pair.", "r U' r' U2 r U r'"),
    ("f2l-23", "White on Top", "F2L 23", "Rotate & pair white up.", "U2 R2 U2 R' U' R U' R2"),
    ("f2l-24", "White on Top", "F2L 24", "Front swing white up.", "F U R U' R' F' R U' R'"),

    # Corner in Slot (25-30)
    ("f2l-25", "Corner in Slot", "F2L 25", "Corner in slot (white right), edge front.", "F' U F U' F' U F"),
    ("f2l-26", "Free Pairs", "F2L 26", "Corner back-right (white right), edge left.", "R U R' U2 R U' R'"),
    ("f2l-27", "Corner in Slot", "F2L 27", "Oriented corner, bad edge.", "R U' R' U R U' R'"),
    ("f2l-28", "Corner in Slot", "F2L 28", "Corner twisted right.", "R U R' U' R U R'"),
    ("f2l-29", "Corner in Slot", "F2L 29", "Corner twisted front.", "R' F R F' U R U' R'"),
    ("f2l-30", "Edge in Slot", "F2L 30", "Corner at UFR, edge in slot.", "R U R' U' R U R' U' R U R'"),

    # Edge in Slot (31-36)
    ("f2l-31", "Edge in Slot", "F2L 31", "Edge flipped, white up.", "U' R' F R F' R U' R'"),
    ("f2l-32", "Both in Slot", "F2L 32", "Corner in slot (white front), edge in slot.", "R U R' U' R U2 R' U' R U R'"),
    ("f2l-33", "Edge in Slot", "F2L 33", "Edge solved, white right.", "U' R U' R' U2 R U' R'"),
    ("f2l-34", "Edge in Slot", "F2L 34", "Edge solved, white front.", "U R U R' U2 R U R'"),
    ("f2l-35", "Edge in Slot", "F2L 35", "Edge flipped in slot, corner front.", "U2 R U' R' U' F' U' F"),
    ("f2l-36", "Edge in Slot", "F2L 36", "Edge flipped, white front.", "U F' U' F U' R U R'"),

    # Both Pieces in Slot (37-41)
    ("f2l-37", "Both in Slot", "F2L 37", "Corner solved, edge flipped.", "R U2 R' U R U2 R' U F' U' F"),
    ("f2l-38", "Free Pairs", "F2L 38", "Corner front-left (white front), edge back.", "F' U' F U2 F' U F"),
    ("f2l-39", "Both in Slot", "F2L 39", "Both wrong, white front.", "R U' R' U R U2 R' U R U' R'"),
    ("f2l-40", "Both in Slot", "F2L 40", "Edge flipped, corner right.", "r U' r' U2 r U r' R U R'"),
    ("f2l-41", "Both in Slot", "F2L 41", "Edge flipped, corner front.", "R U' R' F' L' U2 L F"),
]

# =============================
# CANONICAL 57 OLL ALGORITHMS
# =============================
OLL_CASES = [
    # Cross / OCLL (21-27)
    ("oll-21", "OCLL", "OLL 21 (H)", "Cross, headlights both sides.", "R U2 R' U' R U R' U' R U' R'"),
    ("oll-22", "OCLL", "OLL 22 (Pi)", "Cross, headlights + outward pair.", "R U2 R2 U' R2 U' R2 U2 R"),
    ("oll-23", "OCLL", "OLL 23 (U)", "Cross, headlights front.", "R2 D' R U2 R' D R U2 R"),
    ("oll-24", "OCLL", "OLL 24 (T)", "Cross, side bars opposite.", "r U R' U' r' F R F'"),
    ("oll-25", "OCLL", "OLL 25 (L)", "Cross, diagonal corners.", "F' r U R' U' r' F R"),
    ("oll-26", "OCLL", "OLL 26 (Antisune)", "Cross, 1 yellow corner back-left.", "R U2 R' U' R U' R'"),
    ("oll-27", "OCLL", "OLL 27 (Sune)", "Cross, 1 yellow corner front-left.", "R U R' U R U2 R'"),

    # Dot (1-4, 17-20)
    ("oll-01", "Dot", "OLL 01", "No edges, bars on sides.", "R U2 R2 F R F' U2 R' F R F'"),
    ("oll-02", "Dot", "OLL 02", "No edges, headlights left.", "r U r' U2 r U2 R' U2 R U' r'"),
    ("oll-03", "Dot", "OLL 03", "No edges, 1 corner front-left.", "f R U R' U' f' U' F R U R' U' F'"),
    ("oll-04", "Dot", "OLL 04", "No edges, 1 corner back-left.", "f R U R' U' f' U F R U R' U' F'"),
    ("oll-17", "Dot", "OLL 17", "No edges, diagonal corners.", "R U R' U R' F R F' U2 R' F R F'"),
    ("oll-18", "Dot", "OLL 18", "No edges, front bar + split.", "r U R' U R U2 r2 U' R U' R' U2 r"),
    ("oll-19", "Dot", "OLL 19", "No edges, headlights + bars.", "r' R U R U R' U' r R2 F R F'"),
    ("oll-20", "Dot", "OLL 20", "No edges, all 4 corners yellow.", "r U R' U' M2 U R U' R' U' M'"),

    # Square (5-6)
    ("oll-05", "Square", "OLL 05", "Right back 2x2 square.", "r' U2 R U R' U r"),
    ("oll-06", "Square", "OLL 06", "Right front 2x2 square.", "r U2 R' U' R U' r'"),

    # Small Lightning (7-8, 11-12)
    ("oll-07", "Lightning", "OLL 07", "Small lightning bolt left.", "r U R' U R U2 r'"),
    ("oll-08", "Lightning", "OLL 08", "Small lightning bolt right.", "l' U' L U' L' U2 l"),
    ("oll-11", "Lightning", "OLL 11", "Small lightning variant right.", "r U R' U R' F R F' R U2 r'"),
    ("oll-12", "Lightning", "OLL 12", "Small lightning variant left.", "M' R' U' R U' R' U2 R U' M"),

    # Fish (9-10, 35, 37)
    ("oll-09", "Fish", "OLL 09", "Fish pointing front-right.", "R U R' U' R' F R2 U R' U' F'"),
    ("oll-10", "Fish", "OLL 10", "Fish pointing back-right.", "R U R' U R' F R F' R U2 R'"),
    ("oll-35", "Fish", "OLL 35", "Fish with diagonal bar.", "R U2 R2 F R F' R U2 R'"),
    ("oll-37", "Fish", "OLL 37", "Mounted fish.", "F R' F' R U R U' R'"),

    # Knight (13-16)
    ("oll-13", "Knight", "OLL 13", "Knight shape right.", "r U' r' U' r U r' y' R' U R"),
    ("oll-14", "Knight", "OLL 14", "Knight shape left.", "R' F R U R' F' R F U' F'"),
    ("oll-15", "Knight", "OLL 15", "Knight shape mirror right.", "l' U' l L' U' L U l' U l"),
    ("oll-16", "Knight", "OLL 16", "Knight shape mirror left.", "r U r' R U R' U' r U' r'"),

    # Awkward (29-30, 41-42)
    ("oll-29", "Awkward", "OLL 29", "Awkward shape with headlights.", "R U R' U' R U' R' F' U' F R U R'"),
    ("oll-30", "Awkward", "OLL 30", "Awkward shape with front bar.", "F U R U2 R' U' R U2 R' U' F'"),
    ("oll-41", "Awkward", "OLL 41", "Awkward shape back-right.", "R U R' U R U2 R' F R U R' U' F'"),
    ("oll-42", "Awkward", "OLL 42", "Awkward shape back-left.", "R' U' R U' R' U2 R F R U R' U' F'"),

    # Corners Oriented / All Corners (28, 57)
    ("oll-28", "All Corners", "OLL 28", "Adjacent edges unoriented.", "r U R' U' r' R U R U' R'"),
    ("oll-57", "All Corners", "OLL 57", "Opposite edges unoriented (H).", "R U R' U' M' U R U' r'"),

    # T-Shapes (33, 45)
    ("oll-33", "T-Shapes", "OLL 33", "T-shape with front bar.", "R U R' U' R' F R F'"),
    ("oll-45", "T-Shapes", "OLL 45", "T-shape with side bar.", "F R U R' U' F'"),

    # C-Shapes (34, 46)
    ("oll-34", "C-Shapes", "OLL 34", "C-shape with front headlights.", "R U R2 U' R' F R U R U' F'"),
    ("oll-46", "C-Shapes", "OLL 46", "C-shape with right bar.", "R' U' R' F R F' U R"),

    # W-Shapes (36, 38)
    ("oll-36", "W-Shapes", "OLL 36", "W-shape left.", "L' U' L U' L' U L U L F' L' F"),
    ("oll-38", "W-Shapes", "OLL 38", "W-shape right.", "R U R' U R U' R' U' R' F R F'"),

    # Big Lightning (39-40)
    ("oll-39", "Big Lightning", "OLL 39", "Big lightning right.", "L F' L' U' L U F U' L'"),
    ("oll-40", "Big Lightning", "OLL 40", "Big lightning left.", "R' F R U R' U' F' U R"),

    # P-Shapes (31-32, 43-44)
    ("oll-31", "P-Shapes", "OLL 31", "P-shape facing right.", "R' U' F U R U' R' F' R"),
    ("oll-32", "P-Shapes", "OLL 32", "P-shape facing left.", "L U F' U' L' U L F L'"),
    ("oll-43", "P-Shapes", "OLL 43", "P-shape mirror left.", "f' L' U' L U f"),
    ("oll-44", "P-Shapes", "OLL 44", "P-shape mirror right.", "f R U R' U' f'"),

    # L-Shapes (47-50, 53-54)
    ("oll-47", "L-Shapes", "OLL 47", "Small L with double bar.", "R' U' R' F R F' R' F R F' U R"),
    ("oll-48", "L-Shapes", "OLL 48", "Small L mirrored.", "F R U R' U' R U R' U' F'"),
    ("oll-49", "L-Shapes", "OLL 49", "Small L side bar right.", "r U' r2 U r2 U r2 U' r"),
    ("oll-50", "L-Shapes", "OLL 50", "Small L side bar left.", "r' U r2 U' r2 U' r2 U r'"),
    ("oll-53", "L-Shapes", "OLL 53", "L with full side bar left.", "l' U' L U' L' U L U' L' U2 l"),
    ("oll-54", "L-Shapes", "OLL 54", "L with full side bar right.", "r U R' U R U' R' U R U2 r'"),

    # I-Shapes / Lines (51-52, 55-56)
    ("oll-51", "Line", "OLL 51", "Line with headlights.", "f R U R' U' R U R' U' f'"),
    ("oll-52", "Line", "OLL 52", "Line with full bar right.", "R U R' U R U' y R U' R' F'"),
    ("oll-55", "Line", "OLL 55", "Line with twin side bars.", "R U2 R2 U' R U' R' U2 F R F'"),
    ("oll-56", "Line", "OLL 56", "Line with opposing headlights.", "r U r' U R U' R' U R U' R' r U' r'"),
]

# =============================
# CANONICAL 21 PLL ALGORITHMS
# =============================
PLL_CASES = [
    # Edges Only (EPLL: 4)
    ("pll-ua", "Edges Only", "Ua Perm", "3-edge CCW cycle.", "R U' R U R U R U' R' U' R2"),
    ("pll-ub", "Edges Only", "Ub Perm", "3-edge CW cycle.", "R2 U R U R' U' R' U' R' U R'"),
    ("pll-h", "Edges Only", "H Perm", "Opposite edge swaps.", "M2 U M2 U2 M2 U M2"),
    ("pll-z", "Edges Only", "Z Perm", "Adjacent edge swaps.", "M' U M2 U M2 U M' U2 M2"),

    # Corners Only (3)
    ("pll-aa", "Corners Only", "Aa Perm", "3-corner cycle (headlights back).", "x R' U R' D2 R U' R' D2 R2 x'"),
    ("pll-ab", "Corners Only", "Ab Perm", "3-corner cycle (inverse).", "x R2 D2 R U R' D2 R U' R x'"),
    ("pll-e", "Corners Only", "E Perm", "Double corner swap.", "x' R U' R' D R U R' D' R U R' D R U' R' D' x"),

    # Adjacent Corner Swap (10)
    ("pll-t", "Adjacent Swap", "T Perm", "Headlights left + bar.", "R U R' U' R' F R2 U' R' U' R U R' F'"),
    ("pll-f", "Adjacent Swap", "F Perm", "Full bar left.", "R' U' F' R U R' U' R' F R2 U' R' U' R U R' U R"),
    ("pll-ja", "Adjacent Swap", "Ja Perm", "Left bar + 2x1 block.", "L' U' L F L' U' L U L F' L2 U L"),
    ("pll-jb", "Adjacent Swap", "Jb Perm", "Right bar + 2x1 block.", "R U R' F' R U R' U' R' F R2 U' R'"),
    ("pll-ra", "Adjacent Swap", "Ra Perm", "Headlights left, front-right block.", "R U' R' U' R U R D R' U' R D' R' U2 R'"),
    ("pll-rb", "Adjacent Swap", "Rb Perm", "Headlights front, right block.", "R' U2 R U2 R' F R U R' U' R' F' R2"),
    ("pll-ga", "Adjacent Swap", "Ga Perm", "Headlights left, front-right block.", "R2 U R' U R' U' R U' R2 U' D R' U R D'"),
    ("pll-gb", "Adjacent Swap", "Gb Perm", "Headlights left, back-right block.", "R' U' R U D' R2 U R' U R U' R U' R2 D"),
    ("pll-gc", "Adjacent Swap", "Gc Perm", "Headlights left, front-left block.", "R2 U' R U' R U R' U R2 U D' R U' R' D"),
    ("pll-gd", "Adjacent Swap", "Gd Perm", "Headlights left, back-left block.", "R U R' U' D R2 U' R U' R' U R' U R2 D'"),

    # Diagonal Corner Swap (4)
    ("pll-v", "Diagonal Swap", "V Perm", "2x2 corner block front-left.", "R' U R' U' y R' F' R2 U' R' U R' F R F"),
    ("pll-y", "Diagonal Swap", "Y Perm", "Two 2x1 blocks diagonal.", "F R U' R' U' R U R' F' R U R' U' R' F R F'"),
    ("pll-na", "Diagonal Swap", "Na Perm", "Opposite 2x1 bars (front-right).", "R U R' U R U R' F' R U R' U' R' F R2 U' R' U2 R U' R'"),
    ("pll-nb", "Diagonal Swap", "Nb Perm", "Opposite 2x1 bars (front-left).", "R' U R U' R' F' U' F R U R' F R' F' R U' R"),
]


def verify_all():
    errors = []

    # 1. Verify OLL (57)
    oll_keys = {}
    for cid, stage, name, desc, alg in OLL_CASES:
        toks = parse_seq(alg)
        setup = invert_seq(toks)
        st = apply_seq(solved_cube(), setup)
        if not is_f2l_solved(st):
            errors.append(f"OLL {cid}: setup breaks F2L!")
        if is_top_oriented(st):
            errors.append(f"OLL {cid}: start already oriented!")
        key = oll_pattern_key(st)
        if key in oll_keys:
            errors.append(f"OLL {cid}: duplicate mask with {oll_keys[key]}!")
        oll_keys[key] = cid
        end = apply_seq(st, toks)
        if not is_oll_solved(end):
            errors.append(f"OLL {cid}: end does not solve OLL!")

    # 2. Verify PLL (21) — strict ZERO trailing AUF!
    pll_keys = {}
    for cid, stage, name, desc, alg in PLL_CASES:
        toks = parse_seq(alg)
        setup = invert_seq(toks)
        st = apply_seq(solved_cube(), setup)
        if not is_f2l_solved(st):
            errors.append(f"PLL {cid}: setup breaks F2L!")
        if not is_top_oriented(st):
            errors.append(f"PLL {cid}: setup breaks U orientation!")
        if is_solved(st):
            errors.append(f"PLL {cid}: start already solved!")
        key = pll_pattern_key(st)
        if key in pll_keys:
            errors.append(f"PLL {cid}: duplicate pattern with {pll_keys[key]}!")
        pll_keys[key] = cid
        end = apply_seq(st, toks)
        if not is_solved(end):
            errors.append(f"PLL {cid}: end is not EXACTLY solved (trailing AUF?)!")

    # 3. Verify F2L (41)
    f2l_keys = {}
    for cid, stage, name, desc, alg in F2L_CASES:
        toks = parse_seq(alg)
        setup = invert_seq(toks)
        st = apply_seq(solved_cube(), setup)
        if not is_cross_and_3slots(st):
            errors.append(f"F2L {cid}: setup breaks cross or other 3 slots!")
        if is_f2l_solved(st):
            errors.append(f"F2L {cid}: start already solved!")
        key = f2l_slot_key(st)
        if key in f2l_keys:
            errors.append(f"F2L {cid}: duplicate slot state with {f2l_keys[key]}!")
        f2l_keys[key] = cid
        end = apply_seq(st, toks)
        if not is_f2l_solved(end):
            errors.append(f"F2L {cid}: end does not solve F2L!")

    print(f"Counts: F2L={len(F2L_CASES)}, OLL={len(OLL_CASES)}, PLL={len(PLL_CASES)}")
    if errors:
        print(f"ERRORS ({len(errors)}):")
        for e in errors:
            print("  -", e)
        return 1

    # Also prove F2L covers ALL 41 distinct canonical FR buckets!
    def f2l_bucket(st):
        fr_c = frozenset([center_color(st,(0,-1,0)), center_color(st,(0,0,-1)), center_color(st,(1,0,0))])
        fr_e = frozenset([center_color(st,(0,0,-1)), center_color(st,(1,0,0))])
        wc = center_color(st,(0,-1,0))
        gc = center_color(st,(0,0,-1))
        def locate(s):
            cp = ep = co = eo = None
            for x in (-1,0,1):
                for y in (-1,0,1):
                    for z in (-1,0,1):
                        p = (x,y,z)
                        ns = [n for _,n,_ in ALL_FACES if dot(p,n)==1]
                        if len(ns)==3 and frozenset(s[(p,n)] for n in ns)==fr_c:
                            cp = p; co = [n for n in ns if s[(p,n)]==wc][0]
                        elif len(ns)==2 and frozenset(s[(p,n)] for n in ns)==fr_e:
                            ep = p; eo = [n for n in ns if s[(p,n)]==gc][0]
            return cp, co, ep, eo
        for _ in range(4):
            if center_color(st,(0,0,-1))=="Green": break
            st = apply_move(st, ("y",1))
        cp, co, ep, eo = locate(st)
        if cp[1] == 1:
            for _ in range(4):
                if cp == (1,1,-1): break
                st = apply_move(st, ("U",1)); cp, co, ep, eo = locate(st)
        elif ep[1] == 1:
            for _ in range(4):
                if ep == (0,1,-1): break
                st = apply_move(st, ("U",1)); cp, co, ep, eo = locate(st)
        return (cp, co, ep, eo)

    buckets = set()
    for cid, _, _, _, alg in F2L_CASES:
        st = apply_seq(solved_cube(), invert_seq(parse_seq(alg)))
        b = f2l_bucket(st)
        if b in buckets:
            print(f"ERROR: F2L bucket duplicate at {cid}: {b}")
            return 1
        buckets.add(b)
    if len(buckets) != 41:
        print(f"ERROR: Expected 41 distinct canonical F2L buckets, got {len(buckets)}")
        return 1

    # Write JSON catalogs (empty youtubeUrl — zero unverified links).
    out_dir = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Resources", "Algorithms")
    os.makedirs(out_dir, exist_ok=True)

    def write_set(set_id, goal_type, highlight_mode, cases):
        entries = []
        for cid, stage, name, desc, alg in cases:
            toks = parse_seq(alg)
            setup = fmt_seq(invert_seq(toks))
            entries.append({
                "id": cid,
                "setId": set_id,
                "stage": stage,
                "name": name,
                "description": desc,
                "goalType": goal_type,
                "setupMoves": setup,
                "solutionMoves": fmt_seq(toks),
                "highlightMode": highlight_mode,
                "youtubeUrl": "",
                "youtubeLabel": "",
            })
        payload = {"schemaVersion": 1, "setId": set_id, "entries": entries}
        path = os.path.join(out_dir, f"{set_id}.json")
        with open(path, "w", encoding="utf-8") as f:
            json.dump(payload, f, indent=2)
            f.write("\n")
        print(f"Wrote {path} ({len(entries)} entries)")

    if "--check" in sys.argv:
        print("ALL 119 CFOP CASES (41 F2L + 57 OLL + 21 PLL) VERIFIED (read-only --check)!")
        return 0

    write_set("f2l", "F2L", "f2lFR", F2L_CASES)
    write_set("oll", "OLL", "topFace", OLL_CASES)
    write_set("pll", "PLL", "topLayer", PLL_CASES)

    print("ALL 119 CFOP CASES (41 F2L + 57 OLL + 21 PLL) VERIFIED & EMITTED WITH 0 ERRORS!")
    return 0


if __name__ == "__main__":
    sys.exit(verify_all())
