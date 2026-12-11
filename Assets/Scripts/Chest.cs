// Reward chests (user 2026-12-12): every combat room clear drops one chest holding that clear's rewards,
// and each floor has one chest room with a big chest. E opens it: the lid swings up, light spills out,
// then the rewards come out in front of it. The chest is an Item (k = "chest") so it is saved with the room.
// Model: Resources/Props/hell_chest.json with nodes "Chest base" and "Chest lid" (lid pivots on its node origin,
// the hinge). Until that file exists, two boxes stand in.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CardDungeon
{
    public partial class CardDungeon
    {
        const float CHEST_BIG = 1.35f;                 // chest room box scale
        const int VAULT_BLOOD_MIN = 15, VAULT_BLOOD_MAX = 25, CLEAR_BLOOD_MIN = 3, CLEAR_BLOOD_MAX = 6;
        const float CHEST_APPEAR = .6f, CHEST_LID = 110f;

        class ChestState { public List<Item> con = new(); public bool big, spilled; public List<Item> main = new(); public float born = -1, openT = -1; }
        class ChestGo { public GameObject g; public Transform body, lid; public Light l; }
        readonly Dictionary<Item, ChestGo> chestGo = new();

        static ChestState CS(Item it) => it.group as ChestState;
        bool ChestDone(Item it) => it.k == "chest" && CS(it) is { } s && (s.openT >= 0 || (s.born >= 0 && time - s.born < CHEST_APPEAR));

        Item VaultChest()
        {
            var s = new ChestState { big = true };
            s.con.Add(new Item { k = "pack", pt = "basic" }); s.con.Add(HellItem(CXM, CYM));
            int blood = Random.Range(VAULT_BLOOD_MIN, VAULT_BLOOD_MAX + 1);
            for (int i = 0; i < 5; i++) s.con.Add(new Item { k = "chip", v = blood / 5 + (i < blood % 5 ? 1 : 0) });
            return new Item { k = "chest", x = CXM, y = CYM, group = s };
        }

        /// <summary>RoomClear: moves the drops made since `first` into one chest (boss relic and stairs stay out).</summary>
        void ChestFromClear(Room r, int first)
        {
            if (r.type is not ("fight" or "elite" or "boss")) return;
            var s = new ChestState { born = time };
            for (int i = items.Count - 1; i >= first; i--)
            {
                var it = items[i]; if (it.k == "stairs" || (it.k == "pack" && it.pt == "relic")) continue;
                s.con.Insert(0, it); items.RemoveAt(i);
            }
            if (s.con.Count == 0) { int n = Random.Range(CLEAR_BLOOD_MIN, CLEAR_BLOOD_MAX + 1); for (int i = 0; i < n; i++) s.con.Add(new Item { k = "chip" }); }
            // centre, or the nearest free spot; never on the player
            float x = CXM, y = CYM;
            for (int ring = 0; ring < 8; ring++)
            {
                bool ok = false;
                for (int a = 0; a < Mathf.Max(1, ring * 8) && !ok; a++)
                {
                    float an = a * Mathf.PI * 2 / Mathf.Max(1, ring * 8), tx = CXM + Mathf.Cos(an) * ring * 40, ty = CYM + Mathf.Sin(an) * ring * 30;
                    if (HitObsM(tx, ty, 34) || dist(tx, ty, px, py) < 60 || items.Any(q => dist(q.x, q.y, tx, ty) < 50)) continue;
                    x = tx; y = ty; ok = true;
                }
                if (ok) break;
            }
            items.Add(new Item { k = "chest", x = x, y = y, group = s });
            fx.Add(new Fx { ring = true, x = x, y = y, t = .5f, rc = "#ff3b4e", rr = 36 }); // summoning circle
        }

        void ChestOpen(Item it)
        {
            var s = CS(it); if (s == null || s.openT >= 0 || (s.born >= 0 && time - s.born < CHEST_APPEAR)) return;
            s.openT = time; shake = Mathf.Max(shake, .08f);
        }

        void ChestSpill(Item it, ChestState s)
        {
            s.spilled = true;
            var main = s.con.Where(q => q.k is not ("chip" or "heart" or "soul" or "key")).ToList();
            var small = s.con.Except(main).ToList(); s.main = main;
            for (int i = 0; i < main.Count; i++) { main[i].x = it.x + (i - (main.Count - 1) / 2f) * 70; main[i].y = it.y + 52; items.Add(main[i]); }
            for (int i = 0; i < small.Count; i++)
            {
                float an = Mathf.PI * (.15f + .7f * (small.Count == 1 ? .5f : i / (small.Count - 1f))), rr = Random.Range(40f, 70f);
                var q = small[i]; q.x = Mathf.Clamp(it.x + Mathf.Cos(an) * rr * 1.3f, L + 30, R - 30); q.y = Mathf.Clamp(it.y + Mathf.Sin(an) * rr, T + 40, B - 30); items.Add(q);
            }
            foreach (var q in s.con) for (int k = 0; k < 8; k++) { float a = Random.Range(0, 6.28f), v = Random.Range(60, 180); fx.Add(new Fx { x = q.x, y = q.y, vx = Mathf.Cos(a) * v, vy = Mathf.Sin(a) * v, t = .5f, c = "#ffd166" }); }
            s.con.Clear();
        }

        static float BackOut(float t) { t = Mathf.Clamp01(t); const float c = 1.70158f; return 1 + (c + 1) * Mathf.Pow(t - 1, 3) + c * Mathf.Pow(t - 1, 2); }

        void ChestTick(float dt)
        {
            foreach (var k in chestGo.Keys.Where(k => !chestGo[k].g || !items.Contains(k)).ToList()) { if (chestGo[k].g) Destroy(chestGo[k].g); chestGo.Remove(k); }
            if (room?.g3 == null) return;
            foreach (var it in items.Where(q => q.k == "chest").ToList())
            {
                var s = CS(it); if (s == null) continue;
                if (!chestGo.TryGetValue(it, out var c)) chestGo[it] = c = ChestBuild(s.big);
                float sc = s.big ? CHEST_BIG : 1, at = s.born < 0 ? 9 : time - s.born;
                float grow = at < .25f ? 0 : BackOut((at - .25f) / .3f);
                float sy = 1, sxz = 1, ang = 0, li = 0;
                if (s.openT >= 0)
                {
                    float k = time - s.openT;
                    if (k < .1f) { float p = Mathf.Sin(k / .1f * Mathf.PI); sy = 1 - .1f * p; sxz = 1 + .06f * p; }
                    ang = CHEST_LID * BackOut((k - .1f) / .35f);
                    li = k < .15f ? 0 : k < .3f ? (k - .15f) / .15f * 3 : Mathf.Lerp(3, 1.8f, (k - .3f) / .2f);
                    if (k >= .3f && !s.spilled) ChestSpill(it, s);
                    if (s.spilled && !s.main.Any(items.Contains)) li = 0; // emptied: light off, lid stays open
                }
                c.g.transform.position = new Vector3(it.x / 40f, 0, -it.y / 40f);
                c.body.localScale = new Vector3(sxz, sy, sxz) * sc * grow;
                c.lid.localRotation = Quaternion.Euler(ang, 0, 0);
                c.l.intensity = li * (s.big ? 1.5f : 1); c.l.range = s.big ? 5 : 3.5f;
            }
        }

        ChestGo ChestBuild(bool big)
        {
            var root = new GameObject("Chest"); root.transform.SetParent(room.g3.transform, true);
            var body = new GameObject("ChestBody").transform; body.SetParent(root.transform, false);
            Transform lid;
            var bn = Props3D.LoadNode("hell_chest", "Chest base"); var ln = Props3D.LoadNode("hell_chest", "Chest lid");
            if (bn != null && ln != null)
            {
                MeshPart(body, bn.Value.mesh, bn.Value.mats, Vector3.zero);
                lid = new GameObject("ChestLid").transform; lid.SetParent(body, false); lid.localPosition = ln.Value.t;
                MeshPart(lid, ln.Value.mesh, ln.Value.mats, Vector3.zero);
            }
            else
            {   // stand-in until hell_chest.json arrives: 1.2 x .8 box, lid hinged at the back top edge
                Box(body, new Vector3(0, .3f, 0), new Vector3(1.2f, .6f, .8f), new Color(.35f, .08f, .06f));
                Box(body, new Vector3(0, .32f, -.41f), new Vector3(.18f, .2f, .04f), new Color(.85f, .65f, .25f)); // lock, camera side
                lid = new GameObject("ChestLid").transform; lid.SetParent(body, false); lid.localPosition = new Vector3(0, .6f, .4f);
                Box(lid, new Vector3(0, .14f, -.4f), new Vector3(1.24f, .28f, .84f), new Color(.45f, .1f, .07f));
            }
            UtsToonify.Apply(root);
            var l = new GameObject("ChestLight").AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1, .69f, .38f); l.shadows = LightShadows.None; l.intensity = 0;
            l.transform.SetParent(body, false); l.transform.localPosition = new Vector3(0, .6f, 0);
            return new ChestGo { g = root, body = body, lid = lid, l = l };

            static void MeshPart(Transform t, Mesh m, Material[] mats, Vector3 at) { t.gameObject.AddComponent<MeshFilter>().sharedMesh = m; t.gameObject.AddComponent<MeshRenderer>().sharedMaterials = mats; }
            static void Box(Transform p, Vector3 pos, Vector3 size, Color col)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(p, false); b.transform.localPosition = pos; b.transform.localScale = size;
                b.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = col };
            }
        }
    }
}
