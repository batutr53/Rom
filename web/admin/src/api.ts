export type AuthResponse = {
  userId: string;
  email: string;
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
};

export type LicenseKeyListItem = {
  id: string;
  keyId: string;
  plan: string;
  status: string;
  generatedAtUtc: string;
  activatedAtUtc?: string | null;
  activatedByUserId?: string | null;
  activatedLicenseId?: string | null;
  notes?: string | null;
  batchId?: string | null;
};

export type LicenseListItem = {
  id: string;
  userId: string;
  licenseType: string;
  plan: string;
  status: string;
  startsAtUtc: string;
  expiresAtUtc: string;
  unlimitedClientsUntilUtc?: string | null;
  maxDevices: number;
};

export type AuditLogListItem = {
  id: string;
  userId?: string | null;
  deviceId?: string | null;
  licenseId?: string | null;
  eventType: string;
  severity: string;
  message: string;
  createdAtUtc: string;
};

export type TrialClaimListItem = {
  id: string;
  deviceFingerprintHash: string;
  ipHash: string;
  licenseId: string;
  userId?: string | null;
  deviceId: string;
  claimedAtUtc: string;
  expiresAtUtc: string;
  appVersion: string;
};

const API_URL = (import.meta.env.VITE_LICENSE_API_URL ?? "http://localhost:5276").replace(/\/$/, "");

const WEB_ADMIN_PUBLIC_KEY = `-----BEGIN PUBLIC KEY-----
MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEurM3eQF2tFc9TK6eJ+3N1XoR3d0r
Uci44GTQk5sbj9JOjrI2cfAv6oU/ZZm+ZmE9Dh2n0vMi+cvTuq4/2XjYFw==
-----END PUBLIC KEY-----`;

async function request<T>(path: string, options: RequestInit = {}, token?: string): Promise<T> {
  const response = await fetch(`${API_URL}${path}`, {
    ...options,
    headers: {
      "Content-Type": "application/json",
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...options.headers
    }
  });

  const text = await response.text();
  const body = text ? JSON.parse(text) : null;

  if (!response.ok) {
    const message = body?.message ?? body?.error ?? `${response.status} ${response.statusText}`;
    throw new Error(message);
  }

  return body as T;
}

export const api = {
  baseUrl: API_URL,

  login(email: string, password: string) {
    return request<AuthResponse>("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({
        email,
        password,
        deviceFingerprintHash: "8a6c8f7ab2f6f8f2e823ec0e9f5af03f4d6f9a9974f04cc1a11af4b6fc3d2194",
        devicePublicKeyPem: WEB_ADMIN_PUBLIC_KEY
      })
    });
  },

  generateKeys(token: string, plan: string, count: number, notes: string) {
    return request<{ batchId: string; keys: string[] }>("/api/admin/license-keys/generate", {
      method: "POST",
      body: JSON.stringify({ plan, count, notes: notes || null })
    }, token);
  },

  keys(token: string) {
    return request<LicenseKeyListItem[]>("/api/admin/license-keys", {}, token);
  },

  licenses(token: string) {
    return request<LicenseListItem[]>("/api/admin/licenses", {}, token);
  },

  auditLogs(token: string) {
    return request<AuditLogListItem[]>("/api/admin/audit-logs", {}, token);
  },

  trialClaims(token: string) {
    return request<TrialClaimListItem[]>("/api/admin/trial-claims", {}, token);
  },

  revokeKey(token: string, id: string, reason: string) {
    return request<void>(`/api/admin/license-keys/${id}/revoke`, {
      method: "POST",
      body: JSON.stringify({ reason })
    }, token);
  },

  revokeLicense(token: string, id: string, reason: string) {
    return request<void>(`/api/admin/licenses/${id}/revoke`, {
      method: "POST",
      body: JSON.stringify({ reason })
    }, token);
  },

  resetDevice(token: string, id: string, reason: string) {
    return request<void>(`/api/admin/licenses/${id}/reset-device`, {
      method: "POST",
      body: JSON.stringify({ reason })
    }, token);
  }
};
