import re, sys, difflib
def merge_line(o, b, t):
    if o == b: return t
    if t == b: return o
    # word-level three-way: apply theirs' changes (vs base) onto ours if they don't overlap ours' changes
    bw, ow, tw = re.split(r'(\s+)', b), re.split(r'(\s+)', o), re.split(r'(\s+)', t)
    def ops(x): return [op for op in difflib.SequenceMatcher(None, bw, x, autojunk=False).get_opcodes() if op[0] != 'equal']
    oo, to = ops(ow), ops(tw)
    for a in oo:
        for c in to:
            if not (a[2] < c[1] or c[2] < a[1]): return None
    # rebuild: start from base, apply both op sets from the end
    edits = [(a[1], a[2], ow[a[3]:a[4]]) for a in oo] + [(c[1], c[2], tw[c[3]:c[4]]) for c in to]
    res = list(bw)
    for s, e, rep in sorted(edits, key=lambda x: (x[0], x[1]), reverse=True): res[s:e] = rep
    return ''.join(res)
for p in sys.argv[1:]:
    s = open(p).read()
    def fix(m):
        O, B, T = m.group(1).split('\n')[:-1], m.group(2).split('\n')[:-1], m.group(3).split('\n')[:-1]
        if not (len(O) == len(B) == len(T)): raise SystemExit(f'{p}: line counts differ {len(O)} {len(B)} {len(T)}')
        out = []
        for o, b, t in zip(O, B, T):
            r = merge_line(o, b, t)
            if r is None: raise SystemExit(f'{p}: overlap in\n{o[:200]}')
            out.append(r)
        return '\n'.join(out) + '\n'
    s = re.sub(r'<<<<<<< [^\n]*\n(.*?)\|\|\|\|\|\|\| [^\n]*\n(.*?)=======\n(.*?)>>>>>>> [^\n]*\n', fix, s, flags=re.S)
    open(p, 'w').write(s); print('resolved', p)
