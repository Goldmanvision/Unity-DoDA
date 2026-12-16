using DoDA.Gameplay;
using UnityEngine;

namespace DoDA.TestRoom
{
    // Ticket 23 test only: ray cast shot from the active hand, impact push and last-hit record.
    // Add this component to the Player object. Empty references are found when the scene starts.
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
        [SerializeField] private ShotSettings settings = new ShotSettings();

        [Header("Read only, updated while playing")]
        [SerializeField] private HandSide activeHandView;
        [SerializeField] private LastHitRecord lastShotView;
        [SerializeField] private LastHitRecord lastHitView;
        [SerializeField] private int shotsFiredView;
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

        public LastHitRecord LastShot { get { return records.LastShot; } }
        public LastHitRecord LastHit { get { return records.LastHit; } }
        public HandSide ActiveHand { get { return hands.Current; } }

        private void Awake()
        {
            if (input == null) input = FindFirstObjectByType<FieldInputRouter>();
            if (aim == null) aim = FindFirstObjectByType<ReticleAim>();
            if (mover == null) mover = FindFirstObjectByType<TestRoomPlayerMover>();
            if (shotCamera == null) shotCamera = Camera.main;
            if (ownerRoot == null) ownerRoot = transform;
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
            if (!gate.TryFire(input.FirePressed, Time.time, settings.minIntervalSeconds)) return;
            Fire();
        }

        private void UpdateHand()
        {
            int lean = mover != null ? mover.LeanSide : 0;
            bool aimActive = aim != null && aim.AimActive;
            float x = aim != null ? aim.ReticleNormalizedX : 0f;
            hands.Update(lean, aimActive, x, settings.handSwitchBandFraction, settings.lockHandWhileLeaning);
            activeHandView = hands.Current;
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
            Vector3 handLocal = tipToe ? settings.tipToeOriginOffset : settings.rightHandOffset;
            if (!tipToe && hands.Current == HandSide.Left) handLocal.x = -handLocal.x;
            Vector3 origin = shotCamera.transform.TransformPoint(handLocal);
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

            records.Record(record);
            lastShotView = records.LastShot;
            lastHitView = records.LastHit;
            shotsFiredView = records.ShotsFired;
            hitsLandedView = records.HitsLanded;
            Debug.Log("Shot " + (aimed ? "aimed" : "hip") + (tipToe ? " from the bottom center (tip-toe): " : " from the " + hands.Current + " hand: ") + (record.Hit ? ("hit " + record.ObjectName + " at " + record.Distance.ToString("F2")) : "miss"));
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