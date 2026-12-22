using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Celestial
{
    public enum BoardCue { Selection, Blocked, Release, Transform, Complete }

    /// <summary>Displays a logical board as a single procedural UI mesh and animates committed move traces.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BoardGraphic : MaskableGraphic, IPointerClickHandler
    {
        private sealed class VisualArrow
        {
            public ArrowData Data;
            public bool Locked;
            public bool Key;
        }

        private sealed class Flight
        {
            public int Id;
            public readonly List<Vector2> Path = new();
            public readonly HashSet<int> Jumps = new();
            public int BodyLength;
            public float ExitIndex;
            public Vector2 Direction;
            public Vector2 InitialDirection;
            public Anim Owner;
        }

        /// <summary>One committed move. Several can play at once so the player never waits to tap the next arrow.</summary>
        private sealed class Anim
        {
            public readonly List<Flight> Flights = new(2);
            public float Elapsed, Duration, TransformProgress;
            public int NextCue;
            public Action Complete;
        }

        private struct VisualTile
        {
            public TileData Data;
            public Cell Cell;
        }

        private readonly List<VisualArrow> arrows = new();
        private readonly List<VisualTile> tiles = new();
        private readonly List<Anim> anims = new();
        private readonly List<Vector2> revealed = new();
        private readonly List<Vector2> path = new();
        private readonly List<Vector2> rounded = new();
        private readonly Color[] defaultPalette =
        {
            new(.77f, .71f, .96f), new(.69f, .86f, .92f),
            new(.74f, .91f, .85f), new(.95f, .78f, .73f),
            new(.92f, .83f, .66f), new(.77f, .82f, .98f)
        };

        private Color[] palette;
        private BoardState board;
        private MoveResult move;
        private int blockedId;
        private Action afterBlocked;
        public bool IsRecoiling => blockedDuration > 0;
        private readonly HashSet<int> hints = new();
        private int width, height;
        // The "blocked" shake is independent of flights, so it never stops the player from tapping other arrows.
        private float blockedElapsed, blockedDuration, hintTime;
        // Every arrow flies at the same speed (cells/second) regardless of how far it has to go.
        [Header("Arrow appearance")]
        [SerializeField,Range(.08f,.23f)] float strokeWidth=.15f;
        [SerializeField,Range(0,2)] float gridPadding=.8f;
        [Header("Arrow animation")]
        [SerializeField,Min(1)] float flightSpeed=22;
        [SerializeField,Min(.01f)] float flightRamp=.1f;
        [SerializeField,Min(0)] float flightLead=.05f;
        [SerializeField,Range(.05f,.45f)] float collapseTime=.3f;
        [SerializeField,Min(.5f)] float starTime=.8f;

        /// <summary>Seconds (after the lead-in) for a head to cover <paramref name="cells"/> with a short ease-in then constant speed.</summary>
        private float TravelTime(float cells)
        {
            float rampCells = flightSpeed * flightRamp * .5f;
            return cells < rampCells ? Mathf.Sqrt(2 * flightRamp * cells / flightSpeed) : flightRamp * .5f + cells / flightSpeed;
        }

        private float TravelCells(float t)
        {
            if (t <= 0) return 0;
            return t < flightRamp ? flightSpeed * t * t / (2 * flightRamp) : flightSpeed * (t - flightRamp * .5f);
        }
        private float spacing;
        private Vector2 origin;

        public bool InputEnabled { get; set; } = true;
        public bool Paused { get; set; }
        public bool ReducedMotion { get; set; }
        public float AnimationIntensity { get; set; } = 1;
        /// <summary>True while any arrow is still flying or the blocked shake plays.</summary>
        public bool IsAnimating => anims.Count > 0 || blockedDuration > 0;
        public event Action<int> MoveRequested;
        public event Action<BoardCue> Cue;

#if UNITY_EDITOR
        [SerializeField] TextAsset scenePreview;
        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Application.isPlaying && scenePreview)
            {
                var stage=GetComponentInParent<CelestialStage>();
                if (stage && stage.skyBook) SetPalette(stage.skyBook.themes[0].arrows);
                SetBoard(new BoardState(JsonUtility.FromJson<LevelData>(scenePreview.text)));
            }
        }
