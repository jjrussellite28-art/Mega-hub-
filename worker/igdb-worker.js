// Mega Hub + game info service (Cloudflare Worker, free plan).
// Keeps the Twitch Client ID/Secret as Worker secrets (TWITCH_CLIENT_ID, TWITCH_CLIENT_SECRET). Nothing secret is in this file.
// POST /lookup  body: {"names":["Game one","Game two"]}  (up to 20 names)  ->  {"results":{"Game one":{...}|null}}
// Answers are cached for 30 days so IGDB is asked as little as possible.

const DAY = 86400;

async function token(env, ctx) {
  const key = new Request("https://cache.local/twitch-token");
  const hit = await caches.default.match(key);
  if (hit) return (await hit.json()).access_token;
  const r = await fetch("https://id.twitch.tv/oauth2/token?client_id=" + encodeURIComponent(env.TWITCH_CLIENT_ID) +
    "&client_secret=" + encodeURIComponent(env.TWITCH_CLIENT_SECRET) + "&grant_type=client_credentials", { method: "POST" });
  if (!r.ok) throw new Error("twitch " + r.status);
  const j = await r.json();
  const ttl = Math.max(60, (j.expires_in || 3600) - 300);
  ctx.waitUntil(caches.default.put(key, new Response(JSON.stringify({ access_token: j.access_token }), { headers: { "Cache-Control": "max-age=" + ttl } })));
  return j.access_token;
}

const img = (id, size) => id ? "https://images.igdb.com/igdb/image/upload/t_" + size + "/" + id + ".jpg" : null;

// the artwork that is closest to a true 16:9 shape (biggest size), or null
function wide(list) {
  let best = null, score = 1e9;
  for (const a of list || []) {
    if (!a.width || !a.height) continue;
    const r = a.width / a.height;
    if (r < 1.65 || r > 1.9) continue;
    const sc = Math.abs(r - 16 / 9) * 1000 - a.width / 100;
    if (sc < score) { score = sc; best = a; }
  }
  return best ? img(best.image_id, "original") : null;
}

async function one(name, env, ctx) {
  const key = new Request("https://cache.local/game3/" + encodeURIComponent(name.toLowerCase()));
  const hit = await caches.default.match(key);
  if (hit) return await hit.json();
  const t = await token(env, ctx);
  const safe = name.replace(/["\\]/g, " ");
  const fields = "fields name,summary,first_release_date,total_rating_count,genres.name,involved_companies.developer,involved_companies.publisher,involved_companies.company.name,artworks.image_id,artworks.width,artworks.height,screenshots.image_id,cover.image_id,videos.video_id;";
  const q = async body => {
    const r = await fetch("https://api.igdb.com/v4/games", {
      method: "POST",
      headers: { "Client-ID": env.TWITCH_CLIENT_ID, "Authorization": "Bearer " + t, "Accept": "application/json" },
      body,
    });
    if (!r.ok) throw new Error("igdb " + r.status);
    return await r.json();
  };
  const pop = g => g.total_rating_count || 0;
  // 1) exact name (any letter case), most popular first; 2) otherwise a search, take the most popular of the first 8
  let a = await q(fields + ' where name ~ "' + safe + '"; sort total_rating_count desc; limit 5;');
  if (!a.length) {
    a = await q('search "' + safe + '"; ' + fields + ' limit 8;');
    a.sort((x, y) => pop(y) - pop(x));
  }
  let out = null;
  if (a.length) {
    const d = a[0], ic = d.involved_companies || [];
    const co = f => ic.filter(c => c[f]).map(c => c.company && c.company.name).filter(Boolean).join(", ") || null;
    out = {
      name: d.name, summary: d.summary || null,
      released: d.first_release_date || null,
      genres: (d.genres || []).map(g => g.name).join(", ") || null,
      developer: co("developer"), publisher: co("publisher"),
      cover: img(d.cover && d.cover.image_id, "cover_big"),
      artwork: img(d.artworks && d.artworks[0] && d.artworks[0].image_id, "1080p"),
      wide: wide(d.artworks),
      screenshot: img(d.screenshots && d.screenshots[0] && d.screenshots[0].image_id, "1080p"),
      trailer: d.videos && d.videos[0] ? "https://www.youtube.com/watch?v=" + d.videos[0].video_id : null,
    };
  }
  ctx.waitUntil(caches.default.put(key, new Response(JSON.stringify(out), { headers: { "Cache-Control": "max-age=" + (out ? 30 * DAY : DAY) } })));
  return out;
}

export default {
  async fetch(req, env, ctx) {
    const url = new URL(req.url);
    const cors = { "Access-Control-Allow-Origin": "*", "Content-Type": "application/json" };
    if (req.method === "OPTIONS") return new Response(null, { headers: { ...cors, "Access-Control-Allow-Methods": "POST", "Access-Control-Allow-Headers": "Content-Type" } });
    if (url.pathname !== "/lookup" || req.method !== "POST") return new Response(JSON.stringify({ ok: true, service: "mega-hub-plus-game-info" }), { headers: cors });
    let body;
    try { body = await req.json(); } catch { return new Response('{"error":"bad json"}', { status: 400, headers: cors }); }
    const names = (Array.isArray(body.names) ? body.names : []).map(n => String(n).trim().slice(0, 100)).filter(Boolean).slice(0, 20);
    const results = {};
    for (const n of names) {
      try { results[n] = await one(n, env, ctx); } catch (e) { results[n] = null; }
    }
    return new Response(JSON.stringify({ results }), { headers: cors });
  },
};
