# Horas por faixa de nível (design/balance/horas-por-faixa.md). Reproduz Character.TotalExpForLevel e GameServer.BaseExpFor.
# Uso: python3 Tools/balance/horas-por-faixa.py
mons=[1,2,8,14,18,22,24,30,35,36,42,50,58,66,82,90,98,106,124,134,144,152,164,174,184,194,206,218,230,242,256,268,280,292,310,330,350,370,388]  # comuns (sem chefes/eventos)
def total(L):
    if L<=1: return 0
    n=L-1; e=10*(L+8)*n*n
    if L>256: m=L-256; e+=1000*(L-247)*m*m
    return e
def nxt(L): return total(L+1)-total(L)
def base(pl,ml):
    e=(ml+25)*ml/3.0
    if pl>ml+10: e*=(ml+10)/pl
    if ml>=65: e+=(ml-64)*(ml//4)
    return e
bands=[(1,20),(20,45),(45,80),(80,120),(120,160),(160,200),(200,250),(250,300),(300,400)]
KPM=4.0
rows=[]
for a,b in bands:
    kills=0
    for L in range(a,b):
        cand=[m for m in mons if m<=L+5]
        M=max(cand)
        kills+=nxt(L)/(base(L,M)*1.25)
    h=kills/(KPM*60)
    rows.append((a,b,kills,h))
cum=0
for a,b,k,h in rows:
    cum+=h
    print(f"| {a}–{b} | {k:,.0f} | {k/(b-a):,.0f} | {h:,.1f} | {h/10:,.1f} | {cum:,.0f} | {cum/10:,.1f} |".replace(",","X").replace(".",",").replace("X","."))
