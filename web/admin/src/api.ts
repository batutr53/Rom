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
  createdAtUtc: string;
  revokedAtUtc?: string | null;
  revokeReason?: string | null;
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

export type AdminUserListItem = {
  id: string;
  email: string;
  isBlocked: boolean;
  createdAtUtc: string;
  lastLoginAtUtc?: string | null;
  activeLicenseCount: number;
  latestLicenseExpiresAtUtc?: string | null;
};

export type AdminDeviceListItem = {
  id: string;
  deviceName: string;
  osVersion: string;
  appVersion: string;
  deviceFingerprintHash: string;
  isBlocked: boolean;
  blockReason?: string | null;
  firstSeenAtUtc: string;
  lastSeenAtUtc: string;
};

export type AdminUserDetailResponse = {
  user: AdminUserListItem;
  licenses: LicenseListItem[];
  devices: AdminDeviceListItem[];
  auditLogs: AuditLogListItem[];
};

export type AdminSalesRecordListItem = {
  id: string;
  createdAtUtc: string;
  customerEmail: string;
  plan: string;
  amount: number;
  currency: string;
  channel: string;
  status: string;
  licenseKeyId?: string | null;
  licenseId?: string | null;
  paymentReference: string;
  deliveryStatus: string;
  deliveredAtUtc?: string | null;
  notes: string;
};

export type AdminSupportCaseListItem = {
  id: string;
  createdAtUtc: string;
  customerEmail: string;
  subject: string;
  status: string;
  priority: string;
  diagnosticsFileName?: string | null;
  userId?: string | null;
  licenseId?: string | null;
  notes: string;
};

export type AdminDiagnosticsSummaryResponse = {
  fileName: string;
  appVersion: string;
  os: string;
  machineName: string;
  profileName: string;
  gameModule: string;
  clientCount: number;
  enabledClientCount: number;
  targetBoundClientCount: number;
  recentErrorCount: number;
  healthScore: number;
  qaScore: number;
  qaWarnings: string[];
  performanceRecommendations: string[];
  recentErrors: string[];
  issues: string[];
  recommendations: string[];
  primaryCategory: string;
  severity: string;
  suggestedAction: string;
  customerReply: string;
};

const API_URL = (import.meta.env.VITE_LICENSE_API_URL ?? "http://localhost:5276").replace(/\/$/, "");

const WEB_ADMIN_PUBLIC_KEY = `-----BEGIN PUBLIC KEY-----
MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEurM3eQF2tFc9TK6eJ+3N1XoR3d0r
Uci44GTQk5sbj9JOjrI2cfAv6oU/ZZm+ZmE9Dh2n0vMi+cvTuq4/2XjYFw==
-----END PUBLIC KEY-----`;

export class ApiError extends Error {
  constructor(message: string, public readonly status: number) {
    super(message);
    this.name = "ApiError";
  }
}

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
  const body = parseBody(text);

  if (!response.ok) {
    const message = body?.message ?? body?.error ?? `${response.status} ${response.statusText}`;
    throw new ApiError(message, response.status);
  }

  return body as T;
}

async function upload<T>(path: string, formData: FormData, token: string): Promise<T> {
  const response = await fetch(`${API_URL}${path}`, {
    method: "POST",
    headers: {
      Authorization: `Bearer ${token}`
    },
    body: formData
  });

  const text = await response.text();
  const body = parseBody(text);

  if (!response.ok) {
    const message = body?.message ?? body?.error ?? `${response.status} ${response.statusText}`;
    throw new ApiError(message, response.status);
  }

  return body as T;
}

function parseBody(text: string): any {
  if (!text) {
    return null;
  }

  try {
    return JSON.parse(text);
  } catch {
    return { message: text };
  }
}

