using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
using static CasinoHeist.BakedModel;
using Object = UnityEngine.Object;

namespace CasinoHeist
{
    internal sealed class SceneSet : IDisposable
    {
        readonly Transform root, room, hatch, lid, cover, hint, chest, head;
        readonly Transform[] upper = new Transform[2], fore = new Transform[2], hand = new Transform[2];
        readonly List<Transform> piles = new List<Transform>();
        readonly Vector3[] spots;
        readonly Quaternion[] turns;
        readonly Light under, marquee;
        readonly Transform closedSign, highlight, leavePlate, helpPlate, accusePlate, trick, token, point, sleeve;
        readonly TextMeshPro bubble;
        readonly Material neon;
        bool gloat, sulk, shock;
        float chipSlide;
        static readonly Vector3 Grip = new Vector3(.054f, -.267f, .115f);
        static readonly Vector3 PointElbow = new Vector3(.567f, .923f, .845f), PointWrist = new Vector3(.823f, 1.150f, .618f),
            PointTip = new Vector3(1.010f, 1.316f, .452f), HoleCard = new Vector3(.0615f, .86f, .283f);
        public bool HasHighlight => highlight.gameObject.activeSelf;
        public Vector3 HighlightPoint => highlight.position;
        public void Highlight(int seat, int choice, View s)
        {
            highlight.gameObject.SetActive(seat >= 0);
            leavePlate.gameObject.SetActive(seat >= 0);
            if (seat < 0) return;
            accusePlate.gameObject.SetActive(s.CanAccuse(seat));
            var facing = turns[seat];
            var origin = spots[seat];
            leavePlate.localPosition = origin + facing * new Vector3(0, .098f, -.328f);
            leavePlate.localRotation = facing;
            Vector3 center;
            float w = .152f, d = .103f;
            if (choice < 5)
            {
                center = origin + facing * Layout.Chip(choice, spots.Length, s.ShowingFinal) + Vector3.up * .025f;
                w = d = .123f * Layout.ChipScale(spots.Length);
            }
            else if (choice == Controls.Confirm) { center = Layout.Deal; facing = Quaternion.identity; w = .46f; d = .164f; }
            else if (choice == Controls.Help) { center = leavePlate.localPosition + facing * helpPlate.localPosition + Vector3.up * .009f; w = .10f; }
            else if (choice == Controls.Accuse) { center = leavePlate.localPosition + facing * accusePlate.localPosition + Vector3.up * .009f; w = .25f; }
            else if (choice == Controls.Leave) { center = leavePlate.localPosition + Vector3.up * .009f; w = .222f; }
            else center = origin + facing * new Vector3((choice - 7) * .148f, .023f, -.168f);
            highlight.localPosition = center;
            highlight.localRotation = facing;
            highlight.localScale = new Vector3(w, 1, d);
        }
        readonly AudioSource sound, clink, behind;
        readonly AudioClip slide, chips, laugh, growl, whistle;
        readonly TMP_FontAsset font;
        Transform live, flying;
        Vector3 target;
        Quaternion endRot;
        bool flipping, opened, diverted, marked, whistled, pushed;
        float lastDeal = -10, sweep = -10, snicker = -10, divertAt = -10, judgedAt = -10;
        byte verdict;
        const float DivertTime = 2.1f;
        int revision = -1, busts;
        int[] counts;
        Phase phase;
        static readonly Color Ink = new Color(.074f, .034f, .064f);
        static readonly Vector3 Shoe = new Vector3(.808f, 1.05f, .36f);

