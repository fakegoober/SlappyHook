"""lists the public fields of slappy's Settings class, for KnownSettings.cs.
usage: python3 -I settings-fields.py <file that starts at its 'class Settings' line> <out.txt>"""
import re, sys

src = open(sys.argv[1]).read().split('\n')
out = []
depth = 1
for line in src[1:]:
    code = line.split('//')[0]
    d = depth
    depth += code.count('{') - code.count('}')
    if d != 1:
        continue
    for stmt in code.split(';'):
        m = re.match(r'\s*public\s+(?!const|static|sealed|class|enum|override)(.*)', stmt)
        if not m:
            continue
        rest = m.group(1).strip()
        if '(' in rest.split('=')[0] or '=>' in rest or ('{' in rest and 'get' in rest):
            continue
        lvl = 0; parts = []; cur = ''
        for ch in rest:
            if ch in '<([{': lvl += 1
            if ch in '>)]}': lvl -= 1
            if ch == ',' and lvl == 0:
                parts.append(cur); cur = ''
            else:
                cur += ch
        parts.append(cur)
        names = [parts[0].split('=')[0].strip().split()[-1]]
        for p in parts[1:]:
            n = p.split('=')[0].strip()
            if re.fullmatch(r'\w+', n):
                names.append(n)
        out += names
print(len(out))
open(sys.argv[2], 'w').write('\n'.join(out))
