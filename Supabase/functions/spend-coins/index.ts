import "jsr:@supabase/functions-js/edge-runtime.d.ts";
import { authenticateRequest, corsHeaders, jsonResponse } from "../_shared/edgeAuth.ts";

interface SpendCoinsBody {
  amount?: number;
  reason?: string;
  idempotencyKey?: string;
  metadata?: Record<string, unknown>;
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

  let body: SpendCoinsBody;
  try {
    body = await req.json();
  } catch {
    return jsonResponse({ error: "Invalid JSON payload." }, 400);
  }

  const amount = Number(body.amount);
  const reason = typeof body.reason === "string" ? body.reason.trim() : "";
  const idempotencyKey = typeof body.idempotencyKey === "string" ? body.idempotencyKey.trim() : "";

  if (!Number.isInteger(amount) || amount < 1 || amount > 10000) {
    return jsonResponse({ error: "amount must be an integer between 1 and 10000." }, 400);
  }
  if (reason.length < 1 || reason.length > 80) {
    return jsonResponse({ error: "reason must be 1 to 80 characters." }, 400);
  }
  if (idempotencyKey.length < 8 || idempotencyKey.length > 120) {
    return jsonResponse({ error: "idempotencyKey must be between 8 and 120 characters." }, 400);
  }

  const { data, error } = await auth.ctx.supabaseAdmin.rpc("server_spend_coins", {
    p_user_id: auth.ctx.user.id,
    p_amount: amount,
    p_reason: reason,
    p_idempotency_key: idempotencyKey,
    p_metadata: body.metadata ?? {},
  });

  if (error) {
    return jsonResponse({ error: error.message }, 400);
  }

  const status = data?.success === false && data?.error === "insufficient_coins" ? 409 : 200;
  return jsonResponse(data, status);
});
