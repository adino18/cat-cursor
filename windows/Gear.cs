using System;
using static M;

/// The toys that are built from bones like the animals, so they can go behind a back, under the paws or onto a head. The older ones are drawings: see Toys.cs.
sealed partial class Rig
{
    Plaything toy; float toyT, toyK; Style owner;       // which one, for how long, and how big: it pops in and shrinks away

    /// Where a toy is on the ground plan. Unlike World, it doesn't roll or stretch with the animal.
    V3 Stand(V3 q) => new V3(q.x * ch - q.y * sh, q.x * sh + q.y * ch, q.z);
    static V3 Seen(V3 w) => new V3(w.x, w.y * camS + w.z * camC, -w.y * camC + w.z * camS);
    static readonly V3 Viewer = new V3(0, -camC, camS), Upright = new V3(0, camS, camC), Right = new V3(1, 0, 0);     // towards whoever looks at the screen, and the screen's own up and right: faces of toys always look at you

    /// Bones and discs with both ends in the world, for toys.
    void Thing(V3 a, float ra, V3 b, float rb, Part part, float ink, float k = 0)
    {
        V2 ga = Ground(a), gb = Ground(b); o.prims.Add(new Prim { a = new V4(Proj(a), ra * toyK), b = new V4(Proj(b), rb * toyK), sh = new V4(ga.x, ga.y, gb.x, gb.y), up = new V4(Seen(new V3(0, 0, 1)), k * toyK), info = new V4((float)part, 0, 1, ink) });
    }
    void Dot(V3 a, float r, Part part, float ink, float k = 0) => Thing(a, r, a + new V3(0, 0, 0.1f), r, part, ink, k);
    void Plate(V3 a, float ra, V3 b, float rb, Part part, float ink, float edge = 0.6f)
    {
        V2 ga = Ground(a), gb = Ground(b); o.prims.Add(new Prim { a = new V4(Proj(a), ra * toyK), b = new V4(Proj(b), rb * toyK), sh = new V4(ga.x, ga.y, gb.x, gb.y), up = new V4(Seen((b - a).Unit), -edge * toyK), info = new V4((float)part, 0, 1, ink) });
    }
    /// A star with five points that faces you, turned by `turn`.
    void Star(V3 c, float r, float turn, Part part, float ink)
    {
        for (int i = 0; i < 5; i++) { float a = turn + i * 2 * PI / 5; Thing(c, r * 0.46f * 1, c + (Right * sin(a) + Upright * cos(a)) * r * toyK, r * 0.13f, part, ink, 1.4f); }
    }

