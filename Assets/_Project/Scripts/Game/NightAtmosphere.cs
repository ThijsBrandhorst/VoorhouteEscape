using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SchoolEscape.World {
    /// <summary>
    /// Makes the scene a dark school at night: very dim ambient light, no sky, a little fog and a dimmed sun.
    /// The flashlight does the rest. Applied when the game starts; changes are undone when you stop Play mode.
    /// Call SetNight(false) / SetNight(true) from a UnityEvent if you ever want to switch the "lights" back.
    /// Place on an empty object (e.g. "NightAtmosphere").
    /// </summary>
    [AddComponentMenu("School Escape/Night Atmosphere")]
    public sealed class NightAtmosphere : MonoBehaviour {
        [SerializeField] private bool applyOnAwake = true;

        [Header("Ambient light (the minimum light everywhere)")]
        [SerializeField] private Color ambientColor = new Color(0.06f, 0.07f, 0.1f);
        [SerializeField, Range(0f, 3f)] private float ambientIntensity = 1f;

        [Header("Sky and background")]
        [SerializeField] private bool removeSkybox = true;
        [SerializeField] private Color backgroundColor = new Color(0.01f, 0.01f, 0.02f);
        [Tooltip("Empty = the Main Camera.")]
        [SerializeField] private Camera targetCamera;

        [Header("Reflections")]
        [SerializeField, Range(0f, 1f)] private float reflectionIntensity = 0.05f;

        [Header("Fog")]
        [SerializeField] private bool useFog = true;
        [SerializeField] private Color fogColor = new Color(0.02f, 0.025f, 0.035f);
        [SerializeField, Range(0f, 0.2f)] private float fogDensity = 0.02f;

        [Header("Daylight (directional lights such as the Sun)")]
        [Tooltip("0 = completely off, 1 = unchanged.")]
        [SerializeField, Range(0f, 1f)] private float daylightMultiplier = 0f;

        private struct SavedLight { public Light light; public float intensity; }

        private readonly List<SavedLight> _savedLights = new List<SavedLight>();
        private AmbientMode _dayAmbientMode;
        private Color _dayAmbientLight;
        private Material _daySkybox;
        private float _dayReflection;
        private bool _dayFog;
        private FogMode _dayFogMode;
        private Color _dayFogColor;
        private float _dayFogDensity;
        private CameraClearFlags _dayClearFlags;
        private Color _dayBackground;
        private bool _saved;

        private void Awake() {
            if (targetCamera == null) targetCamera = Camera.main;
            SaveDaySettings();
            if (applyOnAwake) SetNight(true);
        }

        public void SetNight(bool night) {
            if (!_saved) SaveDaySettings();

            if (night) {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = ambientColor * ambientIntensity;
                RenderSettings.reflectionIntensity = reflectionIntensity;
                if (removeSkybox) RenderSettings.skybox = null;

                RenderSettings.fog = useFog;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = fogDensity;

                if (targetCamera != null) {
                    targetCamera.clearFlags = CameraClearFlags.SolidColor;
                    targetCamera.backgroundColor = backgroundColor;
                }
                foreach (SavedLight s in _savedLights)
                    if (s.light != null) s.light.intensity = s.intensity * daylightMultiplier;
            } else {
                RenderSettings.ambientMode = _dayAmbientMode;
                RenderSettings.ambientLight = _dayAmbientLight;
                RenderSettings.skybox = _daySkybox;
                RenderSettings.reflectionIntensity = _dayReflection;
                RenderSettings.fog = _dayFog;
                RenderSettings.fogMode = _dayFogMode;
                RenderSettings.fogColor = _dayFogColor;
                RenderSettings.fogDensity = _dayFogDensity;
                if (targetCamera != null) {
                    targetCamera.clearFlags = _dayClearFlags;
                    targetCamera.backgroundColor = _dayBackground;
                }
                foreach (SavedLight s in _savedLights)
                    if (s.light != null) s.light.intensity = s.intensity;
            }
        }

        private void SaveDaySettings() {
            _saved = true;
            _dayAmbientMode = RenderSettings.ambientMode;
            _dayAmbientLight = RenderSettings.ambientLight;
            _daySkybox = RenderSettings.skybox;
            _dayReflection = RenderSettings.reflectionIntensity;
            _dayFog = RenderSettings.fog;
            _dayFogMode = RenderSettings.fogMode;
            _dayFogColor = RenderSettings.fogColor;
            _dayFogDensity = RenderSettings.fogDensity;
            if (targetCamera != null) {
                _dayClearFlags = targetCamera.clearFlags;
                _dayBackground = targetCamera.backgroundColor;
            }

            _savedLights.Clear();
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) _savedLights.Add(new SavedLight { light = l, intensity = l.intensity });
        }
    }
}