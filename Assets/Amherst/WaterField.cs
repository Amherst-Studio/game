using UnityEngine;

namespace Amherst
{
    internal sealed class WaterField
    {
        public const int N = 129;
        public const float Dx = .125f;
        const int Size = N * N, Last = N - 1;
        public readonly float[] h = new float[Size], depth = new float[Size];
        public readonly Vector2[] flow = new Vector2[Size];
        public readonly bool[] solid = new bool[Size];
        public Vector2 origin;

        // Disturbance velocities across east and south faces, in m/s.
        readonly Vector2[] v = new Vector2[Size], advV = new Vector2[Size];
        readonly float[] advH = new float[Size], d = new float[Size];
        readonly float[] head = new float[Size];
        float phase;

        // Step rewrites its scratch arrays. Only live state crosses the job boundary.
        internal void CopyWater140(WaterField source,bool terrain){
            origin=source.origin;phase=source.phase;
            System.Array.Copy(source.h,h,Size);
            System.Array.Copy(source.v,v,Size);
            if(!terrain)return;
            System.Array.Copy(source.depth,depth,Size);
            System.Array.Copy(source.flow,flow,Size);
            System.Array.Copy(source.solid,solid,Size);
        }

        public void Rest()
        {
            System.Array.Clear(h, 0, Size);
            System.Array.Clear(v, 0, Size);
        }

        public void Shift(Vector2 newOrigin)
        {
            Vector2 delta = (newOrigin - origin) / Dx;
            origin = newOrigin;
            if (delta.x == 0 && delta.y == 0) return;
            if (Mathf.Abs(delta.x) > Last || Mathf.Abs(delta.y) > Last)
            {
                Rest();
                return;
            }
            // Sample from the old window, including sub-cell shifts.
            for (int y = 0, i = 0; y < N; ++y)
            for (int x = 0; x < N; ++x, ++i)
            {
                float a = x + delta.x, b = y + delta.y;
                if (a < 0 || b < 0 || a > Last || b > Last)
                {
                    advH[i] = 0;
                    advV[i] = default;
                    continue;
                }
                int j = (int)a + N * (int)b;
                if (a == (int)a && b == (int)b) { advH[i] = h[j]; advV[i] = v[j]; continue; }
                int r = a < Last ? 1 : 0, s = b < Last ? N : 0;
                a -= (int)a;
                b -= (int)b;
                advH[i] = Blend(j, r, s, a, b);
                advV[i] = (v[j] * (1-a) + v[j+r] * a) * (1-b)
                        + (v[j+s] * (1-a) + v[j+r+s] * a) * b;
            }
            System.Array.Copy(advH, h, Size);
            System.Array.Copy(advV, v, Size);
        }

        float Blend(int i, int r, int s, float a, float b) =>
            (h[i] * (1-a) + h[i+r] * a) * (1-b) + (h[i+s] * (1-a) + h[i+r+s] * a) * b;

        public float Sample(Vector2 p)
        {
            Vector2 q = (p - origin) / Dx;
            float edge = Mathf.Min(Mathf.Min(q.x, Last-q.x), Mathf.Min(q.y, Last-q.y));
            if (edge <= 0) return 0;
            float t = Mathf.Min(1f, edge * (Dx / 1.5f));
            return t*t*(3-2*t) * Blend((int)q.x + N*(int)q.y, 1, N, q.x-(int)q.x, q.y-(int)q.y);
        }

        bool Wet(int i) => depth[i] > 0 && !solid[i];
        static float Limit(float z) => Mathf.Clamp(z, -.12f, .12f);

        bool ClearPath(int cx, int cy, int x, int y)
        {
            int steps = Mathf.Max(Mathf.Abs(x-cx), Mathf.Abs(y-cy));
            for (int j = 1; j < steps; ++j)
            {
                int a = cx + Mathf.RoundToInt((x-cx)*j / (float)steps);
                int b = cy + Mathf.RoundToInt((y-cy)*j / (float)steps);
                if (!Wet(a+b*N)) return false;
            }
            return true;
        }

