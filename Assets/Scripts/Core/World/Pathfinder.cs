using System;
using System.Collections.Generic;

namespace Kezor.Core.World
{
    /// <summary>
    /// A* numa grade de 1 m sobre o mapa (8 vizinhos, sem cortar quina), seguido de "puxar o barbante":
    /// o caminho fica só com os pontos onde precisa virar. A grade de bloqueio é calculada uma vez por mapa.
    /// Usado quando a linha reta até o destino bate em muralha, casa, poça ou parede de masmorra.
    /// Não é thread-safe: cada World tem os seus (os arrays da busca são reaproveitados para não alocar por nó).
    /// </summary>
    public sealed class Pathfinder
    {
        public const float Cell = 1f;
        public const int MaxExpanded = 30000;
        /// <summary>Destino bloqueado: chegar a até tantas células dele basta (portão de 3 m de espessura com o corpo).</summary>
        public const int GoalSlack = 4;
        private readonly MapDefinition _map;
        private readonly int _n;
        private readonly bool[] _blocked;

        public Pathfinder(MapDefinition map)
        {
            _map = map;
            _n = (int)Math.Ceiling(map.Size / Cell);
            _blocked = new bool[_n * _n];
            for (int z = 0; z < _n; z++)
                for (int x = 0; x < _n; x++)
                    _blocked[z * _n + x] = map.IsBlocked((x + 0.5f) * Cell, (z + 0.5f) * Cell);
            _region = new int[_n * _n];
            LabelRegions();
            _g = new float[_n * _n];
            _from = new int[_n * _n];
            _seen = new int[_n * _n];
            _done = new int[_n * _n];
        }

        private readonly int[] _region;

