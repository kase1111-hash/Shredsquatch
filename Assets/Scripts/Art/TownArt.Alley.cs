using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    // What stands in the back alleys (TownAlley's items) and the shops' backs: see TownArt.
    public static partial class TownArt
    {
        /// <summary>
        /// One solid part of a thing in an alley, in the thing's own frame (its middle on the snow, as
        /// AlleySeat sits it): from X0 to X1 and Z0 to Z1, Rear high at its uphill end and
        /// Front high at its downhill one.
        /// </summary>
        public struct AlleyPart
        {
            public float X0, X1, Z0, Z1, Rear, Front;
            /// <summary>Its top is a surface to ride (the rest are only solid)...</summary>
            public bool Ridden;
            /// <summary>...and throws a rider who lands on it back up.</summary>
            public bool Springy;
        }

        /// <summary>How many solid parts a thing in an alley has; a ramp of planks, the boxes and the lights have none.</summary>
        public static int AlleyParts(in TownItem item)
        {
            if (!TownAlley.IsSolid(item.Kind)) return 0;
            switch (item.Kind)
            {
                case TownItemKind.PlankRamp: return 0;
                case TownItemKind.Sofa:
                case TownItemKind.ParkedPlow:
                    return 2;
                case TownItemKind.Crates: return TownAlley.CrateOnTop(item) ? 2 : 1;
                default: return 1;
            }
        }

        /// <summary>
        /// A solid part of a thing in an alley, as it is drawn, landed on and run into. The parked plow's are
        /// its body, whose top is CarDeck's to ride, and its blade.
        /// </summary>
        public static AlleyPart AlleyPartOf(in TownItem item, int part)
        {
            float hx = (float)item.Width * 0.5f, hz = (float)item.Length * 0.5f;
            var p = new AlleyPart { X0 = -hx, X1 = hx, Z0 = -hz, Z1 = hz, Ridden = true };
            switch (item.Kind)
            {
                case TownItemKind.Dumpster:
                    p.Rear = TownAlley.DumpsterRear;
                    p.Front = TownAlley.DumpsterFront;
                    p.Springy = true;
                    break;
                case TownItemKind.Crates:
                    p.Rear = p.Front = TownAlley.CrateRows(item) == 1 ? (float)TownAlley.BigCrate : (float)TownAlley.CrateSize;
                    if (!TownAlley.CrateOnTop(item)) break;

                    // The one with another on top stands uphill
                    if (part == 0) { p.Z1 = 0f; p.Rear = p.Front = 2f * (float)TownAlley.CrateSize; }
                    else p.Z0 = 0f;
                    break;
                case TownItemKind.Pallets:
                    p.Rear = p.Front = TownAlley.StackOf(item) * TownAlley.PalletHeight;
                    break;
                case TownItemKind.Tyres:
                    p.Rear = p.Front = TownAlley.StackOf(item) * TownAlley.TyreHeight;
                    p.Springy = true;
                    break;
                case TownItemKind.Sofa:
                {
                    // The seat faces the fire, the back is at the wall
                    float split = item.Side * (hx - 0.3f);
                    bool seat = part == 0;
                    if (seat == item.Side > 0) p.X1 = split;
                    else p.X0 = split;
                    p.Rear = p.Front = seat ? TownAlley.SofaSeat : TownAlley.SofaBack;
                    p.Springy = seat;
                    break;
                }
                case TownItemKind.Bins:
                    p.Rear = p.Front = TownAlley.BinHeight;
                    break;
                case TownItemKind.Barrel:
                    // Nobody stays on a fire: it springs, and falls downhill as the snow does
                    p.Rear = TownAlley.BarrelHeight;
                    p.Front = TownAlley.BarrelHeight - 0.15f;
                    p.Springy = true;
                    break;
                case TownItemKind.ParkedPlow:
                    p.X0 = -CarArt.PlowWidth * 0.5f;
                    p.X1 = CarArt.PlowWidth * 0.5f;
                    p.Z0 = CarArt.PlowRear - (float)TownAlley.PlowBack;
                    p.Z1 = CarArt.PlowFront - (float)TownAlley.PlowBack;
                    p.Rear = p.Front = CarDeck.BodyTop(CarDeck.Plow);
                    p.Ridden = false;
                    if (part == 0) break;
                    p.X0 = -hx;
                    p.X1 = hx;
                    p.Z0 = p.Z1;
                    p.Z1 = hz;
                    p.Rear = p.Front = 1f;
                    break;
            }
            return p;
        }

        /// <summary>How a thing in an alley stands: the height of its middle (chunk-local) and its pitch with the snow under it (degrees, positive nose down); a barrel stands upright.</summary>
        public static void AlleySeat(in TownItem item, Func<double, double, float> ground, out float y, out float pitch)
        {
            if (item.Kind == TownItemKind.Barrel)
            {
                y = ground(item.X, item.Z);
                pitch = 0f;
                return;
            }
            float front = ground(item.X, item.Z + item.Length * 0.5), rear = ground(item.X, item.Z - item.Length * 0.5);
            y = (front + rear) * 0.5f;
            pitch = (float)(Math.Atan2(rear - front, item.Length) * 180.0 / Math.PI);
        }

        /// <summary>
        /// The kicker of a thing in an alley with a Ramp (chunk-local), as a car's drift: the snow behind a
        /// dumpster up to its lid, or the ramp of planks.
        /// </summary>
        public static DriftShape AlleyKicker(in TownItem item, double originX, double originZ, Func<double, double, float> ground)
        {
            bool planks = item.Kind == TownItemKind.PlankRamp;
            double lip = planks ? item.Z + item.Length * 0.5 : item.Z - item.Length * 0.5 - 0.02;
            double entry = planks ? item.Z - item.Length * 0.5 : lip - TownAlley.KickerLength;
            float half = (float)(planks ? item.Width : TownAlley.KickerWidth) * 0.5f;
            float over = planks ? TownAlley.PlankRise : TownAlley.DumpsterRear + DriftOverRoof;
            float lx = (float)(item.X - originX), foot = ground(item.X, lip), yEntry = ground(item.X, entry) + 0.02f;
            float zEntry = (float)(entry - originZ), zLip = (float)(lip - originZ);
            float rise = foot + over - yEntry, run = zLip - zEntry;
            return new DriftShape
            {
                EntryLeft = new Vec3(lx - half, yEntry, zEntry),
                EntryRight = new Vec3(lx + half, yEntry, zEntry),
                LipLeft = new Vec3(lx - half, foot + over, zLip),
                LipRight = new Vec3(lx + half, foot + over, zLip),
                LipFoot = foot - (planks ? 0.1f : 0f),
                DeckLength = (float)Math.Sqrt(rise * rise + run * run),
                DeckAngle = (float)(Math.Atan2(rise, run) * 180.0 / Math.PI)
            };
        }

        /// <summary>How far a kicker's sides flare out at the foot of its lip (m).</summary>
        public static float AlleyFlare(in TownItem item) => item.Kind == TownItemKind.PlankRamp ? 0f : (float)TownAlley.KickerFlare;

        // How far a thing reaches down into the snow it stands on (m)
        private const float AlleyFoot = 0.25f;

        private sealed partial class Job
        {
            #region The back alleys

            // Everything here is of few triangles: there are some forty things to a block. What stands
            // against a wall has no back, and nothing has an underside
            private void Alley(in TownItem item)
            {
                if (!TownAlley.IsAlley(item.Kind) || item.Kind == TownItemKind.AlleyLights) return;
                if (item.Ramp) Kicker(AlleyKicker(item, _ox, _oz, _ground), AlleyFlare(item), item.Kind == TownItemKind.PlankRamp ? "Wood" : "Snow");
                if (item.Kind == TownItemKind.PlankRamp) return;

                AlleySeat(item, _ground, out float y, out float pitch);
                float lx = LX(item.X), lz = LZ(item.Z);
                Solids.Push().Translate(lx, y, lz).RotateX(pitch).Plain(true);
                if (Flat != Solids) Flat.Push().Translate(lx, y, lz).RotateX(pitch).Plain(true);
                switch (item.Kind)
                {
                    case TownItemKind.Dumpster: Dumpster(item); break;
                    case TownItemKind.Barrel: Barrel(item); break;
                    case TownItemKind.Crates: Crates(item); break;
                    case TownItemKind.Pallets: Pallets(item); break;
                    case TownItemKind.Tyres: Tyres(item); break;
                    case TownItemKind.Bins: Bins(item); break;
                    case TownItemKind.Boxes: Boxes(item); break;
                    case TownItemKind.Sofa: Sofa(item); break;
                    case TownItemKind.ParkedPlow: ParkedPlow(); break;
                }
                Solids.Plain(false).Pop();
                if (Flat != Solids) Flat.Plain(false).Pop();
            }

            // A box from foot up to rear at its uphill end and front at its downhill one: no underside, no
            // face on the side its back is to (wall: -1, 1 or 0 for neither), and no top unless it is asked for
            private static void Hull(ModelBuilder b, float x0, float x1, float z0, float z1, float foot, float rear, float front, int wall, bool top)
            {
                var p000 = new Vec3(x0, foot, z0); var p100 = new Vec3(x1, foot, z0);
                var p010 = new Vec3(x0, rear, z0); var p110 = new Vec3(x1, rear, z0);
                var p001 = new Vec3(x0, foot, z1); var p101 = new Vec3(x1, foot, z1);
                var p011 = new Vec3(x0, front, z1); var p111 = new Vec3(x1, front, z1);
                Quad(b, p000, p010, p110, p100, new Vec3(0f, 0f, -1f));
                Quad(b, p001, p101, p111, p011, new Vec3(0f, 0f, 1f));
                if (wall >= 0) Quad(b, p000, p001, p011, p010, new Vec3(-1f, 0f, 0f));
                if (wall <= 0) Quad(b, p100, p110, p111, p101, new Vec3(1f, 0f, 0f));
                if (top) Quad(b, p010, p011, p111, p110, Vec3.Up);
            }

            // A level top with the snow that lies on it
            private void SnowTop(float x0, float x1, float z0, float z1, float rear, float front)
            {
                P(Solids, "Snow");
                Quad(Solids, new Vec3(x0, rear, z0), new Vec3(x0, front, z1), new Vec3(x1, front, z1), new Vec3(x1, rear, z0), Vec3.Up);
            }

            // A steel tub in one of the town's paints, narrower at its foot; a dark lid with snow on it
            private void Dumpster(in TownItem item)
            {
                AlleyPart p = AlleyPartOf(item, 0);
                int wall = item.Ramp ? 0 : item.Side;
                float hx = p.X1, hz = p.Z1;
                const float Rim = 0.16f;
                PaintOf(Solids, DumpsterPaint(item), _light);
                float bx = hx - 0.1f, bz = hz - 0.1f, rear = p.Rear - Rim, front = p.Front - Rim;
                Hull(Solids, -bx, bx, -bz, bz, -AlleyFoot, rear, front, wall, false);

                P(Solids, "Metal");
                Hull(Solids, -hx, hx, -hz, hz, p.Front - Rim - 0.08f, p.Rear, p.Front, wall, false);
                if (!_light)
                {
                    // The sleeves the lorry lifts it by, on its two ends
                    float side = -item.Side;
                    Hull(Solids, side * bx - 0.13f, side * bx + 0.13f, -hz + 0.35f, hz - 0.35f, 0.45f, 0.7f, 0.7f, item.Side, true);
                }
                SnowTop(-hx, hx, -hz, hz, p.Rear, p.Front);
            }

            // Greens and blues for the most part, a red or a yellow one now and then
            private static int DumpsterPaint(in TownItem item)
            {
                int look = item.Variant / 3 % 8;
                return look < 3 ? 1 : look < 5 ? 3 : look < 6 ? 0 : look < 7 ? 2 : 4;
            }

            // A steel barrel with a fire in it: tongues of flame over a brighter heart
            private void Barrel(in TownItem item)
            {
                float r = (float)item.Width * 0.5f, top = TownAlley.BarrelHeight;
                int sides = _light ? 5 : 7;
                P(Solids, "Metal");
                Solids.Tube(new Vec3(0f, -0.1f, 0f), new Vec3(0f, top, 0f), r * 0.94f, r, sides, false, false);
                P(Solids, "Windows");
                Solids.Tube(new Vec3(0f, top - 0.12f, 0f), new Vec3(0.03f, top + 0.72f, 0f), r * 0.92f, 0f, _light ? 4 : 5, false, false);
                P(Flat, "Fire");
                int tongues = _light ? 2 : 4;
                float turn = item.Variant * 0.37f;
                for (int i = 0; i < tongues; i++)
                {
                    float a = turn + i * (float)(Math.PI * 2) / tongues, high = 0.75f + 0.18f * ((item.Variant >> i) & 3);
                    var foot = new Vec3((float)Math.Cos(a) * r * 0.55f, top - 0.1f, (float)Math.Sin(a) * r * 0.55f);
                    Flat.Tube(foot, foot + new Vec3((float)Math.Sin(a * 2f) * 0.14f, high, (float)Math.Cos(a * 3f) * 0.12f), r * 0.5f, 0f, 3, false, false, 40f);
                }
            }

            private void Crates(in TownItem item)
            {
                int parts = AlleyParts(item);
                for (int i = 0; i < parts; i++)
                {
                    AlleyPart p = AlleyPartOf(item, i);
                    float gap = parts > 1 ? 0.03f : 0f, along = (p.Z1 - p.Z0) * 0.5f;

                    // A row of two is drawn as two, the second a little smaller
                    bool pair = parts == 1 && TownAlley.CrateRows(item) == 2;
                    P(Solids, "Timber");
                    Solids.Plain(false);
                    if (pair)
                    {
                        Hull(Solids, p.X0, p.X1, p.Z0, -0.03f, -AlleyFoot, p.Rear, p.Rear, item.Side, false);
                        Hull(Solids, p.X0 + 0.08f, p.X1 - 0.08f, 0.03f, p.Z1, -AlleyFoot, p.Front, p.Front, item.Side, false);
                        SnowTop(p.X0, p.X1, p.Z0, -0.03f, p.Rear, p.Rear);
                        SnowTop(p.X0 + 0.08f, p.X1 - 0.08f, 0.03f, p.Z1, p.Front, p.Front);
                        continue;
                    }
                    if (parts > 1 && i == 0 && !_light)
                    {
                        // The upper one is set askew on the lower
                        float mid = p.Rear * 0.5f;
                        Hull(Solids, p.X0, p.X1, p.Z0, p.Z1 - gap, -AlleyFoot, mid, mid, item.Side, true);
                        Solids.Push().Translate(0f, 0f, (p.Z0 + p.Z1) * 0.5f).RotateY(item.Variant % 2 == 0 ? 9f : -8f);
                        Hull(Solids, p.X0 + 0.05f, p.X1 - 0.05f, -along + 0.05f, along - 0.05f, mid, p.Rear, p.Rear, 0, false);
                        SnowTop(p.X0 + 0.05f, p.X1 - 0.05f, -along + 0.05f, along - 0.05f, p.Rear, p.Rear);
                        Solids.Pop();
                        continue;
                    }
                    Hull(Solids, p.X0, p.X1, p.Z0 + gap, p.Z1 - gap, -AlleyFoot, p.Rear, p.Front, item.Side, false);
                    SnowTop(p.X0, p.X1, p.Z0 + gap, p.Z1 - gap, p.Rear, p.Front);
                }
            }

            private void Pallets(in TownItem item)
            {
                AlleyPart p = AlleyPartOf(item, 0);
                P(Flat, "Wood");
                Flat.Plain(false);
                if (_light)
                {
                    Hull(Flat, p.X0, p.X1, p.Z0, p.Z1, -AlleyFoot, p.Rear, p.Front, item.Side, false);
                }
                else
                {
                    // Boards with the dark between them: each a finger inside the one below or over it
                    int n = TownAlley.StackOf(item);
                    for (int i = 0; i < n; i++)
                    {
                        float top = (i + 1) * TownAlley.PalletHeight, inset = i % 2 == 0 ? 0f : 0.06f;
                        P(Flat, "Wood");
                        Hull(Flat, p.X0 + inset, p.X1 - inset, p.Z0 + inset, p.Z1 - inset, i == 0 ? -AlleyFoot : top - 0.1f, top, top, item.Side, false);
                    }
                }
                SnowTop(p.X0, p.X1, p.Z0, p.Z1, p.Rear, p.Front);
            }

            private void Tyres(in TownItem item)
            {
                AlleyPart p = AlleyPartOf(item, 0);
                int n = TownAlley.StackOf(item), sides = _light ? 5 : 6;
                float r = p.X1;
                P(Solids, "Metal");
                if (_light)
                {
                    Solids.Tube(new Vec3(0f, -AlleyFoot, 0f), new Vec3(0f, p.Rear, 0f), r, r * 0.92f, sides, false, false);
                }
                else
                {
                    for (int i = 0; i < n; i++)
                    {
                        // Each a little out of line, wider at its middle than where they meet
                        float off = i == 0 ? 0f : 0.06f * ((item.Variant >> (2 * i)) % 3 - 1), foot = i * TownAlley.TyreHeight;
                        Solids.Tube(new Vec3(off, i == 0 ? -0.1f : foot, -off), new Vec3(off, foot + TownAlley.TyreHeight, -off),
                            i % 2 == 0 ? r : r * 0.84f, i % 2 == 0 ? r * 0.84f : r, sides, false, false);
                    }
                }
                P(Solids, "Snow");
                float top = !_light && n % 2 == 0 ? r : r * 0.88f;
                for (int i = 0; i < sides; i++)
                {
                    double a = i * Math.PI * 2 / sides, e = (i + 1) * Math.PI * 2 / sides;
                    Solids.Triangle(new Vec3(0f, p.Rear - 0.1f, 0f), new Vec3((float)Math.Cos(a) * top, p.Rear, (float)Math.Sin(a) * top),
                        new Vec3((float)Math.Cos(e) * top, p.Rear, (float)Math.Sin(e) * top), Vec3.Up);
                }
            }

            private void Bins(in TownItem item)
            {
                float r = (float)item.Width * 0.5f, z = (float)item.Length * 0.25f, top = TownAlley.BinHeight;
                for (int s = -1; s <= 1; s += 2)
                {
                    float high = s < 0 ? top : top - 0.12f;
                    P(Solids, s < 0 ? "Metal" : "Stone");
                    if (_light)
                    {
                        Hull(Solids, -r + 0.05f, r - 0.05f, s * z - r + 0.05f, s * z + r - 0.05f, -AlleyFoot, high, high, item.Side, false);
                        SnowTop(-r + 0.05f, r - 0.05f, s * z - r + 0.05f, s * z + r - 0.05f, high, high);
                        continue;
                    }
                    Solids.Tube(new Vec3(0f, -0.1f, s * z), new Vec3(0f, high - 0.14f, s * z), r * 0.82f, r * 0.94f, 6, false, false);
                    P(Solids, "Snow");
                    Solids.Tube(new Vec3(0f, high - 0.16f, s * z), new Vec3(0f, high + 0.06f, s * z), r, 0f, 6, false, false);
                }
            }

            // Cardboard, dropped where it fell: a big one, a small one on it and one on its own
            private void Boxes(in TownItem item)
            {
                P(Flat, "Wood");
                float turn = item.Variant % 5 * 7f - 14f;
                Flat.Push().Translate(0f, 0f, -0.42f).Scale(1.25f).RotateY(turn);
                Hull(Flat, -0.42f, 0.42f, -0.4f, 0.4f, -AlleyFoot, 0.62f, 0.62f, 0, true);
                if (!_light)
                {
                    Flat.Translate(0.05f, 0f, -0.04f).RotateY(28f);
                    Hull(Flat, -0.27f, 0.27f, -0.24f, 0.24f, 0.62f, 1.02f, 1.02f, 0, true);
                }
                Flat.Pop();
                Flat.Push().Translate(-item.Side * 0.12f, 0f, 0.6f).Scale(1.25f).RotateY(-1.7f * turn + 12f);
                Hull(Flat, -0.33f, 0.33f, -0.28f, 0.28f, -AlleyFoot, 0.42f, 0.42f, 0, true);
                Flat.Pop();
            }

            private void Sofa(in TownItem item)
            {
                AlleyPart seat = AlleyPartOf(item, 0), back = AlleyPartOf(item, 1);
                PaintOf(Solids, item.Variant % 2 == 0 ? 4 : 2, _light);
                const float Arm = 0.24f;
                Hull(Solids, seat.X0, seat.X1, seat.Z0 + Arm, seat.Z1 - Arm, -AlleyFoot, seat.Rear, seat.Front, item.Side, true);
                Hull(Solids, back.X0, back.X1, back.Z0, back.Z1, -AlleyFoot, back.Rear, back.Front, item.Side, false);
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = s * (seat.Z1 - Arm * 0.5f), arm = TownAlley.SofaSeat + 0.22f;
                    Hull(Solids, seat.X0, seat.X1, z - Arm * 0.5f, z + Arm * 0.5f, -AlleyFoot, arm, arm, item.Side, true);
                }
                SnowTop(back.X0, back.X1, back.Z0, back.Z1, back.Rear, back.Front);
            }

            // The plow in the town's own paints (CarArt's shape), its lights off and snow on its load
            private void ParkedPlow()
            {
                Solids.Translate(0f, 0f, -(float)TownAlley.PlowBack);
                float half = CarArt.PlowWidth * 0.5f;
                PaintOf(Solids, 2, _light);
                Hull(Solids, -half, half, CarArt.PlowRear, 1.1f, 0.3f, CarArt.PlowLoad, CarArt.PlowLoad, 0, false);
                Hull(Solids, -1.15f, 1.15f, 0.85f, CarArt.PlowFront, 0.5f, 2.6f, 2.6f, 0, true);
                SnowTop(-half, half, CarArt.PlowRear, 1.1f, CarArt.PlowLoad, CarArt.PlowLoad);

                P(Solids, "Metal");
                foreach (float z in PlowAxles) Hull(Solids, -half - 0.05f, half + 0.05f, z - 0.45f, z + 0.45f, -0.1f, 0.85f, 0.85f, 0, true);
                Quad(Solids, new Vec3(-0.95f, 1.7f, CarArt.PlowFront + 0.12f), new Vec3(0.95f, 1.7f, CarArt.PlowFront + 0.12f),
                    new Vec3(0.95f, 2.4f, CarArt.PlowFront + 0.12f), new Vec3(-0.95f, 2.4f, CarArt.PlowFront + 0.12f), new Vec3(0f, 0f, 1f));

                P(Solids, "Accent");
                Solids.Push().Translate(0f, 0.55f, 3.2f).RotateY(30f).Box(3.5f, 1.1f, 0.2f).Pop();
                Solids.Push().Translate(0f, 2.72f, 1.65f).Sleeve(1.4f, 0.24f, 0.26f).Pop();
            }

            private static readonly float[] PlowAxles = { -2.0f, 1.6f };

            // Bulbs on a wire from one wall to the other
            private void AlleyLights(in TownItem item)
            {
                double half = item.Width * 0.5 - 0.1;
                float y0 = H(item.X - half, item.Z) + TownAlley.LightsHeight, y1 = H(item.X + half, item.Z) + TownAlley.LightsHeight;
                int bulbs = _light ? 9 : 15, lengths = _light ? 4 : 6;
                float x = LX(item.X), z = LZ(item.Z);
                Vec3 At(float t)
                {
                    float sag = TownAlley.LightsSag * 4f * t * (1f - t);
                    return new Vec3(x + (float)half * (2f * t - 1f), y0 + (y1 - y0) * t - sag, z);
                }

                P(Solids, "Metal");
                for (int i = 0; i < lengths; i++) Solids.Tube(At((float)i / lengths), At((i + 1f) / lengths), 0.035f, 0.035f, 3, false, false);
                P(Solids, "Windows");
                for (int i = 0; i < bulbs; i++)
                {
                    Vec3 top = At((i + 0.5f) / bulbs);
                    Solids.Tube(top - new Vec3(0f, 0.38f, 0f), top, 0.17f, 0f, 4, false, false);
                }
            }

            // The alley's side of a shop: the back door by its uphill end, where the floor meets the snow, lit
            // windows, and on some a shape somebody painted on the wall (never a word)
            private void BackOf(in TownItem shop)
            {
                float floor = ShopFloor(shop, _ground, out _);
                float len = (float)shop.Length, half = len * 0.5f, up = -shop.Side;
                float z = -((float)shop.Width * 0.5f + WindowGap);
                int look = shop.Variant / Facades.Length;
                ModelBuilder b = Solids;
                FaceStreet(b, shop, floor);

                P(b, "Timber");
                WallQuad(b, up * (half - 1.6f), 0.6f, 0.05f, 2.25f, z);
                P(b, "Windows");
                WallQuad(b, up * (half - 3.6f), 0.7f, 1.2f, 2.3f, z);
                WallQuad(b, up * half * 0.45f, 0.6f, ShopStorey + 1.1f, ShopStorey + 2.4f, z);
                if (look % 3 != 1) WallQuad(b, -up * half * 0.45f, 0.6f, ShopStorey + 1.1f, ShopStorey + 2.4f, z);

                if (look % 5 < 3)
                {
                    // In a colour the wall is not, low down on its downhill half, where the most of it shows
                    int paint = shop.Variant % Facades.Length, ink = look / 5 % 3;
                    if (ink == 0 && paint != 0) P(b, "Accent");
                    else if (ink == 1 && paint != 5) P(b, "Trim");
                    else PaintOf(b, paint == 2 || paint == 3 ? 5 : 2, _light);
                    b.Plain(true).Push().Translate(-up * half * 0.3f, 0.35f, z);
                    WallShape(b, look / 15, up);
                    b.Pop().Plain(false);
                }
                b.Pop();
            }

            // An upright rectangle half wide on a shop's back, facing the alley
            private static void WallQuad(ModelBuilder b, float x, float half, float y0, float y1, float z)
            {
                Quad(b, new Vec3(x - half, y0, z), new Vec3(x + half, y0, z), new Vec3(x + half, y1, z), new Vec3(x - half, y1, z), new Vec3(0f, 0f, -1f));
            }

            // Two and a half metres of paint: a snowflake, two peaks, a paw print, arrows down the hill or a star
            private static void WallShape(ModelBuilder b, int which, float up)
            {
                var way = new Vec3(0f, 0f, -1f);
                Vec3 At(float x, float y) => new Vec3(x, y, 0f);
                switch (which % 5)
                {
                    case 0:
                        for (int i = 0; i < 3; i++)
                        {
                            b.Push().RotateZ(i * 60f);
                            Quad(b, At(-0.14f, -1.3f), At(0.14f, -1.3f), At(0.14f, 1.3f), At(-0.14f, 1.3f), way);
                            for (int s = -1; s <= 1; s += 2) b.Triangle(At(-0.45f, s * 1.15f), At(0.45f, s * 1.15f), At(0f, s * 0.7f), way);
                            b.Pop();
                        }
                        break;
                    case 1:
                        b.Triangle(At(-1.7f, -1f), At(0.7f, -1f), At(-0.5f, 1.35f), way);
                        b.Triangle(At(0.35f, -0.2f), At(1.75f, -1f), At(0.85f, -1f), way);
                        b.Triangle(At(0.35f, -0.2f), At(0.85f, 0.65f), At(1.75f, -1f), way);
                        break;
                    case 2:
                        Quad(b, At(-0.75f, -0.75f), At(0.75f, -0.75f), At(0.45f, 0.15f), At(-0.45f, 0.15f), way);
                        for (int i = 0; i < 4; i++)
                        {
                            float x = -0.93f + 0.62f * i, y = i == 0 || i == 3 ? 0.35f : 0.8f;
                            Quad(b, At(x - 0.24f, y), At(x, y - 0.32f), At(x + 0.24f, y), At(x, y + 0.36f), way);
                        }
                        break;
                    case 3:
                        for (int i = 0; i < 3; i++)
                        {
                            // One behind another, pointing downhill
                            float x = (i - 1) * 0.95f - 0.45f;
                            for (int s = -1; s <= 1; s += 2)
                            {
                                Quad(b, At(-up * x, s * 0.85f), At(-up * (x + 0.35f), s * 0.85f), At(-up * (x + 0.95f), 0f), At(-up * (x + 0.6f), 0f), way);
                            }
                        }
                        break;
                    default:
                        for (int i = 0; i < 5; i++)
                        {
                            b.Push().RotateZ(i * 72f);
                            Quad(b, At(0f, 0f), At(0.3f, 0.41f), At(0f, 1.35f), At(-0.3f, 0.41f), way);
                            b.Pop();
                        }
                        break;
                }
            }

            #endregion
        }
    }
}
