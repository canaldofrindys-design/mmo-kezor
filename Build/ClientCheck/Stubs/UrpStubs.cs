// Só para o Build/ClientCheck sem o Unity 6 instalado (pacote NuGet UnityEngine.Modules 2021.3, sem URP nem Painter2D).
// Sem estes tipos o compilador para nos erros de declaração e NÃO confere o corpo dos métodos do cliente: um erro novo
// dentro de um método passava sem aviso. Nada disto entra no jogo: o Unity compila com as DLLs de verdade.
#nullable enable
using System;

namespace UnityEngine.Rendering
{
    public class VolumeParameter<T> { public T value = default!; public void Override(T v) => value = v; }
    public sealed class ClampedFloatParameter : VolumeParameter<float> { }
    public sealed class MinFloatParameter : VolumeParameter<float> { }
    public sealed class ColorParameter : VolumeParameter<Color> { }
    public sealed class FloatParameter : VolumeParameter<float> { }
    public abstract class VolumeComponent : ScriptableObject { public bool active; }
    public sealed class VolumeProfile : ScriptableObject { public T Add<T>(bool overrides = false) where T : VolumeComponent => CreateInstance<T>(); }
    public sealed class Volume : MonoBehaviour { public bool isGlobal; public float priority; public VolumeProfile? sharedProfile; }
}

namespace UnityEngine.Rendering.Universal
{
    public sealed class Bloom : VolumeComponent
    {
        public MinFloatParameter threshold = new MinFloatParameter(), intensity = new MinFloatParameter();
        public ClampedFloatParameter scatter = new ClampedFloatParameter();
        public ColorParameter tint = new ColorParameter();
    }
    public sealed class Vignette : VolumeComponent
    {
        public ClampedFloatParameter intensity = new ClampedFloatParameter(), smoothness = new ClampedFloatParameter();
        public ColorParameter color = new ColorParameter();
    }
    public sealed class SplitToning : VolumeComponent
    {
        public ColorParameter shadows = new ColorParameter(), highlights = new ColorParameter();
        public ClampedFloatParameter balance = new ClampedFloatParameter();
    }
    public sealed class ColorAdjustments : VolumeComponent
    {
        public FloatParameter postExposure = new FloatParameter();
        public ClampedFloatParameter contrast = new ClampedFloatParameter(), saturation = new ClampedFloatParameter(), hueShift = new ClampedFloatParameter();
        public ColorParameter colorFilter = new ColorParameter();
    }
    public enum AntialiasingMode { None, FastApproximateAntialiasing, SubpixelMorphologicalAntiAliasing, TemporalAntiAliasing }
    public enum AntialiasingQuality { Low, Medium, High }
    public sealed class UniversalAdditionalCameraData : MonoBehaviour
    {
        public bool renderPostProcessing;
        public AntialiasingMode antialiasing;
        public AntialiasingQuality antialiasingQuality;
    }
    public static class CameraExtensions
    {
        public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera cam) => cam.GetComponent<UniversalAdditionalCameraData>();
    }
}

namespace UnityEngine.UIElements
{
    public struct Angle { public static Angle Degrees(float d) => default; }
    public sealed class Painter2D
    {
        public Color fillColor, strokeColor;
        public float lineWidth;
        public void BeginPath() { }
        public void ClosePath() { }
        public void MoveTo(Vector2 p) { }
        public void LineTo(Vector2 p) { }
        public void Arc(Vector2 c, float r, Angle a0, Angle a1) { }
        public void Fill() { }
        public void Stroke() { }
    }
}
