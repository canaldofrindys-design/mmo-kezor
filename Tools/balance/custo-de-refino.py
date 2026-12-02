# Custo esperado de refino (design/balance/custo-de-refino.md). Reproduz RuneService e SuperiorRefineRecipe.
# Uso: python3 Tools/balance/custo-de-refino.py
AUR,ECL,VOR=9_000_000,6_000_000,800_000
def to9(luck):
    p=0.75 if luck else 0.5
    # E[L] = custo esperado para chegar a +9 partindo do nível L (0..9)
    E=[0.0]*10
    for _ in range(5000):
        N=E[:]
        for L in range(9):
            if L<=5: N[L]=AUR+E[L+1]   # Aurora 100% até +6 (barata o bastante? Aurora vale mais que Eclipse: usa Eclipse se compensar)
            else:
                fail = 0 if L>=7 else L-1
                N[L]=ECL+p*E[L+1]+(1-p)*E[fail]
        # nos níveis 0..5, comparar Aurora (100%) com Eclipse
        for L in range(6):
            fail = L-1 if L>0 else 0
            ecl=ECL+p*E[L+1]+(1-p)*E[fail]
            N[L]=min(N[L],ecl)
        N[9]=0; E=N
    return E[0]
rates={10:60,11:55,12:50,13:45,14:40,15:35}
def sup(t,luck,factor,c9):
    num=c9; surv=1.0; 
    for k in range(10,t+1):
        p=min(75,rates[k]+(25 if luck else 0))/100
        step=(k-9)*(AUR+ECL)+VOR+2_000_000*(k-9)*factor
        num+=surv*step; surv*=p
    return num/surv, surv
for luck in (False,True):
    c9=to9(luck)
    print(f"sorte={luck}: +0 -> +9 = {c9/1e6:.0f} M")
    for t in range(10,16):
        e1,pr=sup(t,luck,1,c9); e3,_=sup(t,luck,3,c9)
        print(f"  +{t}: chance de +9 a +{t} sem quebrar {pr*100:.2f}%  custo esperado {e1/1e6:,.0f} M (fator 1)  {e3/1e6:,.0f} M (fator 3)")
