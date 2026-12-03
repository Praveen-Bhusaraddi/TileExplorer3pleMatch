using System;
using System.Threading.Tasks;
using TileExplorer.Persistence;
using UnityEngine;

namespace TileExplorer.Backend
{
    public readonly struct AuthResult
    {
        public bool Success { get; }
        public bool RequiresEmailConfirmation { get; }
        public string ErrorMessage { get; }
        public CloudSessionSnapshot Session { get; }

        public AuthResult(bool success, bool requiresEmailConfirmation, string errorMessage, CloudSessionSnapshot session)
        {
            Success = success;
            RequiresEmailConfirmation = requiresEmailConfirmation;
            ErrorMessage = errorMessage ?? string.Empty;
            Session = session;
        }
    }

    public interface ISupabaseAuthService
    {
        CloudSessionSnapshot CurrentSession { get; }
        bool IsSignedIn { get; }

        Task<AuthResult> SignInAnonymouslyAsync();
        Task<AuthResult> SignUpWithEmailAsync(string email, string password);
        Task<AuthResult> SignInWithEmailAsync(string email, string password);
        Task<AuthResult> LinkEmailToGuestAsync(string email, string password);
        Task<bool> RefreshSessionIfNeededAsync(int leewaySeconds = 60);
        Task<AuthResult> DeleteAccountAsync();
        Task SignOutAsync();
    }

    [Serializable]
    internal sealed class GoTrueCredentialsRequest
    {
        public string email;
        public string password;
    }

    [Serializable]
    internal sealed class GoTrueRefreshRequest
    {
        public string refresh_token;
    }

    [Serializable]
    internal sealed class GoTrueUserPayload
    {
        public string id;
        public string email;
        public bool is_anonymous;
    }

    [Serializable]
    internal sealed class GoTrueAuthResponse
    {
        public string access_token;
        public string refresh_token;
        public long expires_in;
        public long expires_at;
        public GoTrueUserPayload user;

        // Direct user fields when endpoints (e.g., PUT /auth/v1/user or confirmation-pending signup) return user at root
        public string id;
        public string email;
        public bool is_anonymous;
    }

    /// <summary>
    /// Lightweight Supabase GoTrue client over IHttpTransport with local session persistence.
    /// Supports guest (anonymous) sessions, email/password sign-up/sign-in, guest->email upgrade, and JWT refresh.
    /// </summary>
    public sealed class SupabaseAuthService : ISupabaseAuthService
    {
        private readonly SupabaseBackendClient client;
        private readonly ILocalSaveService localSave;

        public CloudSessionSnapshot CurrentSession => localSave?.CloudSession;
        public bool IsSignedIn => CurrentSession != null && CurrentSession.HasSession;

        public SupabaseAuthService(
            SupabaseConfigSO config,
            ILocalSaveService localSaveService,
            IHttpTransport transport = null)
        {
            client = new SupabaseBackendClient(config, transport);
            localSave = localSaveService;
        }

        public async Task<AuthResult> SignInAnonymouslyAsync()
        {
            HttpResponseData response = await client.SendAsync("POST", "/auth/v1/signup", "{}");
            return HandleSessionResponse(response, "Guest sign-in failed.", expectImmediateSession: true);
        }

        public async Task<AuthResult> SignUpWithEmailAsync(string email, string password)
        {
            string validationError = ValidateEmailAndPassword(email, password);
            if (validationError != null)
            {
                return new AuthResult(false, false, validationError, CurrentSession);
            }

            string payload = JsonUtility.ToJson(new GoTrueCredentialsRequest
            {
                email = email.Trim(),
                password = password
            });

            HttpResponseData response = await client.SendAsync("POST", "/auth/v1/signup", payload);
            return HandleSessionResponse(response, "Account sign-up failed.", expectImmediateSession: false);
        }

