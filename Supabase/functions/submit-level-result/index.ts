import "jsr:@supabase/functions-js/edge-runtime.d.ts";
import { authenticateRequest, corsHeaders, jsonResponse } from "../_shared/edgeAuth.ts";

interface SubmitLevelBody {
  levelNumber?: number;
  starsEarned?: number;
  moveCount?: number;
  idempotencyKey?: string;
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

  let body: SubmitLevelBody;
  try {
    body = await req.json();
  } catch {
    return jsonResponse({ error: "Invalid JSON payload." }, 400);
  }

  const levelNumber = Number(body.levelNumber);
  const starsEarned = Number(body.starsEarned);
  const moveCount = Number(body.moveCount);
  const idempotencyKey = typeof body.idempotencyKey === "string" ? body.idempotencyKey.trim() : "";

  if (!Number.isInteger(levelNumber) || levelNumber < 1 || levelNumber > 30) {
    return jsonResponse({ error: "levelNumber must be an integer between 1 and 30." }, 400);
  }
  if (!Number.isInteger(starsEarned) || starsEarned < 1 || starsEarned > 3) {
    return jsonResponse({ error: "starsEarned must be an integer between 1 and 3." }, 400);
  }
  if (!Number.isInteger(moveCount) || moveCount < 1) {
    return jsonResponse({ error: "moveCount must be a positive integer." }, 400);
  }
  if (idempotencyKey.length < 8 || idempotencyKey.length > 120) {
    return jsonResponse({ error: "idempotencyKey must be between 8 and 120 characters." }, 400);
  }

  const { data, error } = await auth.ctx.supabaseAdmin.rpc("server_submit_level_result", {
    p_user_id: auth.ctx.user.id,
    p_level_number: levelNumber,
    p_stars_earned: starsEarned,
    p_move_count: moveCount,
    p_idempotency_key: idempotencyKey,
  });

  if (error) {
    return jsonResponse({ error: error.message }, 400);
  }

  return jsonResponse(data, 200);
});
