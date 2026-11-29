import "jsr:@supabase/functions-js/edge-runtime.d.ts";
import { authenticateRequest, corsHeaders, jsonResponse } from "../_shared/edgeAuth.ts";

interface GrantRewardBody {
  activity?: string;
  idempotencyKey?: string;
  metadata?: Record<string, unknown>;
}

const ALLOWED_ACTIVITIES = new Set([
  "first_daily_victory",
  "daily_challenge",
  "milestone_bonus",
  "rewarded_ad_coins",
  "rewarded_ad_hint",
]);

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

  let body: GrantRewardBody;
  try {
    body = await req.json();
  } catch {
    return jsonResponse({ error: "Invalid JSON payload." }, 400);
  }

  const activity = typeof body.activity === "string" ? body.activity.trim() : "";
  const idempotencyKey = typeof body.idempotencyKey === "string" ? body.idempotencyKey.trim() : "";

  if (!ALLOWED_ACTIVITIES.has(activity)) {
    return jsonResponse({ error: "Unsupported or server-gated reward activity." }, 400);
  }
  if (idempotencyKey.length < 8 || idempotencyKey.length > 120) {
    return jsonResponse({ error: "idempotencyKey must be between 8 and 120 characters." }, 400);
  }

  const { data, error } = await auth.ctx.supabaseAdmin.rpc("server_grant_game_reward", {
    p_user_id: auth.ctx.user.id,
    p_activity: activity,
    p_idempotency_key: idempotencyKey,
    p_metadata: body.metadata ?? {},
  });

  if (error) {
    return jsonResponse({ error: error.message }, 400);
  }

  return jsonResponse(data, 200);
});
