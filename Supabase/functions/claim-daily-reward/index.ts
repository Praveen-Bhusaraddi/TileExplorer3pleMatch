import "jsr:@supabase/functions-js/edge-runtime.d.ts";
import { authenticateRequest, corsHeaders, jsonResponse } from "../_shared/edgeAuth.ts";

interface ClaimDailyBody {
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

  let body: ClaimDailyBody = {};
  try {
    body = await req.json();
  } catch {
    body = {};
  }

  const idempotencyKey = typeof body.idempotencyKey === "string" ? body.idempotencyKey.trim() : "";

  const { data, error } = await auth.ctx.supabaseAdmin.rpc("server_claim_daily_reward", {
    p_user_id: auth.ctx.user.id,
    p_idempotency_key: idempotencyKey,
  });

  if (error) {
    return jsonResponse({ error: error.message }, 400);
  }

  return jsonResponse(data, 200);
});
