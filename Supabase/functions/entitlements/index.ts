import "jsr:@supabase/functions-js/edge-runtime.d.ts";
import { authenticateRequest, corsHeaders, jsonResponse } from "../_shared/edgeAuth.ts";

Deno.serve(async (req: Request) => {
  if (req.method === "OPTIONS") {
    return new Response("ok", { headers: corsHeaders });
  }

  if (req.method !== "POST" && req.method !== "GET") {
    return jsonResponse({ error: "Method not allowed." }, 405);
  }

  const auth = await authenticateRequest(req);
  if (!auth.ok) {
    return auth.response;
  }

  const { data, error } = await auth.ctx.supabaseAdmin.rpc("server_get_monetization_state", {
    p_user_id: auth.ctx.user.id,
  });

  if (error) {
    return jsonResponse({ error: error.message }, 400);
  }

  return jsonResponse(data, 200);
});
