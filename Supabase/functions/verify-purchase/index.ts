import "jsr:@supabase/functions-js/edge-runtime.d.ts";
import { authenticateRequest, corsHeaders, jsonResponse } from "../_shared/edgeAuth.ts";

interface VerifyPurchaseBody {
  store?: string;
  productId?: string;
  storeTransactionId?: string;
  purchaseToken?: string;
  isSandboxReceipt?: boolean;
}

const KNOWN_PRODUCTS = new Set([
  "coins_500",
  "coins_1500",
  "coins_4000",
  "coins_10000",
  "booster_pack",
  "ad_free_lifetime",
  "tile_explorer_premium_monthly",
  "tile_explorer_premium_yearly",
]);

/**
 * Verifies store purchases strictly on the server before granting items or entitlements.
 * Production store validation requires store credentials configured as Supabase secrets:
 * - GOOGLE_PLAY_SERVICE_ACCOUNT_JSON (Google Play Developer API purchases.products/subscriptions)
 * - APPLE_APP_STORE_SHARED_SECRET / APPLE_SERVER_API_KEY (App Store Server API)
 * Explicit sandbox testing may set ALLOW_SANDBOX_TEST_RECEIPTS=true for sandbox_* test IDs ONLY.
 */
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

  let body: VerifyPurchaseBody;
  try {
    body = await req.json();
  } catch {
    return jsonResponse({ error: "Invalid JSON payload." }, 400);
  }

  const store = typeof body.store === "string" ? body.store.trim() : "";
  const productId = typeof body.productId === "string" ? body.productId.trim() : "";
  const storeTransactionId = typeof body.storeTransactionId === "string" ? body.storeTransactionId.trim() : "";
  const purchaseToken = typeof body.purchaseToken === "string" ? body.purchaseToken.trim() : "";

  if (store !== "google_play" && store !== "apple_app_store") {
    return jsonResponse({ error: "store must be 'google_play' or 'apple_app_store'." }, 400);
  }
  if (!KNOWN_PRODUCTS.has(productId)) {
    return jsonResponse({ error: "Unknown productId." }, 400);
  }
  if (storeTransactionId.length < 4 || storeTransactionId.length > 160) {
    return jsonResponse({ error: "storeTransactionId must be between 4 and 160 characters." }, 400);
  }
  if (purchaseToken.length < 4) {
    return jsonResponse({ error: "purchaseToken is required." }, 400);
  }

  const allowSandbox = (Deno.env.get("ALLOW_SANDBOX_TEST_RECEIPTS") ?? "").toLowerCase() === "true";
  const isSandboxReceipt = Boolean(body.isSandboxReceipt) && storeTransactionId.startsWith("sandbox_");

  if (isSandboxReceipt && allowSandbox) {
    const { data, error } = await auth.ctx.supabaseAdmin.rpc("server_verify_store_purchase", {
      p_user_id: auth.ctx.user.id,
      p_store: store,
      p_product_id: productId,
      p_store_transaction_id: storeTransactionId,
      p_verification_mode: "sandbox_test",
      p_valid_until: null,
      p_metadata: { sandbox: true },
    });

    if (error) {
      return jsonResponse({ error: error.message }, 400);
    }

    return jsonResponse({ ...data, mode: "sandbox_test" }, 200);
  }

  // Production store verification gate: refuse unverified client claims unless store credentials exist
  const hasPlayCreds = Boolean(Deno.env.get("GOOGLE_PLAY_SERVICE_ACCOUNT_JSON"));
  const hasAppleCreds = Boolean(Deno.env.get("APPLE_SERVER_API_KEY") || Deno.env.get("APPLE_APP_STORE_SHARED_SECRET"));

  if ((store === "google_play" && !hasPlayCreds) || (store === "apple_app_store" && !hasAppleCreds)) {
    return jsonResponse(
      {
        verified: false,
        error: "store_verification_not_configured",
        message: "Server-side Google Play / Apple App Store verification credentials are not configured in Supabase secrets.",
      },
      503,
    );
  }

  return jsonResponse(
    {
      verified: false,
      error: "store_api_adapter_pending_external_credentials",
      message: "Deploy signed Google Play / App Store API verification logic with store credentials before live checkout.",
    },
    501,
  );
});
