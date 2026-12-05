using System;
using UnityEngine;

namespace SchoolEscape.Player {
    /// <summary>
    /// Flashlight: press F to toggle. The spot light lives on its own "Beam" object and always aims where the
    /// camera looks (with a slight lag), no matter how your flashlight MODEL is rotated.
    ///
    /// Hierarchy example (under the Main Camera or your hand socket):
    ///   Flashlight          (this script)
    ///   YourModel        (any position/rotation, e.g. X 163: this script never touches it)
    ///   Beam             (Light, placed at the lens/tip of the model; its rotation is controlled by this script)
    /// </summary>
    [AddComponentMenu("School Escape/Flashlight")]
    public sealed class Flashlight : MonoBehaviour {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerControlLock controlLock;

        [Header("Beam")]
        [Tooltip("The Light. Put it on its own child object at the tip of your model. Empty = a 'Beam' child is created automatically.")]
        [SerializeField] private Light beam;
        [Tooltip("What the beam aims along (the camera). Empty = the Main Camera.")]
        [SerializeField] private Transform aimTarget;
        [Tooltip("Extra rotation if the beam points the wrong way, e.g. Y = 180 for 'backwards'.")]
        [SerializeField] private Vector3 aimOffsetEuler = Vector3.zero;

        [Header("Light")]
        [SerializeField] private bool startOn;
        [SerializeField, Min(0f)] private float intensity = 5f;
        [SerializeField, Min(1f)] private float range = 18f;
        [SerializeField, Range(10f, 120f)] private float spotAngle = 60f;
        [SerializeField, Range(0f, 120f)] private float innerSpotAngle = 35f;
        [SerializeField] private Color color = new Color(1f, 0.96f, 0.85f);
        [Tooltip("Soft shadows look great but cost performance. In URP also enable 'Cast Shadows' for Additional Lights in the URP asset.")]
        [SerializeField] private bool castShadows = true;

        [Header("Follow")]
        [Tooltip("Higher = the beam follows the camera more tightly. Lower = more lag.")]
        [SerializeField, Min(1f)] private float followSharpness = 14f;

        [Header("Battery (optional)")]
        [SerializeField] private bool useBattery;
        [SerializeField, Min(1f)] private float batterySeconds = 240f;
        [Tooltip("Battery seconds regained per second while the light is off.")]
        [SerializeField, Min(0f)] private float rechargePerSecond = 0.5f;
        [SerializeField, Range(0f, 1f)] private float flickerBelow = 0.2f;

        [Header("Audio (optional)")]
        [SerializeField] private AudioClip clickOn;
        [SerializeField] private AudioClip clickOff;
        [SerializeField, Range(0f, 1f)] private float clickVolume = 0.6f;

        private AudioSource _audio;
        private Quaternion _smoothed;
        private float _battery;

        public bool IsOn { get; private set; }
        public float Battery01 => useBattery ? _battery / batterySeconds : 1f;
        public event Action<bool> Toggled;

        private void Awake() {
            if (beam == null) beam = FindSeparateBeam();
            if (beam == null) beam = CreateBeamChild();

            // An old Light directly on this object would shine in the model's direction: switch it off.
            foreach (Light l in GetComponents<Light>())
                if (l != beam) l.enabled = false;

            if (aimTarget == null) {
                Camera cam = GetComponentInParent<Camera>();
                if (cam == null) cam = Camera.main;
                if (cam != null) aimTarget = cam.transform;
            }
            if (aimTarget == null) {
                Debug.LogError("Flashlight: no aim target (camera) found.", this);
                enabled = false;
                return;
            }

            beam.type = LightType.Spot;
            beam.range = range;
            beam.spotAngle = spotAngle;
            beam.innerSpotAngle = Mathf.Min(innerSpotAngle, spotAngle - 1f);
            beam.color = color;
            beam.intensity = intensity;
            beam.shadows = castShadows ? LightShadows.Soft : LightShadows.None;

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;

            _battery = batterySeconds;
            _smoothed = AimRotation();
            beam.transform.rotation = _smoothed;
            if (input == null) Debug.LogWarning("Flashlight: no PlayerInputReader assigned; F will not work.", this);
        }

        private void Start() => SetOn(startOn, false);

        public void SetOn(bool on, bool playSound = true) {
            if (on && useBattery && _battery <= 0.5f) on = false;
            bool changed = on != IsOn;
            IsOn = on;
            beam.enabled = on;
            if (changed && playSound) Play(on ? clickOn : clickOff);
            if (changed) Toggled?.Invoke(on);
        }

        private void Update() {
            bool locked = controlLock != null && controlLock.IsLocked;
            if (input != null && !locked && input.FlashlightPressed) SetOn(!IsOn);

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (useBattery) {
                if (IsOn) {
                    _battery = Mathf.Max(0f, _battery - dt);
                    if (_battery <= 0f) SetOn(false);
                } else _battery = Mathf.Min(batterySeconds, _battery + rechargePerSecond * dt);
            }

            if (IsOn) {
                float flicker = 1f;
                if (useBattery && Battery01 < flickerBelow)
                    flicker = Mathf.Lerp(0.2f, 1f, Mathf.PerlinNoise(Time.time * 18f, 0.5f));
                beam.intensity = intensity * flicker;
            }
        }

        private void LateUpdate() {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _smoothed = Quaternion.Slerp(_smoothed, AimRotation(), 1f - Mathf.Exp(-followSharpness * dt));
            beam.transform.rotation = _smoothed;
        }

        private Quaternion AimRotation() => aimTarget.rotation * Quaternion.Euler(aimOffsetEuler);

        private Light FindSeparateBeam() {
            foreach (Light l in GetComponentsInChildren<Light>(true))
                if (l.gameObject != gameObject) return l;
            return null;
        }

        private Light CreateBeamChild() {
            var go = new GameObject("Beam");
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            return l;
        }

        private void Play(AudioClip clip) {
            if (clip != null) _audio.PlayOneShot(clip, clickVolume);
        }

#if UNITY_EDITOR
        [ContextMenu("Create Beam Child")]
        private void EditorCreateBeamChild() {
            var go = new GameObject("Beam");
            UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Create Beam");
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            beam = l;
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.Selection.activeGameObject = go;
        }
#endif
    }
}