        // Transfer a little water from the trailing side of each shin to its
        // leading edge between footfalls. Scale by travel so a pause is quiet.
        public void Push(Vector2 point, Vector2 delta)
        {
            Vector2 q = (point - origin) / Dx;
            int cx = Mathf.RoundToInt(q.x), cy = Mathf.RoundToInt(q.y);
            if (cx < 3 || cy < 3 || cx >= Last-2 || cy >= Last-2 || !Wet(cx+cy*N)) return;
            var travel = Vector2.ClampMagnitude(delta, .14f);
            for (int y = cy-2; y <= cy+2; y++)
            for (int x = cx-2; x <= cx+2; x++)
            {
                int i = x + y*N;
                if (!Wet(i)) continue;
                var offset = new Vector2(x-q.x, y-q.y);
                float taper = Mathf.Max(0, 1-offset.sqrMagnitude*.16f);
                h[i] = Limit(h[i] + .43f*Vector2.Dot(offset, travel)*taper*taper);
            }
        }

        // Interior cells have a west and north face in the staggered grid.
        public Vector2 Current(int i) => flow[i] + .5f * new Vector2(
            v[i].x + v[i-1].x, v[i].y + v[i-N].y);

        public bool Kick(ref Vector2 point, Vector2 direction, float power)
        {
            Vector2 q = (point - origin) / Dx;
            int cx = Mathf.RoundToInt(q.x), cy = Mathf.RoundToInt(q.y);
            if (power <= 0 || cx < 1 || cx >= Last || cy < 1 || cy >= Last || solid[cx+cy*N]) return false;
            // The exact contact can be wet while its nearest grid node is on land.
            // Search only the other corners of this cell, never across a barrier.
            if (!Wet(cx+cy*N))
            {
                int x0 = (int)q.x, y0 = (int)q.y;
                float nearest = 2;
                for (int y = y0; y <= y0+1; ++y)
                for (int x = x0; x <= x0+1; ++x)
                {
                    float dist = (new Vector2(x,y)-q).sqrMagnitude;
                    if (dist >= nearest || !Wet(x+y*N)) continue;
                    cx = x; cy = y; nearest = dist;
                }
                if (nearest == 2) return false;
                q = new Vector2(cx,cy);
                // The spray and the surface need the same wet contact at the shore.
                point = origin + q*Dx;
            }
            Vector2 f = direction.sqrMagnitude > .0001f ? direction.normalized : Vector2.right;
            float amp = .036f + .037f * Mathf.Clamp01(power);
            for (int y = Mathf.Max(1, cy-6); y <= Mathf.Min(Last-1, cy+6); ++y)
            for (int x = Mathf.Max(1, cx-6); x <= Mathf.Min(Last-1, cx+6); ++x)
            {
                int i = x + N*y;
                if (!Wet(i)) continue;
                Vector2 r = new Vector2(x-q.x, y-q.y) * Dx;
                float along = Vector2.Dot(r, f) / .49f;
                float side = (r.y*f.x - r.x*f.y) / .232f;
                float t = Mathf.Abs(side);
                if (t >= 2 || Mathf.Abs(along) >= 1 || !ClearPath(cx, cy, x, y)) continue;
                // A trough between two volume-balanced crests. Gravity drives recoil.
                float shape = t < 1 ? t*t*(3-2*t)-1 : 3*(t-1)*(2-t);
                float w = 1 - along*along;
                h[i] = Limit(h[i] + amp*w*w*shape);
                v[i] += new Vector2(-f.y, f.x) * (amp*w*w*side*(2-t));
            }
            return true;
        }

        // Apply head at the upstream face and alternating transverse forcing in the lee.
        void Obstacle(int i, int x, int y, ref Vector2 u, ref float z, ref Vector2 velocity, float dt)
        {
            Vector2 n = new Vector2((solid[i+1]?1:0) - (solid[i-1]?1:0),
                                    (solid[i+N]?1:0) - (solid[i-N]?1:0));
            bool corner = n.sqrMagnitude == 0;
            // Diagonals resolve which way to turn along a stepped outline.
            int nw = solid[i-N-1]?1:0, ne = solid[i-N+1]?1:0;
            int sw = solid[i+N-1]?1:0, se = solid[i+N+1]?1:0;
            n += new Vector2(ne+se-nw-sw, sw+se-nw-ne) * .35f;
            float nn = n.sqrMagnitude;
            if (nn == 0) return;
            n /= Mathf.Sqrt(nn);
            float normal = Vector2.Dot(u, n);
            float drive = Mathf.Min(1, Mathf.Abs(normal)) * (corner ? .45f : 1);
            if (normal > 0)
            {
                // Stagnation head balances pressure, avoiding a perpetual outward jet.
                head[i] = .045f*drive;
                z += (.078f*drive - z) * (12*dt*drive);
                u -= n * (corner ? .45f*normal : normal);
            }
            else if (normal < 0)
            {
                float a = phase + (origin.x+x*Dx)*.37f + (origin.y+y*Dx)*.51f;
                a -= Mathf.Floor(a);
                float shed = 1 - 4*Mathf.Abs(a-.5f);
                z += ((.047f*shed-.022f)*drive - z) * (14*dt*drive);
                velocity += new Vector2(-n.y, n.x) * (dt*drive*shed*2.4f);
            }
        }

