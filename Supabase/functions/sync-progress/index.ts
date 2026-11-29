import "jsr:@supabase/functions-js/edge-runtime.d.ts";
import { authenticateRequest, corsHeaders, jsonResponse } from "../_shared/edgeAuth.ts";

interface SyncRecordInput {
  levelNumber?: number;
  starsEarned?: number;
  bestMoves?: number;
}

interface SyncProgressBody {
  highestUnlockedLevel?: number;
  records?: SyncRecordInput[];
}

Deno.serve(async (req: Request) => {
  if (req.method === "OPTIONS") {
    return new Response("ok", { headers: corsHeaders });
  }

  if (req.method !== "POST") {
    return jsonResponse({ error: "Method not allowed." }, 405);
  }

  const auth = await authenticateRequest(req);
  if (!auth.ok) {
    return auth.response;
  }

  let body: SyncProgressBody;
  try {
    body = await req.json();
  } catch {
    return jsonResponse({ error: "Invalid JSON payload." }, 400);
  }

  const highestUnlocked = Number.isInteger(body.highestUnlockedLevel)
    ? Math.max(1, Math.min(30, Number(body.highestUnlockedLevel)))
    : 1;
  const records = Array.isArray(body.records) ? body.records.slice(0, 60) : [];

  const { data, error } = await auth.ctx.supabaseAdmin.rpc("server_sync_progress", {
    p_user_id: auth.ctx.user.id,
    p_highest_unlocked_level: highestUnlocked,
    p_records: records,
  });

  if (error) {
    return jsonResponse({ error: error.message }, 400);
  }

  return jsonResponse(data, 200);
});