#endif

        public void SetPalette(Color[] colors)
        {
            palette = colors != null && colors.Length > 0 ? (Color[])colors.Clone() : null;
            SetVerticesDirty();
        }

        public void SetBoard(BoardState state)
        {
            anims.Clear();
            blockedDuration = 0;
            afterBlocked = null;
            move = null;
            blockedId = 0;
            ClearHint();
            Rebuild(state);
        }

        private bool IsFlying(int id)
        {
            foreach (var anim in anims) foreach (var flight in anim.Flights) if (flight.Id == id) return true;
            return false;
        }

        /// <summary>Rebuilds the static visuals from the live board while keeping arrows that are still mid-flight.</summary>
        private void Rebuild(BoardState state)
        {
            board = state;
            arrows.Clear();
            tiles.Clear();
            revealed.Clear();
            if (state != null)
            {
                width = state.Level.width;
                height = state.Level.height;
                foreach (var arrow in state.Level.arrows)
                    if (state.IsActive(arrow.id) || IsFlying(arrow.id))
                    {
                        var visual = new VisualArrow { Data = arrow, Locked = arrow.keyId > 0 && state.IsActive(arrow.keyId) };
                        foreach (var candidate in state.Level.arrows)
                            if (candidate.keyId == arrow.id && state.IsActive(candidate.id)) { visual.Key = true; break; }
                        foreach (var tile in state.Level.tiles)
                            if (tile.type==TileType.Fragile && tile.triggerId==arrow.id) { visual.Key=true; break; }
                        arrows.Add(visual);
                    }
                // Keep the chain at its pre-move progress until the flying arrows have dissolved.
                foreach (int id in state.Level.constellationChain)
                {
                    if (state.IsActive(id) || IsFlying(id)) break;
                    foreach (var item in state.Level.arrows)
                        if (item.id == id) { revealed.Add(Point(item.cells[0])); break; }
                }
                foreach (var tile in state.Level.tiles)
                    if (state.IsTileActive(tile))
                        tiles.Add(new VisualTile { Data = tile, Cell = state.GetTileCell(tile) });
            }
            else width = height = 0;
            SetVerticesDirty();
        }

        /// <summary>Arrows currently glowing as hints that have not been released yet.</summary>
        public List<int> GlowingHints()
        {
            var list = new List<int>();
            foreach (int id in hints) if (board != null && board.IsActive(id) && !IsFlying(id)) list.Add(id);
            return list;
        }

        public void ShowHint(int arrowId)
        {
            if (arrowId == 0) return;
            if (hints.Count == 0) hintTime = 0;
            hints.Add(arrowId);
            SetVerticesDirty();
        }

        public void ClearHint()
        {
            hints.Clear();
            SetVerticesDirty();
        }

        public void PlayMove(MoveResult result, BoardState after, Action complete)
        {
            // Only the hint that was just used goes away; any other glowing arrow stays lit.
            foreach (var route in result.Routes) hints.Remove(route.ArrowId);
            var anim = new Anim { Complete = complete };
            float maxArrive = 0;
            foreach (var route in result.Routes)
            {
                var arrow = FindArrow(route.ArrowId);
                if (arrow == null || IsFlying(route.ArrowId)) continue;
                var flight = new Flight { Owner = anim };
                flight.Id = route.ArrowId;
                flight.BodyLength = arrow.Data.cells.Count - 1;
                foreach (var cell in arrow.Data.cells) flight.Path.Add(Point(cell));
                flight.ExitIndex = -1;
                for (int i = 1; i < route.HeadPath.Count; i++)
                {
                    if (route.PortalSteps.Contains(i)) flight.Jumps.Add(flight.Path.Count);
                    if (flight.ExitIndex < 0 && !board.Level.Contains(route.HeadPath[i]))
                        flight.ExitIndex = flight.Path.Count - 1; // last cell inside the board, so the star forms on screen
                    flight.Path.Add(Point(route.HeadPath[i]));
                }
                flight.InitialDirection = flight.Direction = DirectionVector(arrow.Data.direction);
                if (flight.Path.Count > 1)
                {
                    Vector2 delta = flight.Path[^1] - flight.Path[^2];
                    if (delta.sqrMagnitude > .1f) flight.Direction = delta.normalized;
                }
                anim.Flights.Add(flight);
                float exitCell = flight.ExitIndex >= 0 ? flight.ExitIndex : flight.Path.Count - 1;
                maxArrive = Mathf.Max(maxArrive, TravelTime(Mathf.Max(0, exitCell - flight.BodyLength)));
            }
            float total = flightLead + maxArrive + starTime;
            anim.Duration = ReducedMotion ? .16f : total;
            anim.TransformProgress = (flightLead + maxArrive) / total;
            anims.Add(anim);
            Cue?.Invoke(BoardCue.Selection);
            SetVerticesDirty();
        }

        public void PlayBlocked(int id, MoveResult result, Action complete)
        {
            if (blockedDuration > 0) return;
            afterBlocked = complete;
            blockedId = id;
            move = result;
            blockedElapsed = 0;
            blockedDuration = ReducedMotion ? .18f : .36f;
            Cue?.Invoke(BoardCue.Selection);
            Cue?.Invoke(BoardCue.Blocked);
            SetVerticesDirty();
        }

        private void Update()
        {
            if (Paused) return;
            if (hints.Count > 0 && !ReducedMotion)
            {
                hintTime += Time.unscaledDeltaTime;
                SetVerticesDirty();
            }
            if (!IsAnimating) return;
            float dt = Time.unscaledDeltaTime;
            if (blockedDuration > 0)
            {
                blockedElapsed += dt;
                if (blockedElapsed >= blockedDuration)
                {
                    blockedDuration = 0;
                    blockedId = 0;
                    move = null;
                    var done = afterBlocked;
                    afterBlocked = null;
                    done?.Invoke();
                }
            }
            for (int i = anims.Count - 1; i >= 0; i--)
            {
                var anim = anims[i];
                anim.Elapsed += dt;
                float progress = anim.Elapsed / anim.Duration;
                if (anim.NextCue == 0 && progress >= .12f) { anim.NextCue++; Cue?.Invoke(BoardCue.Release); }
                if (anim.NextCue == 1 && progress >= anim.TransformProgress) { anim.NextCue++; Cue?.Invoke(BoardCue.Transform); }
                if (progress < 1) continue;
                anims.RemoveAt(i);
                Rebuild(board);
                Cue?.Invoke(BoardCue.Complete);
                anim.Complete?.Invoke();
            }
            SetVerticesDirty();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !InputEnabled || Paused) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position,
                    eventData.pressEventCamera, out var local))
            {
                int id = HitTest(local);
                if (id != 0) MoveRequested?.Invoke(id);
            }
        }

        public int HitTest(Vector2 local)
        {
            if (width == 0) return 0;
            CalculateLayout();
            Vector2 cell = (local - origin) / spacing;
            float best = .46f * .46f;
            int id = 0;
            foreach (var arrow in arrows)
            {
                if (IsFlying(arrow.Data.id)) continue; // arrows already released can't be tapped again
                var cells = arrow.Data.cells;
                for (int i = 0; i < cells.Count; i++)
                {
                    Vector2 start = Point(cells[i]);
                    Vector2 end = i + 1 < cells.Count ? Point(cells[i + 1]) : start;
                    Vector2 segment = end - start;
                    float along = segment.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(cell - start, segment) / segment.sqrMagnitude) : 0;
                    float distance = (cell - start - segment * along).sqrMagnitude;
                    if (distance < best) { best = distance; id = arrow.Data.id; }
                }
            }
            return id;
        }

        public Vector2 CellToLocal(Cell cell)
        {
            CalculateLayout();
            return Local(Point(cell));
        }

        private void CalculateLayout()
        {
            var rect = rectTransform.rect;
            spacing = Mathf.Max(1, Mathf.Min(rect.width / (width + gridPadding), rect.height / (height + gridPadding)));
            origin = rect.center - new Vector2(width - 1, height - 1) * (spacing * .5f);
        }

        private static Vector2 Point(Cell cell) => new(cell.x, cell.y);
        private Vector2 Local(Vector2 point) => origin + point * spacing;
        private static Vector2 DirectionVector(Direction direction) => direction switch
        {
            Direction.Up => Vector2.up, Direction.Right => Vector2.right,
            Direction.Down => Vector2.down, _ => Vector2.left
        };

        private VisualArrow FindArrow(int id)
        {
            foreach (var arrow in arrows) if (arrow.Data.id == id) return arrow;
            return null;
        }

        private Flight FindFlight(int id)
        {
            foreach (var anim in anims)
                foreach (var flight in anim.Flights) if (flight.Id == id) return flight;
            return null;
        }

        private Color ArrowColor(VisualArrow arrow)
        {
            var colors = palette ?? defaultPalette;
            return colors[Mathf.Abs(arrow.Data.colorIndex % colors.Length)];
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (width <= 0 || height <= 0) return;
            CalculateLayout();
            for (int i = 0; i < revealed.Count; i++)
            {
                var gold = new Color(.96f,.86f,.68f);
                if (i>0) Segment(vh,revealed[i-1],revealed[i],.021f,Alpha(gold,.34f));
                Star(vh,revealed[i],.16f,gold);
            }
            foreach (var tile in tiles) DrawTile(vh, tile);
            float blockedProgress = blockedDuration > 0 ? Mathf.Clamp01(blockedElapsed / blockedDuration) : 0;
            foreach (var arrow in arrows)
            {
                var c = ArrowColor(arrow);
                var flight = FindFlight(arrow.Data.id);
                if (flight != null)
                {
                    DrawFlight(vh, flight, c, Mathf.Clamp01(flight.Owner.Elapsed / flight.Owner.Duration), flight.Owner.Duration);
                    continue;
                }
                bool hinted = hints.Contains(arrow.Data.id);
                bool highlighted = arrow.Data.id == blockedId ||
                    (blockedId != 0 && move != null && move.BlockerId == arrow.Data.id);
                Vector2 offset = Vector2.zero;
                if (arrow.Data.id == blockedId && !ReducedMotion)
                    offset = DirectionVector(arrow.Data.direction) * (.13f * Mathf.Sin(blockedProgress * Mathf.PI * 2) * (1 - blockedProgress));
                path.Clear();
                foreach (var cell in arrow.Data.cells) path.Add(Point(cell) + offset);
                if (highlighted)
                {
                    var glow = Alpha(c, ReducedMotion ? .25f : .18f + .08f * Mathf.Sin(hintTime * 4));
                    DrawPath(vh, path, .31f, glow);
                }
                Vector2 head = path[^1];
                if (hinted) DrawHintGlow(vh, path, head, c);
                DrawPath(vh, path, strokeWidth, hinted ? Color.Lerp(c, Color.white, .35f) : c);
                Head(vh, head, DirectionVector(arrow.Data.direction), hinted ? Color.Lerp(c, Color.white, .35f) : c);
                if (arrow.Locked) Lock(vh, path[0], c);
                if (arrow.Key) Key(vh, path[0], c);
                if (arrow.Data.twinId > 0) Twin(vh, path[0], Mathf.Min(arrow.Data.id, arrow.Data.twinId), c);
                int chainIndex = board.Level.constellationChain.IndexOf(arrow.Data.id);
                if (chainIndex >= 0)
                {
                    Star(vh, path[0] + new Vector2(.26f, .26f), .12f, c);
                    for (int j = 0; j <= chainIndex && j < 6; j++)
                        Disc(vh, path[0] + new Vector2(.17f + j * .07f, .06f), .025f, c, 6);
                }
            }
            if (blockedId != 0 && move?.BlockedAt is Cell cellAt)
                Ring(vh, Point(cellAt), .36f, .04f, new Color(1, .82f, .64f, .65f * (1 - blockedProgress)), 20);
        }

        // A hinted arrow gets a slim, soft aura hugging its body and a small breathing ring at its head.
        private void DrawHintGlow(VertexHelper vh, List<Vector2> body, Vector2 head, Color c)
        {
            float pulse = ReducedMotion ? .75f : .5f + .5f * Mathf.Sin(hintTime * 3f);
            Color bright = Color.Lerp(c, Color.white, .6f);
            DrawPath(vh, body, .34f, Alpha(bright, .07f + .06f * pulse));
            DrawPath(vh, body, .24f, Alpha(bright, .16f + .14f * pulse));
            Ring(vh, head, .27f + .03f * pulse, .028f, Alpha(bright, .45f + .3f * pulse), 28);
        }

        private void DrawFlight(VertexHelper vh, Flight flight, Color color, float progress, float duration)
        {
            if (ReducedMotion)
            {
                path.Clear();
                for (int i = 0; i <= flight.BodyLength; i++) path.Add(flight.Path[i]);
                color = Alpha(color, 1 - progress);
                DrawPath(vh, path, strokeWidth, color);
                Head(vh, path[^1], flight.InitialDirection, color);
                return;
            }
            // Time-based motion: short ease-in, then the same constant speed for every arrow.
            float seconds = progress * duration;
            float last = flight.Path.Count - 1;
            float exit = flight.ExitIndex >= 0 ? flight.ExitIndex : last;
            float travelled = TravelCells(seconds - flightLead);
            float headIndex = Mathf.Min(exit, flight.BodyLength + travelled);
            float tailIndex = Mathf.Max(0, headIndex - flight.BodyLength);
            // Seconds since this arrow's head reached the board edge (negative while still travelling).
            float since = seconds - flightLead - TravelTime(Mathf.Max(0, exit - flight.BodyLength));
            // Fade the wake along the original path. Never bridge a portal discontinuity.
            if (travelled > 0 && since < .12f && AnimationIntensity > 0)
            {
                float wake = Mathf.Min(1.15f,tailIndex);
                for (int j=0;j<8;j++)
                {
                    float t = j/8f;
                    float p = tailIndex-wake*t;
                    float q = tailIndex-wake*(t+.125f);
                    if (flight.Jumps.Contains(Mathf.CeilToInt(p))) continue;
                    float fadeOut = 1-Mathf.InverseLerp(-.05f,.12f,since);
                    Segment(vh,Sample(flight,q),Sample(flight,p),.105f*(1-t),
                        Alpha(color,.35f*(1-t)*fadeOut*AnimationIntensity));
                }
            }
            Vector2 head = Sample(flight, headIndex);
            Vector2 direction = flight.Direction;
            if (since < 0)
            {
                if (headIndex < last)
                {
                    int next = Mathf.Min((int)headIndex + 1, (int)last);
                    if (!flight.Jumps.Contains(next))
                    {
                        var delta = flight.Path[next] - flight.Path[next - 1];
                        if (delta.sqrMagnitude > .1f) direction = delta.normalized;
                    }
                }
                path.Clear();
                path.Add(Sample(flight, tailIndex));
                for (int i = Mathf.FloorToInt(tailIndex) + 1; i <= Mathf.FloorToInt(headIndex); i++)
                {
                    if (flight.Jumps.Contains(i))
                    {
                        DrawPath(vh, path, strokeWidth, color);
                        path.Clear();
                    }
                    path.Add(flight.Path[i]);
                }
                path.Add(head);
                DrawPath(vh, path, .27f, Alpha(color, .15f * AnimationIntensity));
                DrawPath(vh, path, strokeWidth, Color.Lerp(color, Color.white, .18f));
                Head(vh, head, direction, color);
                return;
            }

            // Collapse the visible body into a star at the board perimeter.
            float transform = Mathf.SmoothStep(0, 1, Mathf.Clamp01(since / collapseTime));
            Vector2 exitPoint = Sample(flight, exit);
            // The head leaves the edge at full speed, then brakes hard and the star only drifts gently while it fades.
            float StarDistance(float s)
            {
                if (s <= 0) return 0;
                const float brake = .025f;
                return flightSpeed * brake * (1 - Mathf.Exp(-s / brake)) + .25f * Mathf.Clamp01(s / starTime);
            }
            Vector2 starOrigin = exitPoint + direction * StarDistance(since);
            if (transform < 1)
            {
                float tail = Mathf.Lerp(Mathf.Max(0, exit - flight.BodyLength), exit, transform);
                path.Clear();
                path.Add(Sample(flight, tail));
                for (int i = Mathf.FloorToInt(tail) + 1; i <= Mathf.FloorToInt(exit); i++)
                {
                    if (flight.Jumps.Contains(i))
                    {
                        DrawPath(vh, path, strokeWidth * (1 - transform), Alpha(color, 1 - transform));
                        path.Clear();
                    }
                    path.Add(flight.Path[i]);
                }
                path.Add(starOrigin);
                DrawPath(vh, path, strokeWidth * (1 - transform), Alpha(color, 1 - transform));
                Head(vh, starOrigin, direction, Alpha(color, 1 - transform));
            }
            float fly = Mathf.Clamp01((since - collapseTime) / (starTime - collapseTime));
            Vector2 normal = new(-direction.y, direction.x);
            // starOrigin already carries the cruise motion; the star simply continues at the same speed.
            Vector2 position = starOrigin + normal * (.48f * fly * fly);
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((fly - .55f) / .45f));
            float radius = Mathf.Lerp(.08f, .24f, transform) * Mathf.Lerp(1, .3f, fly);
            Disc(vh, position, radius * 1.8f, Alpha(color, fade * .16f * AnimationIntensity), 12);
            Star(vh, position, radius, Alpha(Color.Lerp(color, Color.white, .45f), fade));
            // Pooled geometry: particles are regenerated in the same vertex buffer without GameObjects.
            for (int i = 1; i <= 6; i++)
            {
                float lag = fly - i * .065f;
                if (lag < 0) continue;
                Vector2 p = exitPoint + direction * StarDistance(since - i * .022f) + normal * (.48f * lag * lag + Mathf.Sin(i * 5.2f) * .09f);
                Disc(vh, p, .032f * (1f - i / 9f), Alpha(color, fade * (1 - i / 7f) * AnimationIntensity), 8);
            }
        }

        private static Vector2 Sample(Flight flight, float index)
        {
            int a = Mathf.Clamp(Mathf.FloorToInt(index), 0, flight.Path.Count - 1);
            int b = Mathf.Min(a + 1, flight.Path.Count - 1);
            return flight.Jumps.Contains(b) ? flight.Path[a] : Vector2.Lerp(flight.Path[a], flight.Path[b], index - a);
        }

        private static Color Alpha(Color c, float alpha) { c.a *= Mathf.Clamp01(alpha); return c; }

        private void DrawTile(VertexHelper vh, VisualTile visual)
        {
            var tile = visual.Data;
            Vector2 p = Point(visual.Cell);
            Color color = new(.71f, .77f, .94f, .78f);
            switch (tile.type)
            {
                case TileType.Obstacle:
                    Disc(vh, p, .23f, Alpha(color, .18f), 16);
                    Ring(vh, p, .23f, .04f, color, 16);
                    Star(vh, p, .11f, color);
                    break;
                case TileType.Fragile:
                    Star(vh, p, .25f, color);
                    Segment(vh, p + new Vector2(-.08f, .14f), p + new Vector2(.06f, -.13f), .025f, new Color(.15f, .19f, .31f));
                    break;
                case TileType.Orbit:
                    Ring(vh, p, .31f, .025f, Alpha(color, .55f), 20);
                    Disc(vh, p, .14f, color, 12);
                    Disc(vh, p + new Vector2(.22f, .22f), .05f, color, 8);
                    int current=tile.orbit.IndexOf(visual.Cell);
                    var next=Point(tile.orbit[(current+1)%tile.orbit.Count]);
                    Ring(vh,next,.18f,.022f,Alpha(color,.48f),16);
                    Vector2 deltaOrbit=next-p;
                    for(float d=.42f;d<deltaOrbit.magnitude-.28f;d+=.27f)
                        Disc(vh,p+deltaOrbit.normalized*d,.023f,Alpha(color,.35f),6);
                    break;
                case TileType.Wormhole:
                    Ring(vh, p, .25f, .043f, new Color(.72f, .63f, .95f, .85f), 24);
                    Ring(vh, p, .14f, .024f, color, 16);
                    Vector2 delta = Point(tile.destination) - p;
                    if (delta.sqrMagnitude > .1f)
                    {
                        Vector2 step = delta.normalized;
                        for (float d = .42f; d < delta.magnitude - .3f; d += .38f)
                            Disc(vh, p + step * d, .025f, Alpha(color, .35f), 6);
                    }
                    break;
                case TileType.Gravity:
                    Ring(vh, p, .26f, .026f, color, 20);
                    Head(vh, p - DirectionVector(tile.direction) * .05f, DirectionVector(tile.direction), color);
                    break;
                default:
                    Ring(vh, p, .25f, .031f, color, 20);
                    Star(vh, p, .1f, color);
                    Head(vh, p + Vector2.up * .23f, tile.type == TileType.RotationClockwise ? Vector2.right : Vector2.left, color);
                    break;
            }
        }

        private void Lock(VertexHelper vh, Vector2 p, Color c)
        {
            Disc(vh, p, .22f, new Color(.15f, .18f, .3f), 14);
            Ring(vh, p + Vector2.up * .05f, .10f, .034f, c, 12);
            Segment(vh, p + new Vector2(-.10f, -.04f), p + new Vector2(.10f, -.04f), .13f, c);
        }

        private void Key(VertexHelper vh, Vector2 p, Color c)
        {
            Vector2 offset = p + new Vector2(.18f, .20f);
            Disc(vh, offset, .15f, new Color(.15f, .18f, .3f), 14);
            Ring(vh, offset + new Vector2(-.055f, .055f), .065f, .025f, c, 12);
            Segment(vh, offset, offset + new Vector2(.12f, -.12f), .033f, c);
            Segment(vh, offset + new Vector2(.08f, -.08f), offset + new Vector2(.14f, -.02f), .033f, c);
        }

        private void Twin(VertexHelper vh, Vector2 p, int id, Color c)
        {
            Disc(vh, p, .23f, new Color(.15f, .18f, .3f), 16);
            Ring(vh, p + Vector2.left * .07f, .10f, .035f, c, 12);
            Ring(vh, p + Vector2.right * .07f, .10f, .035f, c, 12);
            if ((id & 1) != 0) Disc(vh, p + Vector2.up * .16f, .035f, c, 8);
        }

        private void DrawPath(VertexHelper vh, List<Vector2> points, float stroke, Color c)
        {
            if (points.Count == 0 || stroke <= 0 || c.a <= 0) return;
            rounded.Clear();
            rounded.Add(points[0]);
            for (int i = 1; i < points.Count - 1; i++)
            {
                Vector2 p = points[i];
                Vector2 incoming = (p - points[i - 1]).normalized;
                Vector2 outgoing = (points[i + 1] - p).normalized;
                if (Vector2.Dot(incoming, outgoing) > .999f) continue;
                Vector2 a = Vector2.MoveTowards(p, points[i - 1], .22f);
                Vector2 b = Vector2.MoveTowards(p, points[i + 1], .22f);
                rounded.Add(a);
                for (int j = 1; j <= 4; j++)
                {
                    float t = j / 4f;
                    rounded.Add(Vector2.Lerp(Vector2.Lerp(a, p, t), Vector2.Lerp(p, b, t), t));
                }
            }
            if (points.Count > 1) rounded.Add(points[^1]);
            for (int i = rounded.Count - 1; i > 0; i--)
                if ((rounded[i] - rounded[i - 1]).sqrMagnitude < .000001f) rounded.RemoveAt(i);
            int start = vh.currentVertCount;
            for (int i = 0; i < rounded.Count; i++)
            {
                Vector2 from = rounded[Mathf.Max(0, i - 1)];
                Vector2 to = rounded[Mathf.Min(rounded.Count - 1, i + 1)];
                Vector2 tangent = (to - from).normalized;
                Vector2 normal = new(-tangent.y, tangent.x);
                Vector2 p = rounded[i];
                float radius = stroke * .5f;
                Add(vh, p + normal * (radius + .018f), Alpha(c, 0));
                Add(vh, p + normal * radius, c);
                Add(vh, p - normal * radius, c);
                Add(vh, p - normal * (radius + .018f), Alpha(c, 0));
                if (i == 0) continue;
                int previous = start + (i - 1) * 4;
                for (int edge = 0; edge < 3; edge++)
                {
                    int a = previous + edge;
                    vh.AddTriangle(a, a + 1, a + 4);
                    vh.AddTriangle(a + 1, a + 5, a + 4);
                }
            }
            Disc(vh, rounded[0], stroke * .5f, c, 12);
            if (rounded.Count > 1) Disc(vh, rounded[^1], stroke * .5f, c, 12);
        }

        private void Add(VertexHelper vh, Vector2 p, Color c)
        {
            vh.AddVert(Local(p), c * color, Vector2.zero);
        }

        private void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color inner, Color outer)
        {
            int i = vh.currentVertCount;
            Add(vh, a, inner); Add(vh, b, inner); Add(vh, c, outer); Add(vh, d, outer);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }

        private void Segment(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
        {
            Vector2 dir = b - a;
            if (dir.sqrMagnitude < .000001f) return;
            Vector2 normal = new Vector2(-dir.y, dir.x).normalized;
            Vector2 half = normal * (width / 2);
            Vector2 feather = normal * (width / 2 + .018f);
            Quad(vh, a + half, b + half, b - half, a - half, c, c);
            Quad(vh, a + half, b + half, b + feather, a + feather, c, Alpha(c, 0));
            Quad(vh, a - half, b - half, b - feather, a - feather, c, Alpha(c, 0));
        }

        private void Disc(VertexHelper vh, Vector2 p, float radius, Color c, int sides)
        {
            if (radius <= 0 || c.a <= 0) return;
            int center = vh.currentVertCount;
            Add(vh, p, c);
            for (int j = 0; j <= sides; j++)
            {
                float angle = j * Mathf.PI * 2 / sides;
                Vector2 n = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Add(vh, p + n * radius, c);
                Add(vh, p + n * (radius + .015f), Alpha(c, 0));
                if (j == 0) continue;
                int i = center + 1 + (j - 1) * 2;
                vh.AddTriangle(center, i, i + 2);
                vh.AddTriangle(i, i + 1, i + 2);
                vh.AddTriangle(i + 2, i + 1, i + 3);
            }
        }

        private void Ring(VertexHelper vh, Vector2 p, float radius, float width, Color c, int sides)
        {
            for (int j = 0; j < sides; j++)
            {
                float a = j * Mathf.PI * 2 / sides, b = (j + 1) * Mathf.PI * 2 / sides;
                Segment(vh, p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius,
                    p + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, width, c);
            }
        }

        private void Head(VertexHelper vh, Vector2 p, Vector2 dir, Color c)
        {
            Vector2 n = new(-dir.y, dir.x);
            Vector2 tip = p + dir * .24f;
            Vector2 left = p - dir * .16f + n * .18f;
            Vector2 right = p - dir * .16f - n * .18f;
            int i = vh.currentVertCount;
            Add(vh, tip, c); Add(vh, left, c); Add(vh, right, c);
            vh.AddTriangle(i, i + 1, i + 2);
            Quad(vh, tip, left, left + (left-p).normalized * .018f, tip + dir * .018f, c, Alpha(c, 0));
            Quad(vh, right, tip, tip + dir * .018f, right + (right-p).normalized * .018f, c, Alpha(c, 0));
            Quad(vh, left, right, right + (right-p).normalized * .018f, left + (left-p).normalized * .018f, c, Alpha(c, 0));
        }

        private void Star(VertexHelper vh, Vector2 p, float radius, Color c)
        {
            int center = vh.currentVertCount;
            Add(vh, p, c);
            for (int j = 0; j <= 8; j++)
            {
                float angle = j * Mathf.PI / 4;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                float r = radius * (j % 2 == 0 ? 1 : .32f);
                Add(vh, p + direction * r, c);
                Add(vh, p + direction * (r + .025f), Alpha(c, 0));
                if (j == 0) continue;
                int i = center + 1 + (j - 1) * 2;
                vh.AddTriangle(center, i, i + 2);
                vh.AddTriangle(i, i + 1, i + 2);
                vh.AddTriangle(i + 2, i + 1, i + 3);
            }
        }
    }
}