        public async Task<AuthResult> SignInWithEmailAsync(string email, string password)
        {
            string validationError = ValidateEmailAndPassword(email, password);
            if (validationError != null)
            {
                return new AuthResult(false, false, validationError, CurrentSession);
            }

            string payload = JsonUtility.ToJson(new GoTrueCredentialsRequest
            {
                email = email.Trim(),
                password = password
            });

            HttpResponseData response = await client.SendAsync("POST", "/auth/v1/token?grant_type=password", payload);
            return HandleSessionResponse(response, "Email sign-in failed.", expectImmediateSession: true);
        }

        public async Task<AuthResult> LinkEmailToGuestAsync(string email, string password)
        {
            if (!IsSignedIn)
            {
                return new AuthResult(false, false, "Sign in as Guest first before linking an email.", CurrentSession);
            }

            string validationError = ValidateEmailAndPassword(email, password);
            if (validationError != null)
            {
                return new AuthResult(false, false, validationError, CurrentSession);
            }

            bool refreshed = await RefreshSessionIfNeededAsync();
            if (!refreshed && !IsSignedIn)
            {
                return new AuthResult(false, false, "Session expired. Please sign in again.", null);
            }

            string payload = JsonUtility.ToJson(new GoTrueCredentialsRequest
            {
                email = email.Trim(),
                password = password
            });

            HttpResponseData response = await client.SendAsync(
                "PUT",
                "/auth/v1/user",
                payload,
                bearerJwt: CurrentSession.accessToken);

            if (!response.IsSuccess)
            {
                return new AuthResult(
                    false,
                    false,
                    SupabaseBackendClient.ExtractErrorMessage(response, "Unable to link email to guest account."),
                    CurrentSession);
            }

            GoTrueAuthResponse parsed = ParseAuthResponse(response.Body);
            GoTrueUserPayload user = ExtractUser(parsed);
            CloudSessionSnapshot existing = CurrentSession;

            var updated = new CloudSessionSnapshot
            {
                userId = !string.IsNullOrEmpty(user?.id) ? user.id : existing.userId,
                email = !string.IsNullOrEmpty(user?.email) ? user.email : email.Trim(),
                isAnonymous = user != null ? user.is_anonymous : false,
                accessToken = !string.IsNullOrEmpty(parsed?.access_token) ? parsed.access_token : existing.accessToken,
                refreshToken = !string.IsNullOrEmpty(parsed?.refresh_token) ? parsed.refresh_token : existing.refreshToken,
                expiresAtUnixSeconds = ResolveExpiry(parsed, existing.expiresAtUnixSeconds)
            };

            localSave.SetCloudSession(updated);
            return new AuthResult(true, false, string.Empty, updated);
        }

        public async Task<bool> RefreshSessionIfNeededAsync(int leewaySeconds = 60)
        {
            CloudSessionSnapshot session = CurrentSession;
            if (session == null || !session.HasSession)
            {
                return false;
            }

            long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (session.expiresAtUnixSeconds > nowUnix + Math.Max(0, leewaySeconds))
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(session.refreshToken))
            {
                return session.expiresAtUnixSeconds <= 0 || session.expiresAtUnixSeconds > nowUnix;
            }

            string payload = JsonUtility.ToJson(new GoTrueRefreshRequest
            {
                refresh_token = session.refreshToken
            });

            HttpResponseData response = await client.SendAsync("POST", "/auth/v1/token?grant_type=refresh_token", payload);
            if (!response.IsSuccess)
            {
                // Transient network failures keep the local cached session so offline play never logs out
                if (!response.IsNetworkError && (response.StatusCode == 400 || response.StatusCode == 401))
                {
                    localSave.ClearCloudSession();
                }

                return false;
            }

            AuthResult refreshed = HandleSessionResponse(response, "Session refresh failed.", expectImmediateSession: true);
            return refreshed.Success;
        }