        /// <summary>
        /// Marca cada célula livre com o número da área ligada a que ela pertence (8 vizinhos, sem cortar quina, como a busca).
        /// Destino em outra área = sem caminho na hora, sem varrer o mapa (soak do cerco, story 011: atacantes perseguindo
        /// defensores atrás do portão fechado faziam buscas de 5 ms cada).
        /// </summary>
        private void LabelRegions()
        {
            var stack = new Stack<int>();
            int label = 0;
            for (int i = 0; i < _region.Length; i++)
            {
                if (_blocked[i] || _region[i] != 0) continue;
                label++;
                _region[i] = label; stack.Push(i);
                while (stack.Count > 0)
                {
                    int id = stack.Pop(), cx = id % _n, cz = id / _n;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dz == 0) continue;
                            int nx = cx + dx, nz = cz + dz;
                            if (!Free(nx, nz)) continue;
                            if (dx != 0 && dz != 0 && (!Free(cx + dx, cz) || !Free(cx, cz + dz))) continue;
                            int nid = nz * _n + nx;
                            if (_region[nid] != 0) continue;
                            _region[nid] = label; stack.Push(nid);
                        }
                }
            }
        }

        /// <summary>Alguma célula livre a até <paramref name="r"/> células de (x,z) está na área <paramref name="region"/>.</summary>
        private bool RegionNear(int x, int z, int r, int region)
        {
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int nx = x + dx, nz = z + dz;
                    if (dx * dx + dz * dz <= r * r && Free(nx, nz) && _region[nz * _n + nx] == region) return true;
                }
            return false;
        }

        private bool Free(int x, int z) => x >= 0 && z >= 0 && x < _n && z < _n && !_blocked[z * _n + x];

        /// <summary>Caminho de (ax,az) até (bx,bz), sem o ponto inicial e terminando no destino. null = sem caminho.</summary>
        public List<(float x, float z)>? Find(float ax, float az, float bx, float bz)
        {
            if (_map.LineClear(ax, az, bx, bz)) return new List<(float, float)> { (bx, bz) };
            int sx = Clamp((int)(ax / Cell)), sz = Clamp((int)(az / Cell));
            int tx = Clamp((int)(bx / Cell)), tz = Clamp((int)(bz / Cell));
            // destino bloqueado (portão, estátua, parede): serve qualquer célula livre a até GoalSlack células dele, a primeira que a
            // busca alcançar. Escolher uma célula fixa podia cair do outro lado da muralha e varrer o mapa inteiro (soak do cerco, story 011)
            int slack2 = Free(tx, tz) ? 0 : GoalSlack * GoalSlack;
            if (!Free(sx, sz)) NearestFree(ref sx, ref sz);

            int start = sz * _n + sx, goal = tz * _n + tx;
            if (Free(sx, sz))
            {   // área diferente: não há caminho (a grade é a mesma da busca)
                int reg = _region[start];
                if (slack2 == 0 ? _region[goal] != reg : !RegionNear(tx, tz, GoalSlack, reg)) { LastExpanded = 0; Unreachable++; return null; }
            }
            // Arrays reaproveitados entre buscas (um Pathfinder por World, numa thread só): "_seen[id] == _gen" marca que
            // g/from valem nesta busca, "_done[id] == _gen" que a célula já foi fechada. Nada é alocado por nó.
            if (++_gen == int.MaxValue) { Array.Clear(_seen, 0, _seen.Length); Array.Clear(_done, 0, _done.Length); _gen = 1; }
            Searches++;
            _heapCount = 0;
            _g[start] = 0; _from[start] = -1; _seen[start] = _gen;
            Push(H(sx, sz, tx, tz), start);
            int expanded = 0;
            while (_heapCount > 0 && expanded < MaxExpanded)
            {
                int id = Pop();
                if (id == goal) { LastExpanded = expanded; return Smooth(Rebuild(id), ax, az, bx, bz); }
                if (slack2 > 0)
                {
                    int ex = id % _n - tx, ez = id / _n - tz;
                    if (ex * ex + ez * ez <= slack2) { LastExpanded = expanded; var p = Rebuild(id); if (p.Count == 0) return new List<(float, float)> { (bx, bz) }; /* já está ao lado: segue reto e encosta (o passo para na parede) */ var end = p[p.Count - 1]; p.RemoveAt(p.Count - 1); return Smooth(p, ax, az, end.x, end.z); }
                }
                if (_done[id] == _gen) continue;
                _done[id] = _gen;
                expanded++;
                int cx = id % _n, cz = id / _n;
                float gid = _g[id];
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = cx + dx, nz = cz + dz;
                        if (!Free(nx, nz)) continue;
                        if (dx != 0 && dz != 0 && (!Free(cx + dx, cz) || !Free(cx, cz + dz))) continue; // não corta quina
                        int nid = nz * _n + nx;
                        if (_done[nid] == _gen) continue;
                        float ng = gid + (dx != 0 && dz != 0 ? 1.4142f : 1f);
                        if (_seen[nid] == _gen && _g[nid] <= ng) continue;
                        _g[nid] = ng; _from[nid] = id; _seen[nid] = _gen;
                        Push(ng + H(nx, nz, tx, tz), nid);
                    }
            }
            LastExpanded = expanded;
            return null;
        }

        /// <summary>Buscas A* feitas (diagnóstico e testes).</summary>
        public int Searches { get; private set; }
        /// <summary>Buscas recusadas na hora porque o destino está em outra área ligada.</summary>
        public int Unreachable { get; private set; }
        /// <summary>Células fechadas na última busca.</summary>
        public int LastExpanded { get; private set; }

        private readonly float[] _g;
        private readonly int[] _from, _seen, _done;
        private int _gen;
        private float[] _heapF = new float[1024];
        private int[] _heapId = new int[1024];
        private int _heapCount;

        /// <summary>Fila de prioridade (heap binário) com repetidos: o mais barato sai primeiro; empate sai o de id menor.</summary>
        private void Push(float f, int id)
        {
            if (_heapCount == _heapF.Length) { Array.Resize(ref _heapF, _heapCount * 2); Array.Resize(ref _heapId, _heapCount * 2); }
            int i = _heapCount++;
            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (!Less(f, id, _heapF[parent], _heapId[parent])) break;
                _heapF[i] = _heapF[parent]; _heapId[i] = _heapId[parent];
                i = parent;
            }
            _heapF[i] = f; _heapId[i] = id;
        }

        private int Pop()
        {
            int top = _heapId[0];
            float lf = _heapF[--_heapCount]; int lid = _heapId[_heapCount];
            int i = 0;
            while (true)
            {
                int c = 2 * i + 1;
                if (c >= _heapCount) break;
                if (c + 1 < _heapCount && Less(_heapF[c + 1], _heapId[c + 1], _heapF[c], _heapId[c])) c++;
                if (!Less(_heapF[c], _heapId[c], lf, lid)) break;
                _heapF[i] = _heapF[c]; _heapId[i] = _heapId[c];
                i = c;
            }
            _heapF[i] = lf; _heapId[i] = lid;
            return top;
        }

        private static bool Less(float fa, int ia, float fb, int ib) => fa < fb || (fa == fb && ia < ib);

        private int Clamp(int v) => Math.Max(0, Math.Min(_n - 1, v));
        private static float H(int x, int z, int tx, int tz) { int dx = Math.Abs(x - tx), dz = Math.Abs(z - tz); return Math.Max(dx, dz) + 0.4142f * Math.Min(dx, dz); }

        private bool NearestFree(ref int x, ref int z)
        {
            for (int r = 1; r <= 6; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                        if (Free(x + dx, z + dz)) { x += dx; z += dz; return true; }
            return false;
        }

        private List<(float x, float z)> Rebuild(int id)
        {
            var path = new List<(float, float)>();
            while (_from[id] >= 0) { path.Add(((id % _n + 0.5f) * Cell, (id / _n + 0.5f) * Cell)); id = _from[id]; }
            path.Reverse();
            return path;
        }

        /// <summary>Remove pontos intermediários enquanto a linha reta continuar livre.</summary>
        private List<(float x, float z)> Smooth(List<(float x, float z)> path, float ax, float az, float bx, float bz)
        {
            if (path.Count == 0 || _map.LineClear(path[path.Count - 1].x, path[path.Count - 1].z, bx, bz)) path.Add((bx, bz));
            var outp = new List<(float, float)>();
            float px = ax, pz = az;
            int i = 0;
            while (i < path.Count)
            {
                int j = path.Count - 1;
                while (j > i && !_map.LineClear(px, pz, path[j].x, path[j].z)) j--;
                outp.Add(path[j]);
                px = path[j].x; pz = path[j].z;
                i = j + 1;
            }
            return outp;
        }
    }
}
