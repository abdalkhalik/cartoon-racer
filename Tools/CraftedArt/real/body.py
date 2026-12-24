"""Realistic people for Cartoon Racer, step 1: body and face from the MakeHuman CC0 base mesh.
usage: python -I body.py <mh folder> ...   (imported by person.py)"""
import numpy as np, json, os, re

def load_obj(path):
    V, T, F, G, g = [], [], [], [], ''
    for ln in open(path, encoding='utf-8', errors='replace'):
        if ln.startswith('v '): V.append([float(x) for x in ln.split()[1:4]])
        elif ln.startswith('vt '): T.append([float(x) for x in ln.split()[1:3]])
        elif ln.startswith('g '): g = ln[2:].strip()
        elif ln.startswith('f '):
            q = [tuple(int(a) - 1 if a else -1 for a in (p.split('/') + [''])[:2]) for p in ln.split()[1:]]
            if len(q) == 3: q.append(q[2])
            F.append(q); G.append(g)
    F = np.array(F); return np.array(V), np.array(T), F[..., 0], F[..., 1], np.array(G)

def target(root, name):
    I, D = [], []
    for ln in open(os.path.join(root, 'targets', name + '.target'), encoding='utf-8', errors='replace'):
        p = ln.split()
        if len(p) == 4 and p[0].isdigit(): I.append(int(p[0])); D.append([float(x) for x in p[1:]])
    return np.array(I, int), np.array(D).reshape(-1, 3)

class Body:
    def __init__(s, root, mix, height):
        s.V, s.T, s.F, s.FT, s.G = load_obj(os.path.join(root, '3dobjs/base.obj'))
        for n, w in mix.items():
            if w:
                i, d = target(root, n); np.add.at(s.V, i, d * w)
        sk = json.load(open(os.path.join(root, 'rigs/default.mhskel'))); s.sk = sk
        W = json.load(open(os.path.join(root, 'rigs/default_weights.mhw')))['weights']
        b = np.unique(s.F[s.G == 'body']); lo, hi = s.V[b, 1].min(), s.V[b, 1].max(); k = height / (hi - lo)
        s.V = (s.V - [0, lo, 0]) * k; s.k = k; s.height = height
        s.bones = list(sk['bones']); s.W = np.zeros((len(s.V), len(s.bones)), np.float32)
        for n, l in W.items():
            if n in sk['bones']:
                a = np.array(l); s.W[a[:, 0].astype(int), s.bones.index(n)] = a[:, 1]
        s.W /= np.maximum(s.W.sum(1, keepdims=True), 1e-9)
    def J(s, bone, end='head'): return s.V[s.sk['joints'][s.sk['bones'][bone][end]]].mean(0)
    def pose(s, rot):
        """rot: {bone: 3x3 world rotation about its head, applied on top of the parents}. Linear blend skinning."""
        J0 = {b: s.J(b) for b in s.bones}; M = {}
        def world(b):
            if b in M: return M[b]
            p = s.sk['bones'][b]['parent']; R, t = world(p) if p else (np.eye(3), np.zeros(3)); h = J0[b]
            if b in rot: Q = rot[b]; nh = R @ h + t; R2 = Q @ R; M[b] = (R2, nh - R2 @ h)
            else: M[b] = (R, t)
            return M[b]
        out = np.zeros_like(s.V)
        for i, b in enumerate(s.bones):
            w = s.W[:, i]; m = w > 0
            if m.any(): R, t = world(b); out[m] += w[m, None] * (s.V[m] @ R.T + t)
        free = s.W.sum(1) < 0.5; out[free] = s.V[free]; s.V = out

def rot_between(a, b):
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); v = np.cross(a, b); c = a @ b
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)
def axis_rot(ax, deg):
    ax = ax / np.linalg.norm(ax); a = np.radians(deg); K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]])
    return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K
