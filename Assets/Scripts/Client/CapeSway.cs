using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Balanço da capa do herói: uma corrente de poucos ossos (Cape0 &gt; Cape1 &gt; Cape2, presa ao peito) movida por
    /// uma mola amortecida, sem física da Unity. Andar e correr levantam a capa para trás; andar de lado e virar jogam
    /// a barra para o lado oposto; parado, ela ondula de leve. A capa nunca vai para a frente além de um ângulo pequeno,
    /// então não atravessa as pernas. Custo: algumas contas por herói por quadro, só visual (não muda nada no servidor).
    /// </summary>
    public sealed class CapeSway : MonoBehaviour
    {
        // ajuste fino (graus, m/s): visual puro, fica aqui junto do efeito
        private const float BackPerSpeed = 7.5f;    // graus para trás por m/s de velocidade para a frente
        private const float BackMax = 55f;
        private const float ForwardMax = 4f;        // limite para a frente: protege as pernas
        private const float SidePerSpeed = 6f;      // graus por m/s de velocidade lateral
        private const float SidePerTurn = 0.06f;    // graus por grau/s de giro
        private const float SideMax = 28f;
        private const float Stiffness = 55f;        // mola (1/s²)
        private const float Damping = 7f;           // amortecimento (1/s): um pouco abaixo do crítico, sobra um balanço
        private const float MaxSpeed = 12f;         // acima disso é teleporte/correção do servidor: ignora

        private static readonly float[] Share = { 0.45f, 0.33f, 0.22f };

        private Transform _root = null!;
        private Transform[] _chain = System.Array.Empty<Transform>();
        private Quaternion[] _rest = System.Array.Empty<Quaternion>();
        private Vector3 _lastPos;
        private float _lastYaw;
        private Vector2 _angle, _vel, _speed;   // x = para trás, y = para o lado
        private float _turn, _phase;
        private bool _ready;

        /// <summary>Liga a corrente da capa (do topo para a barra). Chamado pelo SkinRig ao montar o esqueleto.</summary>
        public void Init(Transform root, Transform[] chain)
        {
            _root = root;
            _chain = chain;
            _rest = new Quaternion[chain.Length];
            for (int i = 0; i < chain.Length; i++) _rest[i] = chain[i].localRotation;
            _phase = Random.value * 10f;
            _ready = false;
        }

        private void LateUpdate()
        {
            if (_chain.Length == 0 || _root == null) return;
            float dt = Time.deltaTime;
            var pos = _root.position;
            float yaw = _root.eulerAngles.y;
            if (!_ready || dt <= 0f) { _lastPos = pos; _lastYaw = yaw; _ready = true; return; }
            dt = Mathf.Min(dt, 0.05f);

            // velocidade no espaço do herói (x = lado, z = frente), suavizada para o passo não tremer a capa
            var v = _root.InverseTransformDirection(pos - _lastPos) / dt;
            float turn = Mathf.DeltaAngle(_lastYaw, yaw) / dt;
            _lastPos = pos; _lastYaw = yaw;
            if (v.sqrMagnitude > MaxSpeed * MaxSpeed) v = Vector3.zero;
            turn = Mathf.Clamp(turn, -720f, 720f);
            float k = 1f - Mathf.Exp(-dt * 10f);
            _speed = Vector2.Lerp(_speed, new Vector2(v.z, v.x), k);
            _turn = Mathf.Lerp(_turn, turn, k);

            _phase += dt * (1.3f + Mathf.Abs(_speed.x) * 0.9f);
            float flutter = 1.5f + Mathf.Abs(_speed.x) * 0.6f;
            var target = new Vector2(
                Mathf.Clamp(_speed.x * BackPerSpeed + flutter * (0.5f + 0.5f * Mathf.Sin(_phase * 2.1f)), -ForwardMax, BackMax),
                Mathf.Clamp(-_speed.y * SidePerSpeed + _turn * SidePerTurn + flutter * 0.6f * Mathf.Sin(_phase * 1.3f), -SideMax, SideMax));

            // mola amortecida (Euler semi-implícito): estável com os passos de tempo do jogo
            _vel += (target - _angle) * (Stiffness * dt) - _vel * (Damping * dt);
            _angle += _vel * dt;
            if (_angle.x < -ForwardMax) { _angle.x = -ForwardMax; if (_vel.x < 0) _vel.x = 0; }
            _angle.y = Mathf.Clamp(_angle.y, -SideMax, SideMax);

            // aplica do topo para a barra: cada osso leva a sua parte do ângulo (a soma chega na barra)
            var down = -_root.up; var back = -_root.forward; var side = _root.right;
            for (int i = 0; i < _chain.Length; i++)
            {
                var t = _chain[i];
                t.localRotation = _rest[i];
                float w = i < Share.Length ? Share[i] : Share[Share.Length - 1];
                float a = _angle.x * w * Mathf.Deg2Rad, b = _angle.y * w * Mathf.Deg2Rad;
                var dir = down + back * Mathf.Tan(a) + side * Mathf.Tan(b);
                t.rotation = Quaternion.FromToRotation(down, dir.normalized) * t.rotation;
            }
        }
    }
}
