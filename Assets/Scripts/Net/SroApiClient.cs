using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Elsaidy.Sro.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Elsaidy.Sro.Net
{
    [Serializable]
    public class RegisterRequest
    {
        public string userId;
        public string password;
        public string email;
        public int questionId;
        public string answer;
    }

    [Serializable]
    public class RegisterResponse
    {
        public bool ok;
        public int accountId;
        public string userId;
        public string error;
        public string message;
    }

    [Serializable]
    public class LoginRequest
    {
        public string userId;
        public string password;
        public bool remember;
    }

    [Serializable]
    public class SessionRequest
    {
        public string sessionToken;
    }

    [Serializable]
    public class AccountSummary
    {
        public int id;
        public string userId;
        public string email;
    }

    [Serializable]
    public class AuthResponse
    {
        public string token;
        public string sessionToken;
        public AccountSummary account;
        public string error;
        public string message;
    }

    [Serializable]
    public class CharacterSummary
    {
        public string id;
        public string name;
        public int level;
        public string style;
        public string race;
        public string gender;
        public int hp;
        public int mp;
        public long gold;
        public int region;
        public float x;
        public float z;
        public float y;
        public string zone;
    }

    [Serializable]
    public class CharacterListResponse
    {
        public CharacterSummary[] characters;
        public string error;
        public string message;
    }

    [Serializable]
    public class EnterCharacterResponse
    {
        public string wsUrl;
        public string ticket;
        public string error;
        public string message;
    }

    [Serializable]
    public class CreateCharacterRequest
    {
        public string name;
        public string style;
        public string armorClass;
        public string weapon;
    }

    [Serializable]
    public class CreateCharacterResponse
    {
        public string id;
        public string name;
        public string error;
        public string message;
    }

    [Serializable]
    public class DeleteCharacterRequest
    {
        public string confirmName;
    }

    [Serializable]
    public class ServerStatusResponse
    {
        public int online;
        public string status;
    }

    [Serializable]
    public class SecurityQuestion
    {
        public int id;
        public string text;
    }

    [Serializable]
    public class SecurityQuestionsResponse
    {
        public SecurityQuestion[] questions;
    }

    [Serializable]
    public class ApiErrorEnvelope
    {
        public string error;
        public string message;
    }

    /// <summary>
    /// REST client for https://hag.elsaidy.org/api/v1/*.
    /// </summary>
    public class SroApiClient : MonoBehaviour
    {
        private const string SessionTokenPrefKey = "elsaidy_session_token";
        private const int RequestTimeoutSeconds = 15;

        public string AccessToken { get; private set; }
        public string SessionToken { get; private set; }
        public AccountSummary CurrentAccount { get; private set; }
        public List<CharacterSummary> Characters { get; } = new List<CharacterSummary>();

        public bool HasSavedSession => !string.IsNullOrEmpty(GetSavedSessionToken());

        private void Awake()
        {
            SessionToken = PlayerPrefs.GetString(SessionTokenPrefKey, string.Empty);
        }

        public string GetSavedSessionToken()
        {
            if (string.IsNullOrEmpty(SessionToken))
                SessionToken = PlayerPrefs.GetString(SessionTokenPrefKey, string.Empty);
            return SessionToken;
        }

        public void ClearAuth()
        {
            AccessToken = null;
            SessionToken = null;
            CurrentAccount = null;
            Characters.Clear();
            PlayerPrefs.DeleteKey(SessionTokenPrefKey);
            PlayerPrefs.Save();
        }

        public void GetServerStatus(Action<bool, ServerStatusResponse, string> callback)
        {
            StartCoroutine(SendRequest("GET", ProtocolConfig.PathStatus, null, false, (ok, body, err) =>
            {
                if (!ok) { callback?.Invoke(false, null, err); return; }
                var dto = SafeFromJson<ServerStatusResponse>(body);
                callback?.Invoke(dto != null, dto, dto == null ? "Invalid status response" : null);
            }));
        }

        public void GetSecurityQuestions(Action<bool, SecurityQuestion[], string> callback)
        {
            StartCoroutine(SendRequest("GET", ProtocolConfig.PathSecurityQuestions, null, false, (ok, body, err) =>
            {
                if (!ok) { callback?.Invoke(false, null, err); return; }
                var dto = SafeFromJson<SecurityQuestionsResponse>(body);
                callback?.Invoke(dto?.questions != null, dto?.questions ?? Array.Empty<SecurityQuestion>(), dto == null ? "Invalid questions response" : null);
            }));
        }

        public void Register(string userId, string password, string email, int questionId, string answer, Action<bool, RegisterResponse, string> callback)
        {
            var payload = new RegisterRequest
            {
                userId = userId?.Trim(),
                password = password,
                email = email?.Trim(),
                questionId = questionId,
                answer = answer?.Trim()
            };
            string json = JsonUtility.ToJson(payload);

            StartCoroutine(SendRequest("POST", ProtocolConfig.PathRegister, json, false, (ok, body, err) =>
            {
                if (!ok) { callback?.Invoke(false, null, err); return; }
                var dto = SafeFromJson<RegisterResponse>(body);
                callback?.Invoke(dto != null && dto.ok, dto, dto == null ? "Invalid register response" : null);
            }));
        }

        public void Login(string userId, string password, bool remember, Action<bool, AuthResponse, string> callback)
        {
            var payload = new LoginRequest
            {
                userId = userId?.Trim(),
                password = password,
                remember = remember
            };
            string json = JsonUtility.ToJson(payload);

            StartCoroutine(SendRequest("POST", ProtocolConfig.PathLogin, json, false, (ok, body, err) =>
            {
                if (!ok) { callback?.Invoke(false, null, err); return; }
                var dto = SafeFromJson<AuthResponse>(body);
                if (dto == null || string.IsNullOrEmpty(dto.token))
                {
                    callback?.Invoke(false, null, "Missing access token in login response");
                    return;
                }

                AccessToken = dto.token;
                CurrentAccount = dto.account;
                if (remember && !string.IsNullOrEmpty(dto.sessionToken))
                {
                    SessionToken = dto.sessionToken;
                    PlayerPrefs.SetString(SessionTokenPrefKey, SessionToken);
                    PlayerPrefs.Save();
                }
                else if (!remember)
                {
                    SessionToken = null;
                    PlayerPrefs.DeleteKey(SessionTokenPrefKey);
                    PlayerPrefs.Save();
                }

                callback?.Invoke(true, dto, null);
            }));
        }

        public void RefreshSession(string savedToken, Action<bool, AuthResponse, string> callback)
        {
            string tokenToUse = string.IsNullOrEmpty(savedToken) ? GetSavedSessionToken() : savedToken;
            if (string.IsNullOrEmpty(tokenToUse))
            {
                callback?.Invoke(false, null, "No saved session token");
                return;
            }

            string json = JsonUtility.ToJson(new SessionRequest { sessionToken = tokenToUse });
            StartCoroutine(SendRequest("POST", ProtocolConfig.PathSession, json, false, (ok, body, err) =>
            {
                if (!ok)
                {
                    ClearAuth();
                    callback?.Invoke(false, null, err);
                    return;
                }

                var dto = SafeFromJson<AuthResponse>(body);
                if (dto == null || string.IsNullOrEmpty(dto.token))
                {
                    ClearAuth();
                    callback?.Invoke(false, null, "Invalid session response");
                    return;
                }

                AccessToken = dto.token;
                CurrentAccount = dto.account;
                if (!string.IsNullOrEmpty(dto.sessionToken))
                {
                    SessionToken = dto.sessionToken;
                    PlayerPrefs.SetString(SessionTokenPrefKey, SessionToken);
                    PlayerPrefs.Save();
                }
                callback?.Invoke(true, dto, null);
            }));
        }

        public void Logout(Action<bool> callback = null)
        {
            string json = JsonUtility.ToJson(new SessionRequest { sessionToken = GetSavedSessionToken() ?? string.Empty });
            StartCoroutine(SendRequest("POST", ProtocolConfig.PathLogout, json, !string.IsNullOrEmpty(AccessToken), (ok, _, __) =>
            {
                ClearAuth();
                callback?.Invoke(ok);
            }));
        }

        public void ListCharacters(Action<bool, List<CharacterSummary>, string> callback)
        {
            StartCoroutine(SendRequest("GET", ProtocolConfig.PathCharacters, null, true, (ok, body, err) =>
            {
                if (!ok) { callback?.Invoke(false, null, err); return; }
                var dto = SafeFromJson<CharacterListResponse>(body);
                Characters.Clear();
                if (dto?.characters != null)
                    Characters.AddRange(dto.characters);

                callback?.Invoke(true, Characters, null);
            }));
        }

        public void EnterCharacter(string charId, Action<bool, EnterCharacterResponse, string> callback)
        {
            if (string.IsNullOrEmpty(charId))
            {
                callback?.Invoke(false, null, "Character ID is empty");
                return;
            }

            StartCoroutine(SendRequest("POST", ProtocolConfig.EnterCharacterPath(charId), "{}", true, (ok, body, err) =>
            {
                if (!ok) { callback?.Invoke(false, null, err); return; }
                var dto = SafeFromJson<EnterCharacterResponse>(body);
                if (dto == null || string.IsNullOrEmpty(dto.ticket))
                {
                    callback?.Invoke(false, null, "Missing WS ticket in enter response");
                    return;
                }
                if (string.IsNullOrEmpty(dto.wsUrl))
                    dto.wsUrl = ProtocolConfig.DefaultWsUrl;

                callback?.Invoke(true, dto, null);
            }));
        }

        public void CreateCharacter(string name, string style, string armorClass, string weapon, Action<bool, CreateCharacterResponse, string> callback)
        {
            var payload = new CreateCharacterRequest
            {
                name = name?.Trim(),
                style = style,
                armorClass = armorClass,
                weapon = weapon
            };
            string json = JsonUtility.ToJson(payload);

            StartCoroutine(SendRequest("POST", ProtocolConfig.PathCharacters, json, true, (ok, body, err) =>
            {
                if (!ok) { callback?.Invoke(false, null, err); return; }
                var dto = SafeFromJson<CreateCharacterResponse>(body);
                callback?.Invoke(true, dto, null);
            }));
        }

        public void DeleteCharacter(string charId, string confirmName, Action<bool, string> callback)
        {
            if (string.IsNullOrEmpty(charId))
            {
                callback?.Invoke(false, "Character ID is empty");
                return;
            }

            string path = $"{ProtocolConfig.PathCharacters}/{UnityWebRequest.EscapeURL(charId)}";
            string json = JsonUtility.ToJson(new DeleteCharacterRequest { confirmName = confirmName?.Trim() });
            StartCoroutine(SendRequest("DELETE", path, json, true, (ok, _, err) =>
            {
                callback?.Invoke(ok, err);
            }));
        }

        private IEnumerator SendRequest(string method, string path, string jsonBody, bool requiresAuth, Action<bool, string, string> callback)
        {
            string url = ProtocolConfig.BaseUrl.TrimEnd('/') + path;
            using (var req = new UnityWebRequest(url, method))
            {
                req.timeout = RequestTimeoutSeconds;
                req.downloadHandler = new DownloadHandlerBuffer();

                if (!string.IsNullOrEmpty(jsonBody))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
                    req.uploadHandler = new UploadHandlerRaw(bytes);
                    req.SetRequestHeader("Content-Type", "application/json");
                }

                if (requiresAuth && !string.IsNullOrEmpty(AccessToken))
                {
                    req.SetRequestHeader("Authorization", "Bearer " + AccessToken);
                }

                req.SetRequestHeader("Accept", "application/json");

                yield return req.SendWebRequest();

                string body = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
                if (req.result == UnityWebRequest.Result.Success && req.responseCode >= 200 && req.responseCode < 300)
                {
                    callback?.Invoke(true, body, null);
                    yield break;
                }

                string errorMsg = ParseErrorMessage(req, body);
                Debug.LogWarning($"[SroApiClient] {method} {path} failed ({req.responseCode}): {errorMsg}");
                callback?.Invoke(false, body, errorMsg);
            }
        }

        private static string ParseErrorMessage(UnityWebRequest req, string body)
        {
            if (!string.IsNullOrEmpty(body))
            {
                var err = SafeFromJson<ApiErrorEnvelope>(body);
                if (err != null)
                {
                    if (!string.IsNullOrEmpty(err.message) && !string.IsNullOrEmpty(err.error))
                        return $"{err.error}: {err.message}";
                    if (!string.IsNullOrEmpty(err.message))
                        return err.message;
                    if (!string.IsNullOrEmpty(err.error))
                        return err.error;
                }
            }
            return !string.IsNullOrEmpty(req.error) ? req.error : $"HTTP {req.responseCode}";
        }

        private static T SafeFromJson<T>(string json) where T : class
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SroApiClient] JSON parse error for {typeof(T).Name}: {ex.Message}");
                return null;
            }
        }
    }
}