        public SceneSet(Visit v)
        {
            Load();
            try { font = TMP_Settings.defaultFontAsset; }
            catch (Exception ex) { Plugin.Log.LogDebug(ex.Message); }
            if (!font) font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();
            root = Part("CasinoHeist", null, Vector3.zero);
            room = Part("Room", root, v.Basement);
            Part("Table", room, Vector3.zero);
            Part("Marquee", room, Vector3.zero);
            marquee = Lamp(room, new Vector3(0, 2.14f, 1.91f), 1.35f, 2.6f);
            marquee.color = new Color(1, .32f, .11f);
            Lamp(room, new Vector3(-1.41f, 1.32f, 1.87f), 1.1f, 2.45f);
            Lamp(room, new Vector3(1.59f, 1.61f, 1.79f), .97f, 2.3f);
            trick = Card(room, Vector3.zero, 0);
            trick.localScale = Vector3.one;
            trick.gameObject.SetActive(false);
            sleeve = Part("Back", room, Vector3.zero);
            sleeve.gameObject.SetActive(false);
            // What he says while pointing, above his head, facing the players.
            bubble = Text(room, Lang.T("Oh, look over there!", "Oh, regardez là-bas !"), new Vector3(0, 2.0f, .93f), .1f, new Color(1, .93f, .78f));
            if (bubble) { bubble.transform.localRotation = Quaternion.identity; bubble.gameObject.SetActive(false); }
            token = Part("Chip4", room, Vector3.zero);
            highlight = Part("Selection", room, Vector3.zero);
            neon = new Material(room.GetComponent<Renderer>().sharedMaterial.shader) { color = Color.yellow };
            neon.EnableKeyword("_EMISSION");
            neon.SetColor("_EmissionColor", new Color(2.2f, 1.05f, .06f));
            for (int j = 0; j < 4; j++)
            {
                float side = (j % 2) - .5f;
                var strip = Part("Card", highlight, j < 2 ? Vector3.right * side : Vector3.forward * side);
                strip.localScale = j < 2 ? new Vector3(.65f, 1, 6.1f) : new Vector3(8.9f, 1, .43f);
                strip.GetComponent<Renderer>().sharedMaterial = neon;
            }
            leavePlate = Part("Exit control", room, Vector3.zero);
            Part("Card", leavePlate, Vector3.zero).localScale = new Vector3(1.8f, 1, .55f);
            Text(leavePlate, Lang.T("LEAVE", "PARTIR"), Vector3.up * .006f, .049f, Ink);
            helpPlate = Part("Help control", leavePlate, new Vector3(.18f, 0, 0));
            Part("Card", helpPlate, Vector3.zero).localScale = new Vector3(.8f, 1, .55f);
            Text(helpPlate, "?", Vector3.up * .006f, .058f, Ink);
            accusePlate = Part("Accuse control", leavePlate, new Vector3(-.255f, 0, 0));
            Part("Card", accusePlate, Vector3.zero).localScale = new Vector3(2.05f, 1, .55f);
            Text(accusePlate, Lang.T("ACCUSE", "DÉNONCER"), Vector3.up * .006f, .042f, new Color(.7f, .035f, .055f));
            accusePlate.gameObject.SetActive(false);
            Highlight(-1, -1, v.Table);
            Part("Ladder", room, Layout.Ladder);
            Part("Bulb", room, Vector3.left * .67f);
            Part("Glow", room, Vector3.left * .67f);
            Lamp(room, new Vector3(-.67f, 1.91f, .02f), 2.2f, 5.2f);
            Lamp(room, new Vector3(-.67f, 2.19f, .02f), .27f, .76f);
            // Solid boundaries on the game's normal walkable layer. The ladder is a travel target.
            Solid(new Vector3(0, -.126f, 0), new Vector3(6.3f, .25f, 5.3f));
            Solid(new Vector3(0, 2.7f, 0), new Vector3(6.3f, .2f, 5.3f));
            for (int s = -1; s <= 1; s += 2)
            {
                Solid(new Vector3(s * 3.1f, 1.3f, 0), new Vector3(.2f, 2.6f, 5.25f));
                Solid(new Vector3(0, 1.3f, s * 2.6f), new Vector3(6, 2.6f, .2f));
            }
            Solid(new Vector3(0, .41f, .04f), new Vector3(3.1f, .82f, 1.04f));
            Solid(new Vector3(0, .41f, -.656f), new Vector3(2.26f, .82f, .46f));
            Solid(new Vector3(0, .41f, -1), new Vector3(1.34f, .82f, .33f));
            Solid(new Vector3(0, .73f, 1.05f), new Vector3(.84f, 1.46f, .65f));
            Solid(new Vector3(2.32f, .59f, 1.19f), new Vector3(.76f, 1.18f, 1.38f));
            Solid(new Vector3(-2.39f, .31f, 1.52f), new Vector3(.76f, .62f, .7f));
            Solid(new Vector3(2.44f, .31f, -1.83f), new Vector3(.76f, .62f, .7f));
            hatch = Part("HatchFrame", root, v.Hatch);
            lid = Part("Hatch", hatch, new Vector3(0, 0, .5f));
            cover = Part(v.Cover.ToString(), hatch, new Vector3(-.48f, .05f, 0));
            cover.localRotation = Quaternion.Euler(0, -12, 0);
            under = Lamp(hatch, Vector3.up * .14f, 0, 1.6f);
            hint = Card(root, v.Hint, 0);
            hint.localScale = Vector3.one * 1.6f;
            sound = Audio(room, new Vector3(0, 1, .41f));
            clink = Audio(hatch, Vector3.up * .16f);
            slide = Clip(0, .26f);
            chips = Clip(1, .51f);
            laugh = Clip(2, .76f);
            growl = Clip(3, 1.1f);
            whistle = Clip(4, .9f);
            behind = Audio(room, new Vector3(.9f, 1.3f, -2.35f));
            behind.maxDistance = 9;
            var hips = Part("Hips", room, new Vector3(0, 0, 1.021f));
            chest = Part("Chest", hips, Vector3.up * .78f);
            head = Part("Head", chest, new Vector3(0, .59f, -.05f));
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "L" : "R";
                upper[i] = Part("UpperArm" + side, room, Vector3.zero);
                fore[i] = Part("ForeArm" + side, room, Vector3.zero);
                hand[i] = Part("Hand" + side, room, Vector3.zero);
            }
            // Same pivot and length as HandR, with the index finger out.
            point = Part("PointR", room, Vector3.zero);
            point.gameObject.SetActive(false);
            Text(room, Lang.T("CONFIRM", "VALIDER"), Layout.Deal, .058f, Ink);
            // Laid over CONFIRM once the floor's rounds are used up.
            closedSign = Part("Closed sign", room, Layout.Deal + Vector3.up * .004f);
            closedSign.localRotation = Quaternion.Euler(0, -4, 0);
            Part("Card", closedSign, Vector3.zero).localScale = new Vector3(3.3f, 1, .95f);
            Text(closedSign, Lang.T("CLOSED", "FERMÉ"), Vector3.up * .007f + Vector3.forward * .016f, .07f, new Color(.7f, .035f, .055f));
            Text(closedSign, Lang.T("no more rounds on this floor", "plus de manches à cet étage"), Vector3.up * .007f + Vector3.back * .036f, .026f, Ink);
            closedSign.gameObject.SetActive(v.Table.Left == 0);
            closed = v.Table.Left == 0;
            int n = v.Table.Seats.Length;
            counts = new int[n + 1];
            spots = new Vector3[n];
            turns = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                float a = Layout.Angle(i, n);
                spots[i] = Layout.Spot(a);
                turns[i] = Layout.Facing(a);
                var stool = Part("Stool", room, Layout.Seat(a));
                var cushion = stool.gameObject.AddComponent<BoxCollider>();
                cushion.center = new Vector3(0, .51f, 0);
                cushion.size = new Vector3(.35f, .13f, .35f);
                var plate = Part("Spot", room, spots[i]);
                // Local +Z points away from the player, with +X on the right when seated.
                plate.localRotation = turns[i];
                for (int j = 0; j < 3; j++)
                    Text(plate, (Lang.French ? new[] { "CARTE", "RESTER", "DOUBLER" } : new[] { "HIT", "STAND", "DOUBLE" })[j], new Vector3((j - 1) * .148f, .019f, -.168f), .036f, Ink);
            }
            for (int i = n; i < 4; i++)
            {
                float a = Layout.Angle(i, n);
                var spare = Part("Spot", room, Layout.Spot(a));
                spare.localRotation = Layout.Facing(a);
                Part("Stool", room, Layout.Seat(a) + new Vector3(.32f * Mathf.Sin(a), 0, -.34f * Mathf.Cos(a)));
            }
        }

        void Solid(Vector3 pos, Vector3 size)
        {
            var c = room.gameObject.AddComponent<BoxCollider>();
            c.center = pos;
            c.size = size;
        }
        static Light Lamp(Transform parent, Vector3 pos, float intensity, float range)
        {
            var light = Part("Lamp", parent, pos).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1, .68f, .39f);
            light.intensity = intensity;
            light.range = range;
            return light;
        }
        static AudioSource Audio(Transform parent, Vector3 pos)
        {
            var source = Part("Sound", parent, pos).gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1;
            source.maxDistance = 7;
            source.playOnAwake = false;
            if (AudioManager.instance && AudioManager.instance.SoundMasterGroup) source.outputAudioMixerGroup = AudioManager.instance.SoundMasterGroup; // follows the game's volume settings
            return source;
        }
        // The game's sliders start at 75%, which takes 3 dB off twice (effects, then master). This gives them back.
        const float Boost = 1.99f;

        /// <summary>Louder samples. Peaks above 0.7 are rounded off instead of clipped.</summary>
        static float[] Loud(float[] samples, float boost)
        {
            var louder = new float[samples.Length];
            for (int i = 0; i < louder.Length; i++)
            {
                float x = samples[i] * boost, size = System.Math.Abs(x);
                louder[i] = size <= .7f ? x : System.Math.Sign(x) * (.7f + .3f * (float)System.Math.Tanh((size - .7f) / .3f));
            }
            return louder;
        }

        static AudioClip Clip(int kind, float seconds)
        {
            const int hz = 22050;
            var samples = new float[(int)(hz * seconds)];
            var rng = new System.Random(162);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / hz, k = t % (.12f + kind * .04f);
                float noise = (float)rng.NextDouble() * 2 - 1;
                float r = k * (kind == 1 ? 15200 : 930) + Mathf.Sin(k * 30) * 2;
                if (kind == 3)
                {
                    // A low thump and growl from the dark behind the players.
                    float env = Mathf.Clamp01(t * 9) * Mathf.Exp(-t * 2.2f);
                    samples[i] = env * (.32f * Mathf.Sin(2 * Mathf.PI * (52 + 9 * Mathf.Sin(t * 23)) * t) + .16f * noise * Mathf.Sin(2 * Mathf.PI * 31 * t));
                    continue;
                }
                if (kind == 4)
                {
                    // Two innocent whistled notes, the second one sliding up.
                    bool second = t > seconds * .45f;
                    float local = second ? t - seconds * .45f : t;
                    float pitch = second ? 1180 + 520 * local : 1460;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(local / (seconds * (second ? .55f : .4f))));
                    samples[i] = env * (.2f * Mathf.Sin(2 * Mathf.PI * pitch * t + 3 * Mathf.Sin(t * 37)) + .02f * noise);
                    continue;
                }
                samples[i] = kind == 0 ? noise * Mathf.Sin(t / seconds * Mathf.PI) * .17f :
                    kind == 1 ? Mathf.Exp(-k * 34) * (.27f * Mathf.Sin(r) + .16f * Mathf.Sin(r * 1.63f) + noise * .09f) :
                    Mathf.Sin(k * 15.708f) * (.23f * Mathf.Sin(r) + .14f * Mathf.Sin(r * 2.03f) + noise * .09f) * (1 - t / seconds);
            }
            var clip = AudioClip.Create("CasinoHeist", samples.Length, 1, hz, false);
            clip.SetData(Loud(samples, Boost), 0);
            return clip;
        }
        TextMeshPro Text(Transform parent, string label, Vector3 pos, float size, Color color)
        {
            if (!font) return null;
            var go = new GameObject("Print", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var t = go.AddComponent<TextMeshPro>();
            t.font = font;
            t.fontSize = size * 10;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = FontStyles.Bold;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(1, .25f);
            t.color = color;
            t.text = label;
            return t;
        }
        static readonly Mesh[] suits = new Mesh[4];
        static readonly Material[] inks = new Material[4];
        // Clockwise outlines viewed from above. Every suit is independent of the installed font.
        static void Pip(Transform card, int suit, Color color)
        {
            if (!suits[suit])
            {
                int[][] outlines ={
                    new[]{0,39,31,6,34,-6,29,-16,18,-22,5,-16,13,-35,-13,-35,-5,-16,-18,-22,-29,-16,-34,-6,-31,6},
                    new[]{0,20,10,31,24,32,34,22,36,9,30,-5,0,-38,-30,-5,-36,9,-34,22,-24,32,-10,31},
                    new[]{0,39,29,0,0,-39,-29,0},
                    new[]{0,38,12,34,17,22,12,8,24,10,35,3,37,-10,29,-21,16,-22,5,-15,13,-35,-13,-35,-5,-15,-16,-22,-29,-21,-37,-10,-35,3,-24,10,-12,8,-17,22,-12,34}
                };
                var xy = outlines[suit];
                int n = xy.Length / 2;
                var vertices = new Vector3[n + 1];
                var triangles = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    vertices[i] = new Vector3(xy[i * 2], 0, xy[i * 2 + 1]) * .001f;
                    triangles.AddRange(new[] { n, i, (i + 1) % n });
                }
                suits[suit] = new Mesh { vertices = vertices, triangles = triangles.ToArray(), hideFlags = HideFlags.HideAndDontSave };
                suits[suit].RecalculateNormals();
                inks[suit] = new Material(card.GetComponent<Renderer>().sharedMaterial.shader) { color = color, hideFlags = HideFlags.HideAndDontSave };
            }
            var pip = Part("Suit", card, new Vector3(0, .005f, -.021f));
            pip.gameObject.AddComponent<MeshFilter>().sharedMesh = suits[suit];
            pip.gameObject.AddComponent<MeshRenderer>().sharedMaterial = inks[suit];
        }

        Transform Card(Transform parent, Vector3 pos, int c)
        {
            var tr = Part(c < 0 ? "Back" : "Card", parent, pos);
            if (c < 0) return tr;
            Color color = c / 13 == 1 || c / 13 == 2 ? new Color(.7f, .035f, .055f) : Ink;
            Text(tr, Blackjack.Ranks[c % 13], new Vector3(-.023f, .006f, .046f), .065f, color);
            Pip(tr, c / 13, color);
            return tr;
        }

        float vizAge;
        public void Sync(Visit v)
        {
            vizAge = (float)Math.Max(0, Net.Clock - v.PhaseStart);
            hatch.position = v.Hatch;
            hint.gameObject.SetActive(v.Hint != v.Hatch);
            if (v.Hint != v.Hatch)
            {
                hint.position = v.Hint + Vector3.up * .012f;
                hint.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(v.Hatch - v.Hint, Vector3.up));
            }
            if (v.Open && !opened) clink.PlayOneShot(chips);
            opened = v.Open;
            if (pushed != v.Pushed) { pushed = v.Pushed; if (!opened) clink.PlayOneShot(slide); }
            cover.localPosition = Vector3.MoveTowards(cover.localPosition, new Vector3(pushed ? -1.045f : -.48f, pushed ? .025f : .055f, .03f), Time.deltaTime * 2.5f);
            lid.localRotation = Quaternion.RotateTowards(lid.localRotation, Quaternion.Euler(opened ? 110 : 0, 0, 0), Time.deltaTime * 154);
            under.intensity = Mathf.MoveTowards(under.intensity, opened ? 1.8f : 0, Time.deltaTime * 3);
            if (v.Table.Revision != revision) Rebuild(v.Table);
            Animate();
        }

        bool closed;
        void Rebuild(View s)
        {
            closed = s.Left == 0;
            closedSign.gameObject.SetActive(closed);
            if (live) Object.Destroy(live.gameObject);
            live = Part("Hands", room, Vector3.zero);
            piles.Clear();
            if (s.Phase == Phase.Results && phase != Phase.Results)
            {
                sweep = Time.time - vizAge;
                var net = s.History[0].TeamNet;
                shock = s.Seats.Any(h => h.Natural);
                gloat = net < 0;
                sulk = net > 0 || Blackjack.Score(s.Dealer) > 21;
                if (vizAge < 1) { sound.PlayOneShot(chips); if (gloat) sound.PlayOneShot(laugh); }
            }
            int lost = s.Seats.Count(h => h.Score > 21);
            if (lost > busts) { snicker = Time.time; sound.PlayOneShot(laugh); }
            busts = lost;
            if (s.Diverted && !diverted)
            {
                divertAt = Time.time - vizAge;
                whistled = vizAge > DivertTime * .8f;
                if (vizAge < 1) { behind.PlayOneShot(growl, .9f); if (s.Tell) sound.PlayOneShot(slide, .3f); }
            }
            diverted = s.Diverted;
            // The sleeve corner and the bent card only exist when he really swapped.
            marked = s.Tell;
            if (s.Verdict != verdict)
            {
                verdict = s.Verdict;
                if (verdict != 0) { judgedAt = Time.time; sound.PlayOneShot(verdict == 1 ? slide : laugh); }
            }
            for (int i = 0; i <= spots.Length; i++)
            {
                bool dealer = i == spots.Length;
                var pivot = Part("Place", live, dealer ? new Vector3(0, .841f, .283f) : spots[i]);
                if (!dealer)
                {
                    pivot.localRotation = turns[i];
                    var h = s.Seats[i];
                    if (s.CanBet && (s.Phase == Phase.Results || !h.Confirmed))
                        for (int j = 0; j < 5; j++)
                        {
                            var chip = Part("Chip" + j, pivot, Layout.Chip(j, spots.Length, s.ShowingFinal));
                            chip.localScale = Vector3.one * Layout.ChipScale(spots.Length);
                            Text(chip, j == 4 ? Lang.T("ALL", "TAPIS") : Blackjack.Chips[j] + "K", Vector3.up * .023f, .042f, j == 3 ? Color.white : Ink);
                        }
                    if (h.Bet > 0)
                    {
                        var pile = Part("Stake", pivot, Vector3.up * .006f);
                        int idx = h.AllIn ? 4 : Array.IndexOf(Blackjack.Chips, h.Doubled ? h.Bet / 2 : h.Bet);
                        for (int k = 0; k < (h.Doubled ? 6 : 3); k++)
                            Part("Chip" + idx, pile, Vector3.up * .02f * k).localRotation = Quaternion.Euler(0, k * 17, 0);
                        if (h.Paid == 0) piles.Add(pile);
                    }
                }
                var cards = dealer ? s.Dealer : s.Seats[i].Cards;
                for (int j = 0; j < cards.Count; j++)
                {
                    float span = dealer || spots.Length < 6 ? .365f : .284f;
                    float space = Mathf.Min(.123f, span / Mathf.Max(1, cards.Count - 1));
                    var offset = new Vector3((j - (cards.Count - 1) * .5f) * space, .008f + j * .011f, dealer ? 0 : .222f);
                    var card = Card(pivot, offset, cards[j]);
                    if (dealer && j == 0 && s.Tell)
                    {
                        var corner = Part("Card", card, new Vector3(.042f, .012f, .064f));
                        corner.localScale = new Vector3(.24f, .75f, .2f);
                        corner.localRotation = Quaternion.Euler(-28, 0, 0);
                    }
                    bool flip = dealer && j == 1 && phase == Phase.Reveal && s.Phase == Phase.Dealer;
                    if ((j >= counts[i] || flip) && revision >= 0)
                    {
                        flipping = flip;
                        lastDeal = Time.time;
                        flying = card;
                        target = room.InverseTransformPoint(card.position);
                        endRot = card.rotation;
                        sound.PlayOneShot(slide);
                    }
                }
                counts[i] = cards.Count;
            }
            revision = s.Revision;
            phase = s.Phase;
        }

        void Animate()
        {
            float t = Time.time;
            float u = Mathf.Clamp01((t - lastDeal) / .38f);
            float pick = Mathf.Sin(Mathf.PI * u);
            float sw = Mathf.Clamp01((t - sweep) / 1.07f);
            float chuckle = (1 - Mathf.Clamp01(t - snicker)) * Mathf.Sin(34 * t);
            // Diversion: point behind the players with a bent arm, the other hand on the hole card,
            // then whistle and look innocent. A bluff is the same show without the card.
            float d = Mathf.Clamp01((t - divertAt) / DivertTime);
            bool showing = t - divertAt < DivertTime;
            float look = showing ? Mathf.SmoothStep(0, 1, d / .15f) * (1 - Mathf.SmoothStep(0, 1, (d - .68f) / .17f)) : 0;
            float onCard = showing ? Mathf.SmoothStep(0, 1, (d - .08f) / .17f) * (1 - Mathf.SmoothStep(0, 1, (d - .62f) / .18f)) : 0;
            float innocent = showing ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((d - .74f) / .26f)) : 0;
            if (showing && !whistled && d > .74f) { whistled = true; sound.PlayOneShot(whistle, .55f); }
            if (bubble) bubble.gameObject.SetActive(showing && d > .06f && d < .72f);
            float clock = (float)(Net.Clock % 120);
            marquee.intensity = 1.25f + .1f * Mathf.Sin(3 * clock) - (clock % 9 < .13f ? .85f : 0);
            if (closed) marquee.intensity *= .3f;
            if (t - divertAt < .6f && Mathf.Sin(t * 71) > .2f) marquee.intensity *= .2f;
            float idle = clock % 8;
            float tap = Mathf.Abs(Mathf.Sin(idle * 13)) * Mathf.Clamp01(2 - idle);
            float chain = Mathf.Sin(Mathf.PI * Mathf.Clamp01((idle - 3) / 1.7f));
            float age = t - sweep;
            float reaction = Mathf.Sin(Mathf.PI * Mathf.Clamp01((age - 1) / 2.3f));
            float rub = gloat ? reaction : 0;
            float pout = sulk ? reaction : 0;
            float surprise = shock ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / 1.1f)) : 0;
            // After an accusation: caught sulks, clean gloats.
            float judged = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - judgedAt) / 2.3f));
            if (verdict == 1) pout = Mathf.Max(pout, judged);
            if (verdict == 2) rub = Mathf.Max(rub, judged);
            trick.gameObject.SetActive(marked && showing && d > .28f && d < .66f);
            sleeve.gameObject.SetActive(marked && t - divertAt > DivertTime * .5f);
            // The hand drives the chip. Release on the felt before the first
            // sweep frame and return to the same point before sliding again.
            bool holding = sw >= 1 && rub <= 0 && pout <= 0 && surprise <= 0 && look <= 0 && onCard <= 0;
            if (holding) chipSlide = Mathf.MoveTowards(chipSlide, .065f * Mathf.Sin(clock * 4), .34f * Time.deltaTime);
            var gripWrist = new Vector3(-.432f + chipSlide, .956f, .504f);
            if (!holding)
            {
                if (token.parent != room) token.SetParent(room, false);
                token.localPosition = gripWrist + new Vector3(Grip.x, -Grip.z, Grip.y);
                token.localRotation = Quaternion.identity;
            }
            float breathe = .011f * Mathf.Sin(2.8f * t) + .045f * rub * Mathf.Sin(18 * t) - .093f * pout + .12f * surprise;
            chest.localPosition = new Vector3(0, .78f + breathe + chuckle * .032f, -pick * .077f);
            head.localRotation = Quaternion.Euler(4 * Mathf.Sin(t * 1.55f) + chuckle * 12 - 24 * pout + 18 * surprise + 9 * rub + 14 * look + 16 * innocent,
                22 * look - 9 * innocent + 4 * Mathf.Sin(t), 0);
            Vector3 deal = Vector3.Lerp(Shoe, target, Mathf.SmoothStep(0, 1, u)) + Vector3.up * (pick * .11f);
            if (flying)
            {
                flying.position = room.TransformPoint(flipping ? target + Vector3.up * (pick * .095f) : deal);
                flying.rotation = endRot * Quaternion.Euler(0, 0, flipping ? (1 - u) * 180 : 0);
            }
            if (phase == Phase.Results)
                foreach (var pile in piles)
                {
                    pile.position = room.TransformPoint(Vector3.Lerp(pile.parent.localPosition + Vector3.up * .006f, new Vector3(-.72f, .96f, .4f), sw));
                    pile.gameObject.SetActive(sw < 1);
                }
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                // The rig bones are children of the room. Keep both segment endpoints in its space.
                var shoulder = room.InverseTransformPoint(chest.TransformPoint(new Vector3(.402f * side, .494f, 0)));
                var elbow = new Vector3(.55f * side, .985f + breathe, .885f);
                var wrist = new Vector3(.384f * side, .96f + breathe, .496f);
                var resting = wrist + new Vector3(-.08f * side, -.072f, -.26f);
                if (i == 0)
                {
                    wrist = gripWrist;
                    resting = wrist + Vector3.back * .30f;
                }
                var tip = resting;
                float reach = 0;
                if (i == 1 && u < 1)
                {
                    reach = Mathf.Min(1, Mathf.Min(u * 6, (1 - u) * 7));
                    tip = Vector3.Lerp(tip, (flipping ? target : deal) + Vector3.up * .036f, reach);
                }
                if (i == 0 && sw < 1)
                {
                    reach = Mathf.Sin(sw * Mathf.PI);
                    tip = Vector3.Lerp(tip, new Vector3(.88f - 1.83f * sw, .93f, -.9f + sw), reach);
                }
                wrist = Vector3.Lerp(wrist, tip + (shoulder - tip).normalized * .27f + Vector3.up * .063f, reach);
                elbow = Vector3.Lerp(elbow, (shoulder + wrist) * .5f + new Vector3(.145f * side, .045f, 0), reach);
                if (u >= 1 && sw >= 1)
                {
                    if (i == 1)
                    {
                        tip.y += tap * .055f;
                        tip = Vector3.Lerp(tip, new Vector3(.14f, .925f, .67f), chain * (1 - look));
                        wrist = Vector3.Lerp(wrist, new Vector3(.365f, 1.08f, .52f), chain * (1 - look));
                    }
                    float scrub = .065f * side * Mathf.Sin(19 * t);
                    wrist = Vector3.Lerp(wrist, new Vector3(.081f * side, 1.1f + scrub, .51f), rub);
                    tip = Vector3.Lerp(tip, new Vector3(.026f * side, 1.16f + scrub, .24f), rub);
                    wrist = Vector3.Lerp(wrist, new Vector3(.16f * side, 1.115f, .51f), pout);
                    tip = Vector3.Lerp(tip, new Vector3(.1f * side, 1.337f, .41f), pout);
                }
                if (i == 1 && look > 0)
                {
                    elbow = Vector3.Lerp(elbow, PointElbow, look);
                    wrist = Vector3.Lerp(wrist, PointWrist, look);
                    tip = Vector3.Lerp(tip, PointTip, look);
                }
                if (i == 0 && onCard > 0)
                {
                    var card = HoleCard + Vector3.up * .036f;
                    var reachWrist = card + (shoulder - card).normalized * .27f + Vector3.up * .063f;
                    tip = Vector3.Lerp(tip, card, onCard);
                    wrist = Vector3.Lerp(wrist, reachWrist, onCard);
                    elbow = Vector3.Lerp(elbow, (shoulder + reachWrist) * .5f + new Vector3(-.145f, .045f, 0), onCard);
                }
                wrist = Vector3.Lerp(wrist, new Vector3(.53f * side, 1.57f, .65f), surprise);
                tip = Vector3.Lerp(tip, new Vector3(.61f * side, 1.83f, .54f), surprise);
                // Keep all post-blend segments on the inside of the rack.
                // Its nearest edge is X=-.83. Allow for sleeve radius and end caps.
                elbow.x = Mathf.Clamp(elbow.x, i == 0 ? -.60f : 0f, i == 0 ? 0f : .8f);
                wrist.x = Mathf.Clamp(wrist.x, i == 0 ? -.60f : -.66f, i == 0 ? .55f : 1f);
                // Across the front of the rack, allow the dealing hand to reach
                // the far-left seat. The whole hand must clear the front plane.
                bool inFront = i == 1 && Mathf.Max(wrist.z, tip.z) <= .075f && Mathf.Abs(wrist.z - tip.z) <= .55f;
                float limit = inFront ? wrist.x - .55f : Mathf.Max(-.60f, wrist.x - .55f);
                tip.x = Mathf.Clamp(tip.x, limit, wrist.x + .55f);
                Segment(upper[i], shoulder, elbow, .43f);
                Segment(fore[i], elbow, wrist, .43f);
                bool pointing = i == 1 && look > .3f;
                if (i == 1) { point.gameObject.SetActive(pointing); hand[1].gameObject.SetActive(!pointing); }
                Segment(pointing ? point : hand[i], wrist, tip, .30f);
                if (i == 0)
                {
                    // The swapped card slides out of the left cuff onto the hole card.
                    var cuff = wrist + (elbow - wrist).normalized * .05f;
                    if (trick.gameObject.activeSelf)
                    {
                        float k = Mathf.Clamp01((d - .28f) / .38f);
                        var to = HoleCard + Vector3.up * .014f;
                        trick.localPosition = Vector3.Lerp(cuff + Vector3.down * .02f, to, k);
                        var flat = Vector3.ProjectOnPlane(to - cuff, Vector3.up);
                        trick.localRotation = (flat.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(flat) : Quaternion.identity) * Quaternion.Euler(-24 * (1 - k), 0, 0);
                    }
                    if (sleeve.gameObject.activeSelf)
                    {
                        sleeve.localPosition = cuff + Vector3.up * .03f;
                        sleeve.localRotation = Quaternion.LookRotation(wrist - elbow) * Quaternion.Euler(-12, 0, 0);
                    }
                }
                if (i == 0 && holding && token.parent != hand[0])
                {
                    token.SetParent(hand[0], false);
                    token.localPosition = Grip;
                    token.localRotation = Quaternion.Euler(-90, 0, 0);
                }
            }
        }
        static void Segment(Transform bone, Vector3 a, Vector3 b, float length)
        {
            bone.localPosition = a;
            bone.localRotation = Quaternion.FromToRotation(Vector3.down, b - a);
            bone.localScale = new Vector3(1, (b - a).magnitude / length, 1);
        }
        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
            Object.Destroy(neon); Object.Destroy(slide);
            Object.Destroy(chips);
            Object.Destroy(laugh);
            Object.Destroy(growl);
            Object.Destroy(whistle);
        }
    }
}
