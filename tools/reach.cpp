// Which places can Fisola reach with a given set of abilities? Used by build_world.py to check every map.
// It walks through all states of (position, vertical speed, jumps left) with the player's real jump numbers, rounded either
// up ("generous": used to prove that a place CANNOT be reached) or down ("careful": used to prove that it CAN be, comfortably).
// Build: g++ -O2 -o reach reach.cpp     Usage: reach <in> <out>   (formats: see run_reach in build_world.py)
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <vector>
using namespace std;
typedef uint64_t u64;
enum { T = 16, HX = 5, HY = 11, VMIN = -16, NV = 30, NS = 3 + NV * 4 };
enum { SWIM = 0, GROUND = 1, CLING = 2 };
struct Rect { int x0, y0, x1, y1; };
int W, H, top_, generous, fountain, wall, DX, NX, NY;
vector<uint8_t> g, freeAt, deadly;
vector<uint16_t> up, down, dup, ddown;
vector<u64> seen;
int VJ, VD, VF, VS, SURF;

inline int P(int x, int y) { return y * NX + x; }
inline uint8_t tile(int px, int py) {           // py from the top of the zone
    if (px < 0 || px >= W * T || py >= H * T) return 1;
    if (py < 0) return 0;
    return g[(py / T) * W + px / T];
}
inline int air(int v, int d, int f) { return 3 + ((v - VMIN) * 2 + d) * 2 + f; }

struct Search {
    vector<u64> &mark; vector<u64> queue; size_t head = 0;
    vector<uint8_t> *restGood = nullptr; bool foundGood = false;
    Search(vector<u64> &m) : mark(m) {}
    inline void push(int x, int y, int s) {
        if (deadly[P(x, y)]) return;
        u64 i = (u64)P(x, y) * NS + s;
        u64 b = 1ull << (i & 63);
        if (mark[i >> 6] & b) return;
        mark[i >> 6] |= b;
        queue.push_back(i);
        if (restGood && s <= GROUND && (*restGood)[P(x, y)]) foundGood = true;
    }
    // y is in px from the top of the zone; the sea starts below y = sea
    void land_or(int x, int y, int v, int d, int f, int sea) {
        if (y > sea) push(x, y, SWIM); else push(x, y, air(v, d, f));
    }
    void step(int sea) {
        u64 i = queue[head++];
        int s = i % NS, p = i / NS, x = p % NX, y = p / NX;
        if (s == SWIM) {
            int here = tile(x * DX, y);
            for (int k = 0; k < 4; k++) {
                int nx = x + (k == 0) - (k == 1), ny = y;
                if (nx < 0 || nx >= NX) continue;
                if (k == 2) ny = y - min(4, (int)up[P(x, y)]);
                if (k == 3) ny = y + min(4, (int)down[P(x, y)]);
                if (ny <= sea) ny = sea + 1;
                if (!freeAt[P(nx, ny)]) continue;
                int there = tile(nx * DX, ny);
                bool against = false;       // currents: 10 right, 11 left, 12 up, 13 down; no way against them
                for (int c : {here, there}) if (c >= 10 && c <= 13 && (c - 10 ^ 1) == k) against = true;
                if (!against) push(nx, ny, SWIM);
            }
            if (y - sea <= SURF) push(x, y, air(VS, 1, 1));
            return;
        }
        if (s == GROUND) {
            for (int d : {-1, 1}) {
                int nx = x + d;
                if (nx < 0 || nx >= NX) continue;
                if (!freeAt[P(nx, y)]) { if (wall) push(x, y, CLING); continue; }
                if (down[P(nx, y)] == 0) push(nx, y, GROUND);
                else { push(nx, y, air(0, 1, 1)); if (generous) push(nx, y, air(VJ, 1, 1)); }
            }
            push(x, y, air(VJ, 1, 1));
            return;
        }
        if (s == CLING) {
            push(x, y, air(VJ, 1, 1)); push(x, y, air(0, 1, 1));
            for (int d : {-3, 3}) {
                int ny = y + (d < 0 ? -min(3, (int)up[P(x, y)]) : min(3, (int)down[P(x, y)]));
                if (ny > sea) { push(x, ny, SWIM); continue; }
                bool touch = (x > 0 && !freeAt[P(x - 1, ny)]) || (x + 1 < NX && !freeAt[P(x + 1, ny)]);
                if (touch) push(x, ny, CLING); else push(x, ny, air(-6, 1, 1));
            }
            return;
        }
        int q = s - 3, f = q & 1, d = q >> 1 & 1, v = (q >> 2) + VMIN;
        if (d) push(x, y, air(VD, 0, f));
        else if (f && fountain) push(x, y, air(VF, 0, 0));
        int move = generous ? v : v + 1, nv = min(v + 1, 13);
        for (int k = -1; k <= 1; k++) {
            int nx = x + k;
            if (nx < 0 || nx >= NX) continue;
            if (!freeAt[P(nx, y)]) { if (wall && y <= sea) push(x, y, CLING); continue; }
            if (deadly[P(nx, y)]) continue;
            int c = P(nx, y);
            if (move < 0) {
                int n = min(-move, (int)up[c]);
                if (dup[c] <= n) continue;
                land_or(nx, y - n, n < -move ? 0 : nv, d, f, sea);
            } else {
                int n = min(move, (int)down[c]);
                if (ddown[c] <= n) continue;
                if (n < move && y + n <= sea) push(nx, y + n, GROUND);
                else land_or(nx, y + n, nv, d, f, sea);
            }
        }
    }
};