    void Gear()
    {
        if (toyK < 0.02f || !toy.Solid()) return; float t = toyT; var s = toy.At(t); V3 c = Stand(s.p);
        V3 X = Stand(new V3(1, 0, 0)), Y = Stand(new V3(0, 1, 0)), Z = new V3(0, 0, 1);
        switch (toy)
        {
            case Plaything.drone:
            {
                // A round body with one eye, four arms, and a disc of light where each propeller spins. It leans into its turns.
                V3 up = (Z + X * (0.30f * cos(t * 1.9f)) + Y * (0.35f * cos(t * 1.4f))).Unit, side = V3.Cross(up, X).Unit, ahead = V3.Cross(side, up); float k = toyK;
                for (int i = 0; i < 4; i++) { float a = PI / 4 + i * PI / 2; V3 q = c + (ahead * cos(a) + side * sin(a)) * 13.5f * k + up * 2.5f * k; Thing(c, 1.7f, q, 1.3f, Part.shine, Ink("5B6478")); Plate(q + up * 1.2f * k, 5.6f, q + up * 2 * k, 5.6f, Part.neon, Ink(i % 2 == 0 ? "22E6FF" : "FF4FA8"), 0.3f); }
                Thing(c - up * 1.2f * k, 6, c + up * 1.4f * k, 5.4f, Part.shine, Ink("F3F6FB")); Dot(c + Viewer * 4.4f * k - up * 0.6f * k, 3.1f, Part.paint, Ink("1B2030")); Dot(c + Viewer * 6.6f * k - up * 0.4f * k, 1.5f + 0.3f * sin(t * 6), Part.neon, Ink(Toys.Held(t) > 0.5f ? "FF5A4A" : "22E6FF"));
                break;
            }
            case Plaything.slime:
            {
                // Jelly that hops: flat when it lands, long when it flies. It ends up on the head.
                Toys.Hop(t, out _, out float flat, out float on); V3 top = World(H(1, 0, 16.5f)); c = V3.Mix(c, top + Z * (c.z - 1), on); float w = (1 + 0.30f * flat) * 1.3f * toyK, h = (1 - 0.28f * flat) * 1.3f * toyK; float green = Ink("6FE07C");
                Thing(c + Z * 5.6f * h, 9.6f * w / toyK, c + Z * 9.5f * h, 7.6f * w / toyK, Part.paint, green, 3); Thing(c + Z * 14 * h, 4.4f, c + Z * 19 * h + Right * sin(t * 9) * 1.4f * toyK, 1.5f, Part.paint, green, 5);
                V3 face = c + Z * 7.8f * h + Viewer * 8.2f * w; Dot(c + Z * 12.5f * h + Viewer * 5.6f * w - Right * 4 * w, 1.7f, Part.white, 0);
                foreach (float y in Sides) { Dot(face + Right * y * 3.9f * w, 1.55f, Part.paint, Ink("17321C")); Dot(face + Right * y * 6 * w - Z * 2.5f * h - Viewer * 1.4f * w, 1.3f, Part.paint, Ink("FF9DB5")); }
                Thing(face - Z * 2.2f * h - Right * 1.1f * w + Viewer * 0.6f, 0.75f, face - Z * 2.2f * h + Right * 1.1f * w + Viewer * 0.6f, 0.75f, Part.paint, Ink("17321C"));
                break;
            }
            case Plaything.gamepad:
            {
                // Tilted towards you, so the buttons can be seen from every side.
                V3 up = (Z * 0.8f + new V3(0, -1, 0) * 0.5f).Unit, y = (Y - up * (Y.x * up.x + Y.y * up.y + Y.z * up.z)).Unit, x = V3.Cross(y, up); V3 G(float a, float b, float d) => c + (x * a + y * b + up * d) * toyK; float body = Ink("6A55E8");
                foreach (float a in new[] { -3.2f, 0.6f, 4 }) Thing(G(a, -8, 0), 3.7f, G(a, 8, 0), 3.7f, Part.paint, body, 5);
                foreach (float q in Sides) { Thing(G(0, q * 9.5f, -0.4f), 4.6f, G(-8.5f, q * 13, -1.5f), 3.6f, Part.paint, body, 3); Dot(G(-3.4f, q * 3.4f, 3.6f), 2.2f, Part.paint, Ink("241E4A")); }
                Thing(G(7.4f, -7, 1.4f), 1, G(7.4f, 7, 1.4f), 1, Part.neon, Ink("22E6FF")); float beat = t * 5.2f;
                Thing(G(2, 4.4f, 3.9f), 1.1f, G(2, 9.6f, 3.9f), 1.1f, Part.paint, Ink("241E4A")); Thing(G(-0.6f, 7, 3.9f), 1.1f, G(4.6f, 7, 3.9f), 1.1f, Part.paint, Ink("241E4A"));
                for (int i = 0; i < 4; i++) { float a = i * PI / 2; bool lit = (int)beat % 4 == i; Dot(G(2 + 2.7f * cos(a), -7 + 2.7f * sin(a), 4), lit ? 1.7f : 1.5f, lit ? Part.neon : Part.paint, Ink(new[] { "FFD23F", "FF5A6E", "5BE37D", "4FB4FF" }[i])); }
                // Points for every good move: little plus signs that float up.
                for (int i = 0; i < 3; i++) { float q = frac(t / 1.5f + i / 3f), big = 3 * smooth(q * 5) * (1 - smooth((q - 0.6f) / 0.4f)); if (big < 0.3f) continue; V3 p = Stand(new V3(42, (i - 1) * 13 + 2 * sin(t * 3 + i), 16 + 34 * q)); float col = Ink(new[] { "22E6FF", "FF4FA8", "FFD23F" }[i]); Thing(p - Right * big * toyK, 0.3f * big, p + Right * big * toyK, 0.3f * big, Part.neon, col); Thing(p - Upright * big * toyK, 0.3f * big, p + Upright * big * toyK, 0.3f * big, Part.neon, col); }
                break;
            }
            case Plaything.hoverboard:
            {
                // Under the paws, wherever those are. Every few seconds it flips over once in the air.
                float turn = Toys.Flip(t); Board(Stand(new V3(1, 0, max(4.5f, pose.lift - 6.5f - 7 * sin(clamp01(turn) * PI)))), turn * 2 * PI, 32);
                break;
            }
            case Plaything.ufo:
            {
                // A tiny visitor that takes the animal along for a moment, and brings it back.
                float beam = Toys.Beam(t), k = toyK; V3 up = (Z + X * (0.10f * sin(t * 2.3f)) + Y * (0.12f * sin(t * 1.7f))).Unit;
                Plate(c - up * 4 * k, 8, c, 18, Part.shine, Ink("AEB9CC"), 0.8f); Plate(c, 18, c + up * 5 * k, 9.5f, Part.shine, Ink("E3E9F3"), 0.8f);
                for (int i = 0; i < 8; i++) { float a = i * PI / 4 + t * 1.3f; Dot(c + (X * cos(a) + Y * sin(a)) * 16.6f * k - up * 0.4f * k, 1.5f, Part.neon, Ink(i % 2 == 0 ? "FF4FA8" : "FFD23F")); }
                V3 head = c + up * 9.5f * k; Dot(head, 4.9f, Part.paint, Ink("8BE86A")); foreach (float y in Sides) { Dot(head + Viewer * 4.2f * k + Right * y * 2 * k + Z * 0.5f * k, 1.5f, Part.paint, Ink("14231A")); Thing(head + Z * 3.4f * k + Right * y * 1.6f * k, 0.7f, head + Z * 7 * k + Right * y * (2.7f + 0.4f * sin(t * 7 + y)) * k, 1.1f, Part.paint, Ink("8BE86A")); }
                Dot(c + up * 7.5f * k, 9.6f, Part.glass, Ink("9CF0FF"));
                if (beam > 0.03f) { V3 low = new V3(c.x, c.y, 0.6f); Plate(low, 27 * beam, c - up * 4.5f * k, 7.5f * beam, Part.glass, Ink("A6FF8E"), 0.1f); }
                break;
            }
            case Plaything.star:
            {
                // A small magic companion that circles the animal, with a tail of light. Now and then it bursts and is born again.
                float burst = Toys.Burst(t), k = 1 - smooth(burst * 6) + smooth((burst - 0.75f) / 0.25f);
                foreach (var (i, r, col) in new[] { (1, 3.1f, "FF7AC8"), (2, 2.6f, "B48CFF"), (3, 2, "6FD8FF"), (4, 1.4f, "9CFFE0") }) Dot(Stand(toy.At(t - i * 0.10f - 0.04f).p), r * k, Part.neon, Ink(col));
                if (k > 0.05f) { Star(c, 12.5f * k, 0.25f * sin(t * 3), Part.paint, Ink("FFD84A")); foreach (float y in Sides) Dot(c + Viewer * 5.8f * k * toyK + Right * y * 2.5f * k * toyK, 1.25f * k, Part.paint, Ink("4A3210")); }
                if (burst > 0) for (int i = 0; i < 7; i++) { float a = i * 2 * PI / 7, far = 30 * (1 - (1 - burst) * (1 - burst)); Dot(c + (Right * cos(a) + Upright * sin(a)) * far * toyK, 2.4f * (1 - burst), Part.neon, Ink(i % 2 == 0 ? "FFD84A" : "FF7AC8")); }
                break;
            }
            case Plaything.sword:
            {
                // A blade of light in the right paw, in the colour of the character's power. Fast swings leave a trail.
                V3 hand = World(pose.fr + new V3(2, 0, 1)); float a = Toys.Swing(t), k = toyK, light = Ink(owner.accent); V3 Way(float q) { V3 d = Stand(new V3(0.42f, sin(q), cos(q)).Unit); return d; }
                V3 w = Way(a); float len = 37; if (hand.z + w.z * (len + 7) * k < 2 && w.z < 0) len = max(8, (hand.z - 2) / -w.z / k - 7);
                Thing(hand - w * 4 * k, 2.2f, hand + w * 5 * k, 2.4f, Part.shine, Ink("AEB6C6")); Plate(hand + w * 4.6f * k, 3.8f, hand + w * 6.2f * k, 3.8f, Part.shine, Ink("4A5268"), 0.5f); Thing(hand + w * 7.5f * k, 1.9f, hand + w * (7 + len) * k, 1.6f, Part.neon, light);
                V3 Tip(float q, out float n) { V3 d = Way(q); n = 6 + 37; if (d.z < 0) n = min(n, max(14, (hand.z - 2) / -d.z / k)); return hand + d * n * k; }
                float sweep = min(1.5f, abs(a - Toys.Swing(t - 0.07f))), way = a > Toys.Swing(t - 0.07f) ? 1 : -1; if (sweep > 0.08f) for (int i = 0; i < 7; i++) { V3 p = Tip(a - way * sweep * i / 7, out _), q = Tip(a - way * sweep * (i + 1) / 7, out _); float fat = 2.6f * min(1, sweep * 1.6f); Thing(p, fat * (1 - i / 7f), q, fat * (1 - (i + 1) / 7f) + 0.2f, Part.neon, light); }
                break;
            }
        }
    }

    /// A toy without an animal: for the tiles in the settings, and for characters that are pictures.
    public static RigFrame Alone(Kit kit, float t, float heading, Style s, Pose pose)
    {
        var r = new Rig(pose, heading) { toy = kit.toy, toyT = kit.toyT, toyK = kit.toyK, ride = kit.ride, rideK = kit.rideK, rolled = kit.rolled, lean = kit.lean, owner = s, time = t }; r.F = new V3(1, 0, 0); r.L = new V3(0, 1, 0); r.U = new V3(0, 0, 1); r.hs = 1.1f; r.Gear(); r.Vehicle();
        var u = new Uniforms { headC = new V4(120, 130, -999, 19), outline = Style.Vec(s.outline), fur = Style.Vec(s.fur), acc = Style.Vec(s.accessoryColor), glow = Style.Vec(s.accent) }; u.p1 = new V4(0, 3.4f * s.outlineWidth, 0, 1); u.p2.y = -1; u.p3 = new V4(0.17f, 0.7f, 0, 0); u.view.w = t; u.warp = kit.warp; u.mid = new V4(OriginX, OriginY + 38, 0, 0); r.o.u = u; return r.o;
    }
}
