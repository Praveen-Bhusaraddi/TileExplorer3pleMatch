import { createClient, type SupabaseClient, type User } from "npm:@supabase/supabase-js@2";

export const corsHeaders: Record<string, string> = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Headers": "authorization, x-client-info, apikey, content-type",
  "Access-Control-Allow-Methods": "POST, OPTIONS",
};

export interface AuthenticatedContext {
  user: User;
  supabaseAdmin: SupabaseClient;
}

function resolveKey(jsonEnvName: string, legacyEnvName: string): string {
  const rawJson = Deno.env.get(jsonEnvName);
  if (rawJson) {
    try {
      const parsed = JSON.parse(rawJson) as Record<string, string>;
      const candidate = parsed?.default;
      if (typeof candidate === "string" && candidate.length > 0) {
        if (candidate.startsWith("sb_") || candidate.includes(".")) {
          return candidate;
        }
        const indirect = Deno.env.get(candidate);
        if (indirect && indirect.length > 0) {
          return indirect;
        }
        return candidate;
      }
    } catch {
      // Fall back to legacy environment variable.
    }
  }

  return Deno.env.get(legacyEnvName) ?? "";
}

export function jsonResponse(payload: unknown, status = 200): Response {
  return new Response(JSON.stringify(payload), {
    status,
    headers: {
      ...corsHeaders,
      "Content-Type": "application/json",
    },
  });
}

export async function authenticateRequest(
  req: Request,
): Promise<{ ok: true; ctx: AuthenticatedContext } | { ok: false; response: Response }> {
  const supabaseUrl = Deno.env.get("SUPABASE_URL") ?? "";
  const publishableKey = resolveKey("SUPABASE_PUBLISHABLE_KEYS", "SUPABASE_ANON_KEY");
  const secretKey = resolveKey("SUPABASE_SECRET_KEYS", "SUPABASE_SERVICE_ROLE_KEY");

  if (!supabaseUrl || !publishableKey || !secretKey) {
    return {
      ok: false,
      response: jsonResponse({ error: "Server environment misconfigured." }, 500),
    };
  }

  const authHeader = req.headers.get("Authorization") ?? "";
  const token = authHeader.replace(/^Bearer\s+/i, "").trim();
  if (!token) {
    return {
      ok: false,
      response: jsonResponse({ error: "Missing Bearer JWT." }, 401),
    };
  }

  const supabaseUserClient = createClient(supabaseUrl, publishableKey, {
    auth: { persistSession: false, autoRefreshToken: false },
  });

  const { data, error } = await supabaseUserClient.auth.getUser(token);
  if (error || !data?.user) {
    return {
      ok: false,
      response: jsonResponse({ error: "Invalid or expired user JWT." }, 401),
    };
  }

  const supabaseAdmin = createClient(supabaseUrl, secretKey, {
    auth: { persistSession: false, autoRefreshToken: false },
  });

  return {
    ok: true,
    ctx: { user: data.user, supabaseAdmin },
  };
}
