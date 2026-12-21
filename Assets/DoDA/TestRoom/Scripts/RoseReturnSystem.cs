using System.Collections.Generic;
using System.Text;
using DoDA.Data;
using DoDA.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Ticket 30: builds the vase return grids from the RoseObject components of the scene (grouped by
    /// target vase, in hierarchy order), adds a RoseLocation to each, owns the hidden check and shows a
    /// development-only label of counts (F9 hides it). The 3D slots of a vase are ordered along the axis
    /// between its outermost ROSE locations. At the start the axis points from the first ROSE toward the
    /// last (hierarchy order), and each time the return panel opens it flips if needed so that right is the
    /// camera's right. A piece shows in the slot that matches its position in the vase grid, tinted with
    /// its own color. It creates itself when a scene has RoseObjects, so no scene edits are needed.
    /// </summary>
    public sealed class RoseReturnSystem : MonoBehaviour
    {
        /// <summary>The UI owner name of the return panel (see FieldInputRouter.UiOwner).</summary>
        public const string PanelOwner = "ROSE-RETURN";

        private static readonly Color[] Palette =
        {
            new Color(0.90f, 0.25f, 0.25f, 1f),
            new Color(0.25f, 0.55f, 0.95f, 1f),
            new Color(0.30f, 0.80f, 0.35f, 1f),
            new Color(0.95f, 0.80f, 0.20f, 1f),
            new Color(0.75f, 0.40f, 0.90f, 1f),
            new Color(0.95f, 0.55f, 0.15f, 1f),
            new Color(0.20f, 0.80f, 0.80f, 1f),
            new Color(0.95f, 0.45f, 0.70f, 1f)
        };

        [Tooltip("Show the development label of the hidden return counts. The player is never told whether a ROSE is right; this label is for testing only. F9 toggles it.")]
        [SerializeField] private bool showTestCounts = true;

        private PlayerInventory player;
        private RoseReturnBook book;
        private RoseReturnPanel panel;
        private readonly Dictionary<VaseReturn, List<RoseLocation>> locations = new Dictionary<VaseReturn, List<RoseLocation>>();
        private readonly Dictionary<VaseReturn, VaseObject> vaseObjects = new Dictionary<VaseReturn, VaseObject>();
        private readonly Dictionary<VaseReturn, Vector3> axes = new Dictionary<VaseReturn, Vector3>();
        private readonly Dictionary<ItemDefinition, Color> colors = new Dictionary<ItemDefinition, Color>();
        private static RoseReturnSystem current;

        private string message = string.Empty;
        private float messageUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindFirstObjectByType<RoseReturnSystem>() != null) return;
            if (FindFirstObjectByType<RoseObject>() == null) return;
            new GameObject("RoseReturnSystem").AddComponent<RoseReturnSystem>();
        }

        private void Start()
        {
            player = FindFirstObjectByType<PlayerInventory>();
            if (player == null)
            {
                Debug.LogError("ROSE return: no PlayerInventory in the scene.");
                enabled = false;
                return;
            }

            InventoryFixtureData fixture = player.Fixture;
            Dictionary<VaseObject, List<RoseObject>> groups = new Dictionary<VaseObject, List<RoseObject>>();
            foreach (RoseObject found in FindObjectsByType<RoseObject>(FindObjectsSortMode.None))
            {
                if (found.TargetVase == null)
                {
                    Debug.LogWarning("ROSE return: " + found.name + " has no target vase.");
                    continue;
                }

                List<RoseObject> list;
                if (!groups.TryGetValue(found.TargetVase, out list))
                {
                    list = new List<RoseObject>();
                    groups[found.TargetVase] = list;
                }

                list.Add(found);
            }

            List<VaseReturn> vases = new List<VaseReturn>();
            foreach (KeyValuePair<VaseObject, List<RoseObject>> pair in groups)
            {
                List<RoseObject> roses = pair.Value;
                roses.Sort((a, b) => string.CompareOrdinal(PathKey(a.transform), PathKey(b.transform)));
                List<ItemDefinition> prototypes = new List<ItemDefinition>();
                List<string> labels = new List<string>();
                List<RoseObject> used = new List<RoseObject>();
                foreach (RoseObject rose in roses)
                {
                    ItemDefinition def = FindRoseItem(fixture, rose.EvidenceInstanceId);
                    if (def == null)
                    {
                        Debug.LogWarning("ROSE return: no item is linked to evidence '" + rose.EvidenceInstanceId + "' (" + rose.name + ").");
                        continue;
                    }

                    prototypes.Add(def);
                    labels.Add(rose.name);
                    used.Add(rose);
                }

                if (prototypes.Count == 0) continue;
                VaseReturn vr = VaseReturn.Create(pair.Key.GetInstanceID().ToString(), (pair.Key.name == pair.Key.VaseTypeId ? pair.Key.name : pair.Key.name + " (" + pair.Key.VaseTypeId + ")"), prototypes, labels);
                List<RoseLocation> spots = new List<RoseLocation>();
                for (int i = 0; i < used.Count; i++)
                {
                    RoseLocation spot = used[i].gameObject.AddComponent<RoseLocation>();
                    spot.Setup(this, vr, i);
                    spots.Add(spot);
                }

                locations[vr] = spots;
                vaseObjects[vr] = pair.Key;
                axes[vr] = InitialAxis(spots, pair.Key);
                vases.Add(vr);
            }

            book = new RoseReturnBook(vases);
            int colorIndex = 0;
            foreach (VaseReturn vr in vases)
            {
                foreach (VasePiece piece in vr.Pieces)
                {
                    colors[piece.Item] = Palette[colorIndex % Palette.Length];
                    colorIndex++;
                }
            }

            foreach (VaseReturn vr in vases)
            {
                RankLocations(vr);
                Refresh(vr);
            }

            current = this;
            panel = new GameObject("RoseReturnPanel").AddComponent<RoseReturnPanel>();
            panel.Init(this, player, book);
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }

        /// <summary>
        /// Ticket 30: the color of an item for every screen. A ROSE piece has its own palette color; every
        /// other item keeps the fixture color by id.
        /// </summary>
        public static Color ColorFor(InventoryFixtureData fixture, ItemDefinition item)
        {
            Color c;
            if (current != null && item != null && current.colors.TryGetValue(item, out c)) return c;
            return fixture.ColorFor(item.Id);
        }
        private static string PathKey(Transform t)
        {
            StringBuilder sb = new StringBuilder();
            while (t != null)
            {
                sb.Insert(0, t.GetSiblingIndex().ToString("D5") + "/");
                t = t.parent;
            }

            return sb.ToString();
        }

        private static ItemDefinition FindRoseItem(InventoryFixtureData fixture, string evidenceId)
        {
            if (string.IsNullOrEmpty(evidenceId)) return null;
            foreach (ItemDefinition def in fixture.Items)
            {
                if (string.Equals(def.RoseEvidenceId, evidenceId, System.StringComparison.Ordinal)) return def;
            }

            return null;
        }

        private static Vector3 InitialAxis(List<RoseLocation> spots, VaseObject vaseObject)
        {
            float best = 0f;
            Vector3 dir = Vector3.zero;
            for (int i = 0; i < spots.Count; i++)
            {
                for (int j = i + 1; j < spots.Count; j++)
                {
                    Vector3 d = spots[j].transform.position - spots[i].transform.position;
                    d.y = 0f;
                    if (d.sqrMagnitude > best)
                    {
                        best = d.sqrMagnitude;
                        dir = d;
                    }
                }
            }

            if (best < 0.0001f)
            {
                dir = vaseObject.transform.right;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector3.right;
            }

            dir.Normalize();
            if (spots.Count > 1)
            {
                Vector3 span = spots[spots.Count - 1].transform.position - spots[0].transform.position;
                if (Vector3.Dot(span, dir) < 0f) dir = -dir;
            }

            return dir;
        }

        private void RankLocations(VaseReturn vase)
        {
            List<RoseLocation> sorted = new List<RoseLocation>(locations[vase]);
            Vector3 axis = axes[vase];
            sorted.Sort((a, b) => Vector3.Dot(a.transform.position, axis).CompareTo(Vector3.Dot(b.transform.position, axis)));
            for (int i = 0; i < sorted.Count; i++) sorted[i].SetIndex(i);
        }

        /// <summary>
        /// Called when the return panel opens: right becomes the camera's right as the player sees the vase
        /// now.
        /// </summary>
        public void PrepareVase(VaseReturn vase)
        {
            if (!axes.ContainsKey(vase)) return;
            Camera cam = Camera.main;
            if (cam != null && Vector3.Dot(axes[vase], cam.transform.right) < 0f) axes[vase] = -axes[vase];
            RankLocations(vase);
            Refresh(vase);
        }

        /// <summary>
        /// The color of an item for this system: its palette color, otherwise the fixture color by id, and
        /// white when there is no item.
        /// </summary>
        public Color ColorOf(ItemDefinition item)
        {
            Color c;
            if (item != null && colors.TryGetValue(item, out c)) return c;
            return item == null ? Color.white : player.Fixture.ColorFor(item.Id);
        }

        /// <summary>Shows a short message for 2.5 seconds.</summary>
        public void Say(string text)
        {
            message = text;
            messageUntil = Time.time + 2.5f;
        }

        /// <summary>Updates each slot of the vase to match the vase grid.</summary>
        public void Refresh(VaseReturn vase)
        {
            List<RoseLocation> spots;
            if (!locations.TryGetValue(vase, out spots)) return;
            foreach (RoseLocation spot in spots)
            {
                ItemDefinition occupant = vase.OccupantAt(spot.Index);
                spot.SetShown(occupant != null, occupant == null ? Color.white : ColorOf(occupant));
            }
        }

        /// <summary>
        /// Handles an interaction with a slot: takes the piece when the slot holds one, and otherwise opens the
        /// return panel for the vase.
        /// </summary>
        public void Interact(RoseLocation spot)
        {
            VaseReturn vase = spot.Vase;
            if (vase.OccupantAt(spot.Index) != null)
            {
                string msg;
                vase.TakeFromLocation(spot.Index, player.Loadout.Grid, out msg);
                Say(msg);
                Refresh(vase);
            }
            else if (panel != null)
            {
                panel.Open(vase);
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) showTestCounts = !showTestCounts;
        }

        private void OnGUI()
        {
            if (message.Length > 0 && Time.time <= messageUntil)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 220f, Screen.height - 180f, 440f, 28f), message);
            }

            if (showTestCounts && book != null && player != null)
            {
                ReturnCounts c = book.Count(player.Loadout.Grid);
                GUI.Label(new Rect(8f, 8f, 700f, 24f), "ROSE return (test only, F9 hides): right " + c.Right + ", wrong place " + c.Misplaced + ", other vase " + c.OtherVase + ", carried " + c.Carried + ", dropped " + c.Dropped);
            }
        }
    }
}