        public async Task<AuthResult> DeleteAccountAsync()
        {
            if (!IsSignedIn)
            {
                return new AuthResult(false, false, "Sign in first before deleting your cloud account.", CurrentSession);
            }

            bool refreshed = await RefreshSessionIfNeededAsync();
            if (!refreshed && !IsSignedIn)
            {
                return new AuthResult(false, false, "Session expired. Please sign in again.", null);
            }

            HttpResponseData response = await client.SendAsync(
                "POST",
                "/functions/v1/delete-account",
                "{}",
                bearerJwt: CurrentSession.accessToken);

            if (!response.IsSuccess)
            {
                return new AuthResult(
                    false,
                    false,
                    SupabaseBackendClient.ExtractErrorMessage(response, "Unable to delete cloud account."),
                    CurrentSession);
            }

            if (localSave != null)
            {
                localSave.ClearCloudSession();
                localSave.ResetProgress();
                localSave.SetDisplayName("Explorer");
            }

            return new AuthResult(true, false, string.Empty, CurrentSession);
        }

        public Task SignOutAsync()
        {
            localSave?.ClearCloudSession();
            return Task.CompletedTask;
        }

        private AuthResult HandleSessionResponse(
            HttpResponseData response,
            string fallbackError,
            bool expectImmediateSession)
        {
            if (!response.IsSuccess)
            {
                return new AuthResult(
                    false,
                    false,
                    SupabaseBackendClient.ExtractErrorMessage(response, fallbackError),
                    CurrentSession);
            }

            GoTrueAuthResponse parsed = ParseAuthResponse(response.Body);
            GoTrueUserPayload user = ExtractUser(parsed);

            if (parsed == null || string.IsNullOrEmpty(parsed.access_token))
            {
                if (!expectImmediateSession && user != null && !string.IsNullOrEmpty(user.id))
                {
                    return new AuthResult(
                        true,
                        requiresEmailConfirmation: true,
                        errorMessage: "Check your email inbox to confirm your account, then sign in.",
                        session: CurrentSession);
                }

                return new AuthResult(false, false, "Authentication response omitted an access token.", CurrentSession);
            }

            var snapshot = new CloudSessionSnapshot
            {
                userId = user != null ? user.id : string.Empty,
                email = user != null ? (user.email ?? string.Empty) : string.Empty,
                isAnonymous = user != null && user.is_anonymous,
                accessToken = parsed.access_token,
                refreshToken = parsed.refresh_token ?? string.Empty,
                expiresAtUnixSeconds = ResolveExpiry(parsed, 0)
            };

            if (!snapshot.HasSession)
            {
                return new AuthResult(false, false, "Authentication response omitted a valid user ID.", CurrentSession);
            }

            localSave.SetCloudSession(snapshot);
            return new AuthResult(true, false, string.Empty, snapshot);
        }

        private static string ValidateEmailAndPassword(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || email.IndexOf('@') <= 0)
            {
                return "Enter a valid email address.";
            }

            if (string.IsNullOrEmpty(password) || password.Length < 6)
            {
                return "Password must be at least 6 characters.";
            }

            return null;
        }

        private static GoTrueAuthResponse ParseAuthResponse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<GoTrueAuthResponse>(json);
            }
            catch
            {
                return null;
            }
        }

        private static GoTrueUserPayload ExtractUser(GoTrueAuthResponse response)
        {
            if (response == null)
            {
                return null;
            }

            if (response.user != null && !string.IsNullOrEmpty(response.user.id))
            {
                return response.user;
            }

            if (!string.IsNullOrEmpty(response.id))
            {
                return new GoTrueUserPayload
                {
                    id = response.id,
                    email = response.email,
                    is_anonymous = response.is_anonymous
                };
            }

            return null;
        }

        private static long ResolveExpiry(GoTrueAuthResponse parsed, long fallback)
        {
            if (parsed != null && parsed.expires_at > 0)
            {
                return parsed.expires_at;
            }

            if (parsed != null && parsed.expires_in > 0)
            {
                return DateTimeOffset.UtcNow.ToUnixTimeSeconds() + parsed.expires_in;
            }

            return fallback > 0 ? fallback : DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 3600;
        }
    }
}
