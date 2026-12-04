using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Kezor.Client;
using Kezor.Core.Visual;
using Kezor.Core.World;

namespace Kezor.EditorTools
{
    /// <summary>
    /// Capturas de prévia dos mapas (menu Kezor ▸ Capturar prévias dos mapas, ou em lote com
    /// <c>-executeMethod Kezor.EditorTools.MapPreviewCapture.CaptureAllBatch -kezorPreviewDir Art/previews/mapas/depois</c>).
    /// Monta cada mapa numa cena vazia com o mesmo WorldBuilder do jogo, aplica luz, névoa e pós por mapa e fotografa
    /// dois enquadramentos: o plano aberto (câmera alta, longe) e o de jogo (câmera do jogo, um pouco mais afastada),
    /// com um herói parado no foco como escala. Serve de evidência visual (Art/previews) sem precisar de servidor.
    /// </summary>
    public static class MapPreviewCapture
    {
        /// <summary>Tamanho das capturas (1080p).</summary>
        public const int Width = 1920, Height = 1080;

        private struct Shot { public string Name; public Vector3 Focus; public float Pitch, Yaw, Distance; }

        [MenuItem("Kezor/Capturar prévias dos mapas")]
        public static void CaptureAllMenu() => CaptureAll("Art/previews/mapas/atual");

        /// <summary>Entrada do modo lote: lê <c>-kezorPreviewDir</c> e <c>-kezorMaps 1,2,3</c> (opcional) e sai do editor.</summary>
        public static void CaptureAllBatch()
        {
            string dir = "Art/previews/mapas/atual"; string? maps = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-kezorPreviewDir") dir = args[i + 1];
                if (args[i] == "-kezorMaps") maps = args[i + 1];
            }
            int code = 0;
            try { CaptureAll(dir, maps); }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        public static void CaptureAll(string dir, string? onlyMaps = null)
        {
            Directory.CreateDirectory(dir);
            var only = new HashSet<int>();
            if (!string.IsNullOrEmpty(onlyMaps))
                foreach (var s in onlyMaps!.Split(',')) if (int.TryParse(s, out var id)) only.Add(id);
            var ids = new[] { MapDefinition.ValeId, MapDefinition.SwampId, MapDefinition.CryptId, MapDefinition.EscarpId, MapDefinition.CatacombsId,
                              MapDefinition.FrostPeakId, MapDefinition.SaltDunesId, MapDefinition.GloomMarshId, MapDefinition.BrokenCitadelId,
                              MapDefinition.VigilId, MapDefinition.ArenaId, MapDefinition.FortressId };
            bool wasDay = KezorLook.Day;
            KezorLook.Day = false;
            try
            {
                foreach (var id in ids)
                {
                    if (only.Count > 0 && !only.Contains(id)) continue;
                    var map = MapDefinition.Get(id);
                    try { CaptureMap(map, dir); }
                    catch (System.Exception e) { Debug.LogError($"[Kezor] prévia do mapa {id} falhou: {e}"); }
                }
            }
            finally { KezorLook.Day = wasDay; }
            Debug.Log($"[Kezor] prévias dos mapas salvas em {Path.GetFullPath(dir)}");
        }

        private static List<Shot> Shots(MapDefinition map)
        {
            var list = new List<Shot>();
            Vector3 home = map.SafeRadius > 0 ? new Vector3(map.SafeX, 0, map.SafeZ) : new Vector3(map.RespawnX, 0, map.RespawnZ);
            if (map.Id == MapDefinition.ValeId)
            {
                list.Add(new Shot { Name = "praca", Focus = home + new Vector3(0, 0, -8f), Pitch = 50f, Yaw = 45f, Distance = 22f });
                list.Add(new Shot { Name = "cidade", Focus = home, Pitch = 40f, Yaw = 30f, Distance = 70f });
                list.Add(new Shot { Name = "portao", Focus = home + new Vector3(map.WallRadius + 4f, 0, 0), Pitch = 45f, Yaw = 250f, Distance = 26f });
                list.Add(new Shot { Name = "bosque", Focus = home + new Vector3(80f, 0, -22f), Pitch = 50f, Yaw = 45f, Distance = 24f });
            }
            else
            {
                list.Add(new Shot { Name = "jogo", Focus = home + new Vector3(4f, 0, 0), Pitch = 50f, Yaw = 45f, Distance = 20f });
                list.Add(new Shot { Name = "aberto", Focus = home + new Vector3(14f, 0, 0), Pitch = 42f, Yaw = 60f, Distance = 48f });
                if (map.Spawns.Count > 0)
                {
                    var g = map.Spawns[map.Spawns.Count / 2];
                    list.Add(new Shot { Name = "caca", Focus = new Vector3(g.X, 0, g.Z), Pitch = 50f, Yaw = 45f, Distance = 22f });
                }
            }
            return list;
        }

        private static void CaptureMap(MapDefinition map, string dir)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Câmera da prévia");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 35f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 260f;
            var root = WorldBuilder.Build(map);
            KezorLook.ApplyEnvironment(cam, map.ArtId);
            KezorUrp.EnsurePost(cam);
            KezorUrp.SetMood(ScreenMood.Target(false, false, map.ArtId));

            string slug = Slug(map.Name);
            foreach (var s in Shots(map))
            {
                var focus = s.Focus; focus.y = WorldBuilder.Height(focus.x, focus.z);
                var hero = Models.Npc("Prévia", "guard");
                hero.Root.position = focus;
                hero.Root.rotation = Quaternion.Euler(0, s.Yaw + 160f, 0);
                var rot = Quaternion.Euler(s.Pitch, s.Yaw, 0);
                cam.transform.rotation = rot;
                cam.transform.position = focus + Vector3.up - rot * Vector3.forward * s.Distance;
                KezorLook.SetSeeThroughTarget(focus + Vector3.up * 1.1f, s.Distance < 30f);
                GothicAtmosphere.FocusAll(root, focus);
                foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true)) ps.Simulate(12f, true, true);
                LocalLights.Upload(focus);
                Save(cam, Path.Combine(dir, $"{map.Id:00}-{slug}-{s.Name}.png"));
                Object.DestroyImmediate(hero.Root.gameObject);
            }
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(camGo);
        }

        private static void Save(Camera cam, string path)
        {
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = Width / (float)Height;
            cam.Render();
            cam.Render();   // o segundo quadro já tem o Volume e as luzes atualizadas
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release(); Object.DestroyImmediate(rt);
        }

        private static string Slug(string name)
        {
            var n = name.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();
            foreach (var ch in n)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-');
            }
            return System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "-+", "-").Trim('-');
        }
    }
}