        static float Face(float depthThere, float velocity, float gradient)
        {
            if (depthThere <= 0) return 0;
            return Mathf.Clamp(velocity + gradient, -1.5f, 1.5f);
        }

        public void Step(float dt)
        {
            if (dt <= 0) return;
            // Cap effective depth for a gravity-wave Courant number <= 0.37 at 60 Hz.
            dt = Mathf.Min(dt, 1f/60);
            float k = dt / Dx;
            phase += .93f*dt;
            if (phase >= 1) phase -= 1;
            for (int i = 0; i < Size; ++i)
            {
                d[i] = Wet(i) ? Mathf.Min(depth[i], .75f) : 0;
                if (d[i] == 0 || i < N || i >= Size-N || i%N == 0 || i%N == Last)
                {
                    h[i] = advH[i] = d[i] = 0;
                    v[i] = advV[i] = default;
                }
            }

            // Convex upwind transport. Reflect the height stencil at banks and piers.
            for (int y = 1; y < Last; ++y)
            for (int x = 1, i = y*N+1; x < Last; ++x, ++i)
            {
                if (d[i] == 0) continue;
                Vector2 u = flow[i], velocity = v[i];
                float z = h[i];
                head[i] = 0;
                if (solid[i-1] || solid[i+1] || solid[i-N] || solid[i+N] ||
                    solid[i-N-1] || solid[i-N+1] || solid[i+N-1] || solid[i+N+1])
                    Obstacle(i, x, y, ref u, ref z, ref velocity, dt);
                int a = u.x < 0 ? i+1 : i-1, b = u.y < 0 ? i+N : i-N;
                float wx = d[a] > 0 ? Mathf.Abs(u.x)*k : 0;
                float wy = d[b] > 0 ? Mathf.Abs(u.y)*k : 0;
                // Limit transport to 0.32 cells per step even in fast channels.
                float scale = wx+wy > .32f ? .32f / (wx+wy) : 1;
                wx *= scale;
                wy *= scale;
                float rim = Mathf.Max(0, 10 - Mathf.Min(Mathf.Min(x, Last-x), Mathf.Min(y, Last-y)));
                float damp = 1 - dt*(1.15f + .2f*rim*rim);
                advH[i] = damp*(z*(1-wx-wy) + wx*h[a] + wy*h[b]) - head[i];
                // Bottom drag at shallows and abrupt changes in water column.
                float shallow = Mathf.Min(d[i], Mathf.Min(d[i+1], d[i+N]));
                shallow = Mathf.Min(shallow, Mathf.Min(d[i-1], d[i-N]));
                float drag = 1 - dt * Mathf.Max(0, 7 - 24*shallow);
                advV[i] = drag*damp*(velocity*(1-wx-wy) + wx*v[a] + wy*v[b]);
            }

            // Symplectic shallow-water update. Closed faces have zero normal flux.
            for (int i = N+1; i < Size-N-1; ++i)
            {
                if (d[i] == 0) continue;
                v[i].x = Face(d[i+1], advV[i].x, 9.81f*k*(advH[i]-advH[i+1]));
                v[i].y = Face(d[i+N], advV[i].y, 9.81f*k*(advH[i]-advH[i+N]));
            }
            for (int i = N+1; i < Size-N-1; ++i)
            {
                if (d[i] == 0) continue;
                float div = Mathf.Min(d[i], d[i+1])*v[i].x - Mathf.Min(d[i], d[i-1])*v[i-1].x
                          + Mathf.Min(d[i], d[i+N])*v[i].y - Mathf.Min(d[i], d[i-N])*v[i-N].y;
                h[i] = Limit(advH[i] + head[i] - k*div);
            }
        }
    }
}
