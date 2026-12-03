import "jsr:@supabase/functions-js/edge-runtime.d.ts";
import { authenticateRequest, corsHeaders, jsonResponse } from "../_shared/edgeAuth.ts";

/**
 * Permanently deletes the authenticated player's cloud account and associated user data
 * (analytics events explicitly deleted, all other user tables cascade via auth.users FK).
 */
Deno.serve(async (req: Request) => {
  if (req.method === "OPTIONS") {
    return new Response("ok", { headers: corsHeaders });
  }

  if (req.method !== "POST" && req.method !== "DELETE") {
    return jsonResponse({ error: "Method not allowed." }, 405);
  }

  const auth = await authenticateRequest(req);
  if (!auth.ok) {
    return auth.response;
  }

  const userId = auth.ctx.user.id;

  const { error: analyticsErr } = await auth.ctx.supabaseAdmin
    .from("analytics_events")
    .delete()
    .eq("user_id", userId);

  if (analyticsErr) {
    return jsonResponse(
      { deleted: false, error: `Failed to purge analytics data: ${analyticsErr.message}` },
      500,
    );
  }

  const { error: deleteErr } = await auth.ctx.supabaseAdmin.auth.admin.deleteUser(userId);
  if (deleteErr) {
    return jsonResponse(
      { deleted: false, error: `Failed to delete auth user: ${deleteErr.message}` },
      500,
    );
  }

  return jsonResponse({ deleted: true, userId }, 200);
});
