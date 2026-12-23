using DoDA.Gameplay;
using UnityEngine;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Ticket 23, test only: a ray cast shot from the active hand, an impact push and a last-hit record.
    /// Add this component to the Player object; the TestRoom scene has it. Empty references are found when
    /// the scene starts.
    /// </summary>
    public class TestRoomShooter : MonoBehaviour
    {
        [Tooltip("The input router that reports the Fire press. Found automatically if empty.")]
        [SerializeField] private FieldInputRouter input;
        [Tooltip("The aim box and reticle. While its box is open, shots go through the reticle. Found automatically if empty.")]
        [SerializeField] private ReticleAim aim;
        [Tooltip("The player mover, used to read which way the player is leaning. Found automatically if empty.")]
        [SerializeField] private TestRoomPlayerMover mover;
        [Tooltip("The first person camera that aims the shot. The scene Main Camera is used if empty.")]
        [SerializeField] private Camera shotCamera;
        [Tooltip("Colliders under this object are ignored by the shot, so the player cannot shoot themselves while leaning. This object is used if empty.")]
        [SerializeField] private Transform ownerRoot;
        [Tooltip("Which layers a shot can hit. Everything by default.")]
        [SerializeField] private LayerMask hitMask = ~0;
        [Tooltip("The tunable values of the shot: range, push strength, shortest time between shots, hip and aimed spread, and the debug marker and ray line. Expand it to edit each value.")]
        [SerializeField] private ShotSettings settings = new ShotSettings();

        [Header("Fire sound (placeholder)")]
        [Tooltip("Played on every shot with a random pitch. In the editor it is found by name (berettaM9_LethalWeapon_PH) when empty. Assign it here for a build.")]
        [SerializeField] private AudioClip fireClip;
        [Tooltip("Random pitch change in semitones, both up and down. 1 is about 6 percent. 0 turns the variation off.")]
        [SerializeField, Range(0f, 4f)] private float firePitchRangeSemitones = 1f;
        [Tooltip("Volume of the shot sound. 1 is full volume. 0 is silent. Placeholder with the fire sound.")]
        [SerializeField, Range(0f, 1f)] private float fireVolume = 1f;
        [Tooltip("1 plays the shot as a 3D sound at the active hand, so a left hand shot sounds from the left. 0 plays it flat.")]
        [SerializeField, Range(0f, 1f)] private float fireSpatialBlend = 1f;

        [Header("Hand position")]
        [Tooltip("When on, the shot, its sound and the hand circle use the bottom center while the aim box is closed (hip fire). When off, hip fire uses the active hand. With the aim box open the center is used while the reticle is in the middle band and you are not leaning.")]
        [SerializeField] private bool centerWhenAimClosed = true;
        [Tooltip("How far in front of the camera, in world units, the circle's screen position is projected to get the shot start. The shot, its line and its sound start there. Higher: the start is farther ahead and wider apart. Lower: closer to the camera.")]
        [SerializeField, Min(0.05f)] private float circleOriginDepth = 0.3f;

        [Header("Read only, updated while playing")]
        [Tooltip("Inspector view of the active hand.")]
        [SerializeField] private HandSide activeHandView;
        [Tooltip("Inspector view of the last shot record.")]
        [SerializeField] private LastHitRecord lastShotView;
        [Tooltip("Inspector view of the last hit record.")]
        [SerializeField] private LastHitRecord lastHitView;
        [Tooltip("Inspector view of the shots fired count.")]
        [SerializeField] private int shotsFiredView;
        [Tooltip("Inspector view of the hits landed count.")]
        [SerializeField] private int hitsLandedView;

        private readonly TriggerGate gate = new TriggerGate();
        private readonly ShotRecordKeeper records = new ShotRecordKeeper();
        private readonly HandSelector hands = new HandSelector(HandSide.Right);
        private readonly RaycastHit[] buffer = new RaycastHit[32];
        private GameObject marker;
        private float markerHideTime;
        private LineRenderer rayLine;
        private float rayHideTime;
        private Color rayColor;

        /// <summary>The record of the last shot, whether it hit or missed.</summary>
        public LastHitRecord LastShot { get { return records.LastShot; } }
        /// <summary>The record of the last shot that hit something.</summary>
        public LastHitRecord LastHit { get { return records.LastHit; } }
        /// <summary>The hand the shot starts from.</summary>
        public HandSide ActiveHand { get { return hands.Current; } }
        /// <summary>True while the weapon hand is the center grip.</summary>
        public bool HandCentered { get; private set; }
        /// <summary>Ticket 28: when this returns true, the Fire press is ignored (holstered hands).</summary>
        public System.Func<bool> FireBlocker { get; set; }
        /// <summary>True while the mover is tip-toeing.</summary>
        public bool TipToeNow { get { return mover != null && mover.TipToeActive; } }
        /// <summary>
        /// The size of the center band used to pick the weapon hand, from ShotSettings.handSwitchBandFraction.
        /// </summary>
        public float CenterBand { get { return settings.handSwitchBandFraction; } }

        private void Awake()
        {
            if (input == null) input = FindFirstObjectByType<FieldInputRouter>();
            if (aim == null) aim = FindFirstObjectByType<ReticleAim>();
            if (mover == null) mover = FindFirstObjectByType<TestRoomPlayerMover>();
            if (shotCamera == null) shotCamera = Camera.main;
            if (ownerRoot == null) ownerRoot = transform;
            SetupFireSound();
        }

        private void OnDestroy()
        {
            if (marker != null) Destroy(marker);
            if (rayLine != null) Destroy(rayLine.gameObject);
        }

        private void Update()
        {
            if (marker != null && marker.activeSelf && Time.time >= markerHideTime) marker.SetActive(false);
            UpdateRayLine();
            if (input == null || shotCamera == null) return;
            UpdateHand();
            bool pressed = input.FirePressed;
            if (pressed && FireBlocker != null && FireBlocker()) pressed = false;
            if (!gate.TryFire(pressed, Time.time, settings.minIntervalSeconds)) return;
            Fire();
        }

        private void UpdateHand()
        {
            int lean = mover != null ? mover.LeanSide : 0;
            bool aimActive = aim != null && aim.AimActive;
            float x = aim != null ? aim.ReticleNormalizedX : 0f;
            hands.Update(lean, aimActive, x, settings.handSwitchBandFraction, settings.lockHandWhileLeaning);
            activeHandView = hands.Current;
            HandCentered = (mover != null && mover.TipToeActive) || ComputeCentered();
        }

        private HandIndicator indicator;

        private bool CircleOrigin(out Vector2 point)
        {
            point = Vector2.zero;
            if (indicator == null) indicator = FindFirstObjectByType<HandIndicator>();
            return indicator != null && indicator.TryGetScreenPoint(out point);
        }

        private bool ComputeCentered()
        {
            if (mover != null && mover.LeanSide != 0) return false;
            bool aimActive = aim != null && aim.AimActive;
            if (!aimActive) return centerWhenAimClosed;
            return Mathf.Abs(aim.ReticleNormalizedX) <= settings.handSwitchBandFraction;
        }

        private int NearestValid(int count)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider c = buffer[i].collider;
                if (c == null) continue;
                if (ownerRoot != null && c.transform.IsChildOf(ownerRoot)) continue;
                if (buffer[i].distance < bestDistance)
                {
                    bestDistance = buffer[i].distance;
                    best = i;
                }
            }
            return best;
        }

        private void Fire()
        {
            bool aimed = aim != null && aim.AimActive;
            Vector3 cameraPosition = shotCamera.transform.position;

            Ray aimRay;
            if (aimed) aimRay = shotCamera.ScreenPointToRay(aim.ReticleScreenPoint);
            else aimRay = new Ray(cameraPosition, shotCamera.transform.forward);

            int n = Physics.RaycastNonAlloc(aimRay, buffer, settings.maxDistance, hitMask.value, QueryTriggerInteraction.Ignore);
            int aimIndex = NearestValid(n);
            Vector3 aimPoint = aimIndex >= 0 ? buffer[aimIndex].point : aimRay.origin + aimRay.direction * settings.maxDistance;

            bool tipToe = mover != null && mover.TipToeActive;
            bool centered = tipToe || ComputeCentered();
            Vector3 handLocal = centered ? settings.tipToeOriginOffset : settings.rightHandOffset;
            if (!centered && hands.Current == HandSide.Left) handLocal.x = -handLocal.x;
            Vector3 origin = shotCamera.transform.TransformPoint(handLocal);
            Vector2 circlePoint;
            if (CircleOrigin(out circlePoint)) origin = shotCamera.ScreenPointToRay(circlePoint).GetPoint(circleOriginDepth);
            Vector3 toHand = origin - cameraPosition;
            float handDistance = toHand.magnitude;
            if (handDistance > 0.0001f)
            {
                int m = Physics.RaycastNonAlloc(new Ray(cameraPosition, toHand / handDistance), buffer, handDistance, hitMask.value, QueryTriggerInteraction.Ignore);
                if (NearestValid(m) >= 0) origin = cameraPosition;
            }

            Vector3 direction = aimPoint - origin;
            if (direction.sqrMagnitude < 1e-6f) direction = aimRay.direction;
            direction.Normalize();

            float spread = aimed ? settings.aimedSpreadDegrees : settings.hipSpreadDegrees;
            float yaw;
            float pitch;
            SpreadMath.Offset(spread, Random.value, Random.value, out yaw, out pitch);
            Ray ray = new Ray(origin, SpreadMath.Apply(direction, yaw, pitch));

            int count = Physics.RaycastNonAlloc(ray, buffer, settings.maxDistance, hitMask.value, QueryTriggerInteraction.Ignore);
            int best = NearestValid(count);

            LastHitRecord record = new LastHitRecord();
            record.Hit = best >= 0;
            record.Aimed = aimed;
            record.Hand = hands.Current;
            record.TipToe = tipToe;
            record.Source = ShotSource.Shot;
            record.TimeSeconds = Time.time;
            record.Origin = ray.origin;
            record.Direction = ray.direction;

            if (best >= 0)
            {
                RaycastHit h = buffer[best];
                record.Point = h.point;
                record.Normal = h.normal;
                record.Distance = h.distance;
                record.ObjectName = h.collider.name;
                if (h.rigidbody != null && !h.rigidbody.isKinematic)
                {
                    h.rigidbody.AddForceAtPosition(ImpactMath.Impulse(ray.direction, settings.impulse), h.point, ForceMode.Impulse);
                }
                ShowMarker(h.point);
                ShowRay(ray.origin, h.point, true);
                Debug.DrawLine(ray.origin, h.point, Color.yellow, 1f);
            }
            else
            {
                Vector3 end = ray.origin + ray.direction * settings.maxDistance;
                Debug.DrawRay(ray.origin, ray.direction * settings.maxDistance, Color.gray, 1f);
                ShowRay(ray.origin, end, false);
            }

            PlayFireSound(ray.origin);
            records.Record(record);
            lastShotView = records.LastShot;
            lastHitView = records.LastHit;
            shotsFiredView = records.ShotsFired;
            hitsLandedView = records.HitsLanded;
            Debug.Log("Shot " + (aimed ? "aimed" : "hip") + (tipToe ? " from the bottom center (tip-toe): " : centered ? " from the bottom center: " : " from the " + hands.Current + " hand: ") + (record.Hit ? ("hit " + record.ObjectName + " at " + record.Distance.ToString("F2")) : "miss"));
        }

        private const int FireVoiceCount = 4;
        private AudioSource[] fireVoices;
        private int nextFireVoice;

        /// <summary>
        /// Converts a pitch shift in semitones to an audio pitch multiplier (2 to the power of semitones
        /// divided by 12).
        /// </summary>
        public static float SemitonesToPitch(float semitones)
        {
            return Mathf.Pow(2f, semitones / 12f);
        }

        private void SetupFireSound()
        {
#if UNITY_EDITOR
            if (fireClip == null)
            {
                string[] guids = UnityEditor.AssetDatabase.FindAssets("berettaM9_LethalWeapon_PH t:AudioClip");
                if (guids.Length > 0) fireClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
            }
#endif
            GameObject holder = new GameObject("ShotSound");
            holder.transform.SetParent(transform, false);
            fireVoices = new AudioSource[FireVoiceCount];
            for (int i = 0; i < FireVoiceCount; i++)
            {
                GameObject voiceObject = new GameObject("Voice" + i);
                voiceObject.transform.SetParent(holder.transform, false);
                AudioSource s = voiceObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = fireSpatialBlend;
                s.dopplerLevel = 0f;
                fireVoices[i] = s;
            }
        }

        private void PlayFireSound(Vector3 position)
        {
            if (fireClip == null || fireVoices == null) return;
            float semitones = firePitchRangeSemitones > 0f ? Random.Range(-firePitchRangeSemitones, firePitchRangeSemitones) : 0f;
            AudioSource voice = fireVoices[nextFireVoice];
            nextFireVoice = (nextFireVoice + 1) % fireVoices.Length;
            voice.transform.position = position;
            voice.spatialBlend = fireSpatialBlend;
            voice.clip = fireClip;
            voice.volume = fireVolume;
            voice.pitch = SemitonesToPitch(semitones);
            voice.Play();
        }

        private void ShowRay(Vector3 start, Vector3 end, bool hit)
        {
            if (settings.rayVisibleSeconds <= 0f) return;
            if (rayLine == null)
            {
                GameObject go = new GameObject("ShotRay");
                rayLine = go.AddComponent<LineRenderer>();
                rayLine.positionCount = 2;
                rayLine.useWorldSpace = true;
                rayLine.numCapVertices = 2;
                rayLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rayLine.receiveShadows = false;
                Shader sh = Shader.Find("Sprites/Default");
                if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh != null) rayLine.material = new Material(sh);
            }
            rayLine.widthMultiplier = settings.rayWidth;
            rayLine.SetPosition(0, start);
            rayLine.SetPosition(1, end);
            rayColor = hit ? Color.yellow : new Color(0.8f, 0.8f, 0.8f, 1f);
            rayHideTime = Time.time + settings.rayVisibleSeconds;
            rayLine.startColor = rayColor;
            rayLine.endColor = rayColor;
            rayLine.enabled = true;
        }

        private void UpdateRayLine()
        {
            if (rayLine == null || !rayLine.enabled) return;
            float remaining = rayHideTime - Time.time;
            if (remaining <= 0f)
            {
                rayLine.enabled = false;
                return;
            }
            Color c = rayColor;
            c.a = Mathf.Clamp01(remaining / Mathf.Max(0.0001f, settings.rayVisibleSeconds));
            rayLine.startColor = c;
            rayLine.endColor = c;
        }

        private void ShowMarker(Vector3 point)
        {
            if (marker == null)
            {
                marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.name = "ShotMarker";
                Collider c = marker.GetComponent<Collider>();
                if (c != null) Destroy(c);
                marker.transform.localScale = Vector3.one * 0.08f;
                Renderer r = marker.GetComponent<Renderer>();
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                if (r != null && sh != null)
                {
                    Material m = new Material(sh);
                    m.color = Color.red;
                    r.material = m;
                }
            }
            marker.transform.position = point;
            marker.SetActive(true);
            markerHideTime = Time.time + settings.markerSeconds;
        }
    }
}