export const api = {
  baseUrl: API_URL,

  login(email: string, password: string) {
    const login = email.includes("@") ? email : `${email}@babemacro.local`;
    return request<AuthResponse>("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({
        email: login,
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

  users(token: string) {
    return request<AdminUserListItem[]>("/api/admin/users", {}, token);
  },

  userDetail(token: string, id: string) {
    return request<AdminUserDetailResponse>(`/api/admin/users/${id}`, {}, token);
  },

  createAdminUser(token: string, payload: { email: string; password: string; role?: string | null }) {
    return request<AdminUserListItem>("/api/admin/users/admins", {
      method: "POST",
      body: JSON.stringify(payload)
    }, token);
  },

  updateUserPassword(token: string, id: string, password: string) {
    return request<AdminUserListItem>(`/api/admin/users/${id}/password`, {
      method: "PUT",
      body: JSON.stringify({ password })
    }, token);
  },

  setUserBlocked(token: string, id: string, isBlocked: boolean, reason?: string | null) {
    return request<AdminUserListItem>(`/api/admin/users/${id}/block`, {
      method: "PUT",
      body: JSON.stringify({ isBlocked, reason: reason || null })
    }, token);
  },

  auditLogs(token: string) {
    return request<AuditLogListItem[]>("/api/admin/audit-logs", {}, token);
  },

  trialClaims(token: string) {
    return request<TrialClaimListItem[]>("/api/admin/trial-claims", {}, token);
  },

  salesRecords(token: string) {
    return request<AdminSalesRecordListItem[]>("/api/admin/operations/sales-records", {}, token);
  },

  supportCases(token: string) {
    return request<AdminSupportCaseListItem[]>("/api/admin/operations/support-cases", {}, token);
  },

  createSalesRecord(token: string, payload: {
    customerEmail: string;
    plan: string;
    amount: number;
    currency: string;
    channel: string;
    status: string;
    licenseKeyId?: string | null;
    licenseId?: string | null;
    paymentReference?: string | null;
    deliveryStatus?: string | null;
    notes?: string | null;
  }) {
    return request<AdminSalesRecordListItem>("/api/admin/operations/sales-records", {
      method: "POST",
      body: JSON.stringify(payload)
    }, token);
  },

  updateSalesRecord(token: string, id: string, payload: {
    status?: string | null;
    paymentReference?: string | null;
    deliveryStatus?: string | null;
    notes?: string | null;
  }) {
    return request<AdminSalesRecordListItem>(`/api/admin/operations/sales-records/${id}`, {
      method: "PUT",
      body: JSON.stringify(payload)
    }, token);
  },

  createSupportCase(token: string, payload: {
    customerEmail: string;
    subject: string;
    status: string;
    priority: string;
    diagnosticsFileName?: string | null;
    userId?: string | null;
    licenseId?: string | null;
    notes?: string | null;
  }) {
    return request<AdminSupportCaseListItem>("/api/admin/operations/support-cases", {
      method: "POST",
      body: JSON.stringify(payload)
    }, token);
  },

  updateSupportCase(token: string, id: string, payload: {
    status?: string | null;
    priority?: string | null;
    diagnosticsFileName?: string | null;
    notes?: string | null;
  }) {
    return request<AdminSupportCaseListItem>(`/api/admin/operations/support-cases/${id}`, {
      method: "PUT",
      body: JSON.stringify(payload)
    }, token);
  },

  diagnosticsSummary(token: string, file: File) {
    const formData = new FormData();
    formData.append("file", file);
    return upload<AdminDiagnosticsSummaryResponse>("/api/admin/operations/diagnostics/summary", formData, token);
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

  extendLicense(token: string, id: string, days: number, extendUnlimitedClients: boolean, reason: string) {
    return request<void>(`/api/admin/licenses/${id}/extend`, {
      method: "POST",
      body: JSON.stringify({ days, extendUnlimitedClients, reason: reason || null })
    }, token);
  },

  resetDevice(token: string, id: string, reason: string) {
    return request<void>(`/api/admin/licenses/${id}/reset-device`, {
      method: "POST",
      body: JSON.stringify({ reason })
    }, token);
  }
};
