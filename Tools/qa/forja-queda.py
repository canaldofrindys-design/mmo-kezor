# Uso: python3 Tools/qa/forja-queda.py <rodadas>  (servidor em Release já compilado; porta 55961)
# Queda no meio da Forja (Pedra da Vida, 100%) com SQLite: confere as invariantes no que ficou gravado.
import socket, time, subprocess, random, sys, os, shutil, re
SRV = os.environ.get("KEZOR_SERVER_DLL", "Build/Headless/bin/Release/net8.0/Kezor.Server.dll")
PORT = 55961
DAWN, ECL, WALL, VORTEX, STONE = 1000, 1001, 1012, 1003, 1013
def ask(f, cmd, t=8):
    f.write(cmd + "\n"); f.flush(); end = time.time() + t
    while time.time() < end:
        line = f.readline()
        if not line: return "(fechou)"
        line = line.rstrip("\n")
        if line and not line.startswith("@"): return line
    return "(sem resposta)"
def slots(inv, name):
    return [int(m.group(1)) for m in re.finditer(r"\| (\d+): ([^|]+)", inv) if m.group(2).strip().startswith(name)]
def run(i, rng, root):
    d = os.path.join(root, f"r{i}"); shutil.rmtree(d, ignore_errors=True); os.makedirs(d)
    p = subprocess.Popen(["dotnet", SRV, str(PORT), "--data", d, "--allow-plaintext", "--gm-account", "ferro", "--autosave", "1", "--max-per-ip", "0"],
                         stdout=open(os.path.join(d, "srv.log"), "w"), stderr=subprocess.STDOUT)
    for _ in range(100):
        try: s = socket.create_connection(("127.0.0.1", PORT), timeout=5); break
        except OSError: time.sleep(0.1)
    f = s.makefile("rw", encoding="utf-8", newline="\n")
    ask(f, "HELLO 0.19"); ask(f, "REGISTER ferro senha123"); ask(f, "CREATE Ferreiro GUA"); ask(f, "PLAY Ferreiro")
    ask(f, "GM GOLD 25000000")
    for _ in range(4):
        for item, n in ((DAWN, 5), (ECL, 5), (WALL, 1), (VORTEX, 1)):
            for _ in range(n): ask(f, f"GM ITEM {item}")
    time.sleep(2.5)   # o autosave de 1 s grava o herói com tudo, antes da primeira Forja
    kill_at = time.time() + rng.uniform(0.0, 3.0); forged = 0
    while time.time() < kill_at and forged < 4:
        inv = ask(f, "INV")
        use = slots(inv, "Runa da Aurora")[:5] + slots(inv, "Runa do Eclipse")[:5] + slots(inv, "Runa da Muralha")[:1] + slots(inv, "Cristal do Vórtice")[:1]
        r = ask(f, "FORGE " + ",".join(map(str, use)))
        if r.startswith("OK"): forged += 1
        time.sleep(rng.uniform(0.05, 0.6))
    p.kill(); p.wait(); s.close()
    a = subprocess.run(["dotnet", SRV, "--audit", "--data", d], capture_output=True, text=True).stdout
    return forged, a
root = os.environ.get("KEZOR_FORJA_DIR", "/tmp/kezor-forja-queda"); rng = random.Random(5); runs = int(sys.argv[1])
import sqlite3, json
ok = 0
for i in range(runs):
    forged, audit = run(i, rng, root)
    d = json.loads(sqlite3.connect(os.path.join(root, f"r{i}", "kezor.db")).execute("select data from characters").fetchone()[0])
    q = {}
    for it in d["inventory"]: q[it["id"]] = q.get(it["id"], 0) + it["qty"]
    S = q.get(STONE, 0); g = d["gold"]
    inv = dict(dawn=q.get(DAWN,0)+5*S, ecl=q.get(ECL,0)+5*S, wall=q.get(WALL,0)+S, vortex=q.get(VORTEX,0)+S, gold=g+5_000_000*S)
    good = inv == dict(dawn=20, ecl=20, wall=200, vortex=4, gold=25_020_000)
    ok += good
    print(f"rodada {i:2}: {forged} Forjas no ar, {S} Pedras gravadas, ouro {g:,}, invariantes {inv} -> {'OK' if good else 'ESTADO PARCIAL'}")
print(f"{ok}/{runs} rodadas sem estado parcial")
