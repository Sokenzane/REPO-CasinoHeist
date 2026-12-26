using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CasinoHeist
{
    internal static class Placement
    {
        static readonly Vector3[] Directions = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        static readonly int Floor = LayerMask.GetMask("Default");
        static readonly int Solid = LayerMask.GetMask("Default", "PhysGrabObject", "PhysGrabObjectHinge", "StaticGrabObject");
        const QueryTriggerInteraction Ignore = QueryTriggerInteraction.Ignore;
        static Vector3? previous;
        static bool Foreign(Transform t)
        {
            for (; t; t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("gambling") || n.Contains("dirtygames") || n.Contains("casino") ||
                    n.Contains("slotmachine") || n.Contains("pokerroom")) return true;
            }
            return false;
        }

        static bool FloorAt(Vector3 p, out Vector3 hit)
        {
            bool ok = Physics.Raycast(p + Vector3.up * .55f, Vector3.down, out var h, 1.14f, Floor, Ignore)
                    && h.normal.y > .99f && !Foreign(h.collider.transform);
            hit = h.point;
            return ok;
        }

        static bool Clear(Vector3 p)
        {
            if (Physics.CheckBox(p + Vector3.up * 1.04f, new Vector3(.7f, 1, .7f), Quaternion.identity, Solid, Ignore)) return false;
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    if (!FloorAt(p + new Vector3(i * .69f, 0, j * .69f), out var f) || Mathf.Abs(f.y - p.y) > .035f) return false;
            return Directions.Any(dir => Physics.Raycast(p + Vector3.up * .68f, dir, out var wall, 2.4f, Floor, Ignore)
                && Mathf.Abs(wall.normal.y) < .2f);
        }

        static Vector3 Hint(Vector3 p)
        {
            foreach (float d in new[] { 3f, 2.2f, 1.45f, 1f })
                foreach (var dir in Directions)
                    if (FloorAt(p + dir * d, out var f) && Mathf.Abs(f.y - p.y) < .12f &&
                        !Physics.Linecast(p + Vector3.up * .18f, f + Vector3.up * .18f, Solid, Ignore)) return f;
            return p + Vector3.back * .64f;
        }

        public static bool Pick(Visit v, bool fixedSpot)
        {
            var truck = LevelGenerator.Instance.LevelPathTruck;
            var start = truck ? truck.transform.position : PlayerAvatar.instance.transform.position;
            var anchor = ShopManager.instance.extractionPoint;
            Vector3 end = anchor ? anchor.transform.position : ShopManager.instance.transform.position;
            var ext = RoundDirector.instance.extractionPointList.Where(x => x).Select(x => x.transform.position).ToList();
            if (anchor) ext.Add(end);
            var anchors = new List<Vector3> { end, start };
            var points = SemiFunc.LevelPointsGetAll();
            if (points != null) anchors.AddRange(points.Where(pt => pt && !pt.Truck && !Foreign(pt.transform)).Select(pt => pt.transform.position));
            anchors.AddRange(Object.FindObjectsByType<ItemVolume>(FindObjectsSortMode.None).Where(x => !Foreign(x.transform)).Select(x => x.transform.position));
            var bounds = new Bounds(start, Vector3.zero);
            foreach (var a in anchors) if ((a - start).sqrMagnitude < 6400) bounds.Encapsulate(a);
            bounds.Expand(new Vector3(22, 0, 22));
            var blocked = new List<Bounds>();
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (c.bounds.size.sqrMagnitude < 3) continue;
                var room = c.GetComponentInParent<RoomVolume>();
                if (!Foreign(c.transform) && !(room && room.Truck && c.isTrigger)) continue;
                var b = c.bounds;
                b.Expand(1.5f);
                blocked.Add(b);
            }
            Doors.Find();
            var options = new List<Vector3>();
            var aisle = Vector3.ProjectOnPlane(end - start, Vector3.up);
            var levels = anchors.SelectMany(a => new[] { Mathf.RoundToInt(a.y), Mathf.RoundToInt(a.y) - 1 }).Where(y => Mathf.Abs(y - start.y) < 6).Distinct().OrderBy(y => y);
            foreach (int y in levels)
                for (float x = Mathf.Floor(bounds.min.x); x < bounds.max.x; x += .85f)
                    for (float z = Mathf.Floor(bounds.min.z); z < bounds.max.z; z += .85f)
                    {
                        if (!FloorAt(new Vector3(x, y, z), out var p) || p.y < -65) continue;
                        if (Mathf.Abs(p.y - start.y) > 1.15f && !anchors.Any(a => Mathf.Abs(p.y - a.y) < .45f)) continue;
                        var d = Vector3.ProjectOnPlane(p - start, Vector3.up);
                        float t = Vector3.Dot(d, aisle) / Mathf.Max(.1f, aisle.sqrMagnitude);
                        if (d.magnitude < 4 || (d - aisle * Mathf.Clamp01(t)).magnitude < 2 ||
                            ext.Any(e => Vector3.ProjectOnPlane(e - p, Vector3.up).magnitude < 3) ||
                            blocked.Any(b => b.Contains(p + Vector3.up)) || !Clear(p) ||
                            Doors.Hit(p, Quaternion.identity, new Vector3(.7f, 1, .7f))) continue;
                        // Keep the search on the shop side of walls.
                        if (!anchors.Any(a => (a - p).sqrMagnitude < 144 &&
                            !Physics.Linecast(p + Vector3.up * 1.35f, new Vector3(a.x, p.y + 1.35f, a.z), Floor, Ignore))) continue;
                        options.Add(p);
                        if (fixedSpot) goto choose;
                    }
                choose:
            if (options.Count == 0) return false;
            if (!fixedSpot && previous.HasValue && options.Any(o => (o - previous.Value).sqrMagnitude > 4))
                options.RemoveAll(o => (o - previous.Value).sqrMagnitude <= 4);
            var random = new System.Random(v.Id + v.Seq + System.Environment.TickCount);
            v.Hatch = options[fixedSpot ? 0 : random.Next(options.Count)];
            previous = v.Hatch;
            v.Hint = ModConfig.HintCard.Value ? Hint(v.Hatch) : v.Hatch;
            return true;
        }
    }

    internal static class Layout
    {
        public static readonly Vector3 Ladder = new Vector3(-2.22f, 0, -2.295f);
        public static readonly Vector3 Landing = new Vector3(-1.85f, .24f, -1.47f);
        public static readonly Vector3 Deal = new Vector3(0, .86f, -.055f);
        // Spare stools use the unused rail positions, starting with the outside pair.
        public static float Angle(int i, int n)
        {
            if (n < 4)
            {
                int slot = n == 3 ? i : i == 0 ? 1 : i == 1 ? 2 : i == 2 ? 0 : 3;
                return (slot - 1.5f) * .686f;
            }
            return (i / (n - 1f) - .5f) * 2.06f;
        }
        public static Vector3 Seat(float a) => new Vector3(2.03f * Mathf.Sin(a), 0, .56f - 2.21f * Mathf.Cos(a));
        public static Vector3 Spot(float a) => new Vector3(1.227f * Mathf.Sin(a), .841f, .56f - 1.39f * Mathf.Cos(a));
        public static Quaternion Facing(float a) => Quaternion.LookRotation(Vector3.ProjectOnPlane(Spot(a) - Seat(a), Vector3.up));
        public static float ChipScale(int seats) => seats == 6 ? .69f : seats == 5 ? .87f : 1;
        public static Vector3 Chip(int i, int seats, bool final) => new Vector3((i - 2) * .123f * ChipScale(seats), final ? .024f : .012f, final ? -.168f : .167f);
    }
}
