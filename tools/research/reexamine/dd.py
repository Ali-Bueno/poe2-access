"""Helper: dat.py pointed at a scratch dump folder and schema s.json. Usage: import dd; t=dd.T('queststates', folder[, spanish])"""
import sys, json
import os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'gamedata'))
import dat
SCH = os.environ.get('POE2_SCHEMA', 'schema/s.json')  # the dat schema (tools/research/gamedata/README.md)
def T(name, folder, spanish=False):
    s = json.load(open(SCH, encoding='utf-8'))
    sc = {t['name'].lower(): t for t in s['tables'] if t['validFor'] & 2}
    if spanish: sc['spanish_' + name] = sc[name]
    dat._schema = sc
    dat.DAT = folder
    return dat.Dat(('spanish_' if spanish else '') + name)