template <class V> void rd(FILE *f, V *p, size_t n) { if (fread(p, sizeof(V), n, f) != n) { puts("short input"); exit(2); } }

int main(int c, char **a) {
    FILE *f = fopen(a[1], "rb");
    int h[10]; rd(f, h, 10);
    W = h[0]; H = h[1]; top_ = h[2]; generous = h[3]; fountain = h[4]; wall = h[5];
    int nStart = h[6], nSpike = h[7], nGoal = h[8];
    int sea = -top_ * T;
    g.resize(W * H); rd(f, g.data(), g.size());
    vector<int> st(nStart * 2), go(nGoal * 2); rd(f, st.data(), st.size());
    vector<Rect> sp(nSpike); rd(f, sp.data(), sp.size());
    rd(f, go.data(), go.size()); fclose(f);
    DX = generous ? 5 : 4; NX = W * T / DX; NY = H * T;
    VJ = generous ? -10 : -9; VD = generous ? -9 : -8; VF = generous ? -15 : -14; VS = generous ? -11 : -10; SURF = generous ? 11 : 8;
    size_t N = (size_t)NX * NY;
    // solid tiles under each column, then the body box
    freeAt.assign(N, 0); deadly.assign(N, 0); up.assign(N, 0); down.assign(N, 0); dup.assign(N, 999); ddown.assign(N, 999);
    vector<int> run(NX, 0);
    for (int x = 0; x < NX; x++) {
        int l = x * DX - HX, r = x * DX + HX - 1, clear = 1000;
        for (int y = 0; y < NY + HY; y++) {
            bool s = l < 0 || r >= W * T || tile(l, y) == 1 || tile(r, y) == 1;
            clear = s ? 0 : clear + 1;
            int cy = y - HY + 1;
            if (cy >= 0 && cy < NY) freeAt[P(x, cy)] = clear >= 2 * HY;
        }
    }
    int pad = generous ? -1000 : 3;             // the generous player may walk through spikes
    if (generous) sp.clear();
    for (auto &r : sp)
        for (int y = max(0, r.y0 - pad - HY); y < min(NY, r.y1 + pad + HY); y++)
            for (int x = max(0, (r.x0 - pad - HX) / DX); x < NX && x * DX < r.x1 + pad + HX; x++)
                if (x * DX > r.x0 - pad - HX) deadly[P(x, y)] = 1;
    for (int x = 0; x < NX; x++) {
        for (int y = 0; y < NY; y++) {
            int p = P(x, y);
            up[p] = y && freeAt[P(x, y - 1)] ? up[P(x, y - 1)] + 1 : 0;
            dup[p] = deadly[p] ? 0 : y ? min(999, dup[P(x, y - 1)] + 1) : 999;
        }
        for (int y = NY - 1; y >= 0; y--) {
            int p = P(x, y);
            down[p] = y + 1 < NY && freeAt[P(x, y + 1)] ? down[P(x, y + 1)] + 1 : 0;
            ddown[p] = deadly[p] ? 0 : y + 1 < NY ? min(999, ddown[P(x, y + 1)] + 1) : 999;
        }
    }
    seen.assign(N * NS / 64 + 1, 0);
    Search s(seen);
    auto put = [&](Search &q, int px, int py) {
        int x = px / DX, y = py;
        for (int k : {0, 1, -1, 2, -2}) if (x + k >= 0 && x + k < NX && freeAt[P(x + k, y)]) { q.push(x + k, y, y > sea ? SWIM : air(0, 1, 1)); return; }
        printf("BADSTART %d %d\n", px / T, py / T + top_);
    };
    for (int i = 0; i < nStart; i++) put(s, st[i * 2], st[i * 2 + 1]);
    while (s.head < s.queue.size()) s.step(sea);
    vector<uint8_t> out(N, 0);
    for (u64 i : s.queue) { int k = i % NS; out[i / NS] |= 1 | (k == GROUND ? 2 : k == SWIM ? 4 : 0); }

    if (nGoal) {                                // is there a way back to a save point from everywhere?
        vector<uint8_t> good(N, 0);
        vector<int> label(N, -1); vector<vector<int>> parts;
        auto flow = [&](int p) { return (out[p] & 4) && tile(p % NX * DX, p / NX) >= 10; };
        for (size_t p = 0; p < N; p++) {
            if (label[p] >= 0 || !(out[p] & 6) || flow(p)) continue;
            int id = parts.size(); parts.push_back({(int)p}); label[p] = id;
            for (size_t k = 0; k < parts[id].size(); k++) {
                int q = parts[id][k], x = q % NX, y = q / NX;
                auto add = [&](int nx, int ny) {
                    if (nx < 0 || nx >= NX || ny < 0 || ny >= NY) return;
                    int r = P(nx, ny);
                    if (label[r] < 0 && ((out[r] & 6) & (out[q] & 6)) && !flow(r)) { label[r] = id; parts[id].push_back(r); }
                };
                add(x - 1, y); add(x + 1, y);
                if (out[q] & 4) for (int d : {-4, -3, -2, -1, 1, 2, 3, 4}) add(x, y + d);
            }
        }
        vector<char> ok(parts.size(), 0);
        for (int i = 0; i < nGoal; i++) for (int dy = -20; dy <= 20; dy++) for (int k = -3; k <= 3; k++) {
            int x = go[i * 2] / DX + k, y = go[i * 2 + 1] + dy;
            if (x >= 0 && x < NX && y >= 0 && y < NY && label[P(x, y)] >= 0) ok[label[P(x, y)]] = 1;
        }
        for (size_t i = 0; i < parts.size(); i++) if (ok[i]) for (int p : parts[i]) good[p] = 1;
        vector<u64> mark(seen.size(), 0);
        for (bool changed = true; changed;) {
            changed = false;
            for (size_t i = 0; i < parts.size(); i++) {
                if (ok[i]) continue;
                Search q(mark); q.restGood = &good;
                for (int p : parts[i]) q.push(p % NX, p / NX, out[p] & 4 ? SWIM : GROUND);
                while (!q.foundGood && q.head < q.queue.size()) q.step(sea);
                for (u64 z : q.queue) mark[z >> 6] = 0;
                if (q.foundGood) { ok[i] = 1; changed = true; for (int p : parts[i]) good[p] = 1; }
            }
        }
        for (size_t i = 0; i < parts.size(); i++) if (!ok[i])
            printf("TRAP %d %d %zu\n", parts[i][0] % NX * DX / T, parts[i][0] / NX / T + top_, parts[i].size());
    }
    FILE *o = fopen(a[2], "wb"); fwrite(out.data(), 1, N, o); fclose(o);
    printf("STATES %zu\n", s.queue.size());
}
