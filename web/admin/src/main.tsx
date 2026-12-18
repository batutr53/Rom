import React, { useCallback, useEffect, useMemo, useState } from "react";
import { createRoot } from "react-dom/client";
import { BadgeDollarSign, Ban, Copy, Download, Eye, KeyRound, LayoutDashboard, LifeBuoy, ListRestart, Lock, RefreshCw, Search, ShieldCheck, UserPlus, X } from "lucide-react";
import { api, AdminDiagnosticsSummaryResponse, AdminSalesRecordListItem, AdminSupportCaseListItem, AdminUserDetailResponse, AdminUserListItem, ApiError, AuditLogListItem, LicenseKeyListItem, LicenseListItem, TrialClaimListItem } from "./api";
import "./styles.css";

type View = "keys" | "licenses" | "users" | "audit" | "trials" | "operations";

function formatDate(value?: string | null) {
  if (!value) {
    return "-";
  }

  return new Intl.DateTimeFormat("tr-TR", {
    dateStyle: "short",
    timeStyle: "short"
  }).format(new Date(value));
}

function shortId(value?: string | null) {
  return value ? value.slice(0, 8) : "-";
}

function formatCurrency(value: number) {
  return new Intl.NumberFormat("tr-TR", {
    style: "currency",
    currency: "TRY",
    maximumFractionDigits: 0
  }).format(value);
}

function csvEscape(value: unknown) {
  const text = value === null || value === undefined ? "" : String(value);
  return `"${text.replace(/"/g, '""')}"`;
}

function downloadCsv(name: string, rows: Record<string, unknown>[]) {
  const headers = Object.keys(rows[0] ?? { empty: "" });
  const csv = [
    headers.map(csvEscape).join(","),
    ...rows.map((row) => headers.map((header) => csvEscape(row[header])).join(","))
  ].join("\n");
  const blob = new Blob([csv], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = `${name}-${new Date().toISOString().slice(0, 10)}.csv`;
  link.click();
  URL.revokeObjectURL(url);
}

const planGuides: Record<string, { title: string; text: string }> = {
  Paid7Days: {
    title: "7 Gun paketi",
    text: "Lisans suresini 7 gun uzatir. Client limiti en fazla 3 kalir; sinirsiz Client yetkisi eklemez."
  },
  Paid15Days: {
    title: "15 Gun paketi",
    text: "Lisans suresini 15 gun uzatir. Client limiti en fazla 3 kalir; 30 gunluk sinirsiz yetkiyi uzatmaz."
  },
  Paid30Days: {
    title: "30 Gun paketi",
    text: "Lisans suresini 30 gun uzatir ve bu 30 gun boyunca sinirsiz Client yetkisini aktif eder."
  }
};

const planPrices: Record<string, number> = {
  Paid7Days: 199,
  Paid15Days: 349,
  Paid30Days: 599
};

function App() {
  const [token, setToken] = useState(() => localStorage.getItem("babemacro_admin_token") ?? "");
  const [email, setEmail] = useState("prest121");
  const [password, setPassword] = useState("");
  const [message, setMessage] = useState("Admin girisi: prest121 / 12131213");
  const [isBusy, setBusy] = useState(false);
  const [view, setView] = useState<View>("keys");
  const [keys, setKeys] = useState<LicenseKeyListItem[]>([]);
  const [licenses, setLicenses] = useState<LicenseListItem[]>([]);
  const [users, setUsers] = useState<AdminUserListItem[]>([]);
  const [auditLogs, setAuditLogs] = useState<AuditLogListItem[]>([]);
  const [trialClaims, setTrialClaims] = useState<TrialClaimListItem[]>([]);
  const [salesRecords, setSalesRecords] = useState<AdminSalesRecordListItem[]>([]);
  const [supportCases, setSupportCases] = useState<AdminSupportCaseListItem[]>([]);
  const [generatedKeys, setGeneratedKeys] = useState<string[]>([]);
  const [plan, setPlan] = useState("Paid30Days");
  const [count, setCount] = useState(10);
  const [notes, setNotes] = useState("");
  const [query, setQuery] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const [planFilter, setPlanFilter] = useState("all");
  const [salesForm, setSalesForm] = useState({
    customerEmail: "",
    plan: "Paid30Days",
    amount: 599,
    currency: "TRY",
    channel: "Manual",
    status: "Paid",
    licenseKeyId: "",
    licenseId: "",
    paymentReference: "",
    deliveryStatus: "Auto",
    autoGenerateKey: true,
    notes: ""
  });
  const [supportForm, setSupportForm] = useState({
    customerEmail: "",
    subject: "Diagnostics inceleme",
    status: "Open",
    priority: "Normal",
    diagnosticsFileName: "",
    userId: "",
    licenseId: "",
    notes: ""
  });
  const [adminForm, setAdminForm] = useState({
    email: "",
    password: "",
    role: "Admin"
  });
  const [diagnosticsQuery, setDiagnosticsQuery] = useState("");
  const [diagnosticsSummary, setDiagnosticsSummary] = useState<AdminDiagnosticsSummaryResponse | null>(null);
  const [selectedUser, setSelectedUser] = useState<AdminUserDetailResponse | null>(null);
  const [salesNotes, setSalesNotes] = useState<Record<string, string>>(() => {
    try {
      return JSON.parse(localStorage.getItem("babemacro_sales_notes") ?? "{}") as Record<string, string>;
    } catch {
      return {};
    }
  });

  function clearSession(nextMessage = "Oturum suresi doldu. Lutfen tekrar giris yap.") {
    localStorage.removeItem("babemacro_admin_token");
    setToken("");
    setKeys([]);
    setLicenses([]);
    setUsers([]);
    setAuditLogs([]);
    setTrialClaims([]);
    setSalesRecords([]);
    setSupportCases([]);
    setGeneratedKeys([]);
    setSelectedUser(null);
    setMessage(nextMessage);
  }

  function handleAdminError(error: unknown, fallback: string) {
    if (error instanceof ApiError && error.status === 401) {
      clearSession();
      return;
    }

    if (error instanceof TypeError && /fetch/i.test(error.message)) {
      setMessage(`API'ye ulasilamadi. ${api.baseUrl} calisiyor mu kontrol et.`);
      return;
    }

    setMessage(error instanceof Error ? error.message : fallback);
  }

  function saveSalesNote(id: string, note: string) {
    const next = { ...salesNotes, [id]: note };
    setSalesNotes(next);
    localStorage.setItem("babemacro_sales_notes", JSON.stringify(next));
  }

  async function copySupportTemplate(user?: AdminUserDetailResponse | null) {
    const lines = [
      "BabeMacro destek kontrol listesi",
      `Tarih: ${new Date().toLocaleString("tr-TR")}`,
      user ? `Kullanici: ${user.user.email} (${shortId(user.user.id)})` : "Kullanici: -",
      user ? `Aktif lisans: ${user.user.activeLicenseCount}` : "Aktif lisans: -",
      user ? `Son bitis: ${formatDate(user.user.latestLicenseExpiresAtUtc)}` : "Son bitis: -",
      "Istenen dosya: Uygulama > Hesap > Diagnostics Zip",
      "Kontrol: lisans bitis, cihaz reset, trial claim, audit log, app version"
    ];
    await navigator.clipboard.writeText(lines.join("\n"));
    setMessage("Destek sablonu panoya kopyalandi.");
  }

  const load = useCallback(async () => {
    if (!token) {
      return;
    }

    setBusy(true);
    try {
      const [nextKeys, nextLicenses, nextUsers, nextAuditLogs, nextTrialClaims, nextSalesRecords, nextSupportCases] = await Promise.all([
        api.keys(token),
        api.licenses(token),
        api.users(token),
        api.auditLogs(token),
        api.trialClaims(token),
        api.salesRecords(token),
        api.supportCases(token)
      ]);
      setKeys(nextKeys);
      setLicenses(nextLicenses);
      setUsers(nextUsers);
      setAuditLogs(nextAuditLogs);
      setTrialClaims(nextTrialClaims);
      setSalesRecords(nextSalesRecords);
      setSupportCases(nextSupportCases);
      setMessage("Veriler guncellendi.");
    } catch (error) {
      handleAdminError(error, "Veri yuklenemedi.");
    } finally {
      setBusy(false);
    }
  }, [token]);

  useEffect(() => {
    void load();
  }, [load]);

  const filteredKeys = useMemo(() => {
    const q = query.toLowerCase();
    return keys.filter((item) => {
      const matchesText = `${item.keyId} ${item.plan} ${item.status} ${item.notes ?? ""}`.toLowerCase().includes(q);
      const matchesStatus = statusFilter === "all" || item.status === statusFilter;
      const matchesPlan = planFilter === "all" || item.plan === planFilter;
      return matchesText && matchesStatus && matchesPlan;
    });
  }, [keys, query, statusFilter, planFilter]);

  const filteredLicenses = useMemo(() => {
    const q = query.toLowerCase();
    return licenses.filter((item) => {
      const matchesText = `${item.id} ${item.userId} ${item.licenseType} ${item.plan} ${item.status} ${item.expiresAtUtc}`.toLowerCase().includes(q);
      const matchesStatus = statusFilter === "all" || item.status === statusFilter;
      const matchesPlan = planFilter === "all" || item.plan === planFilter;
      return matchesText && matchesStatus && matchesPlan;
    });
  }, [licenses, query, statusFilter, planFilter]);

  const filteredUsers = useMemo(() => {
    const q = query.toLowerCase();
    return users.filter((item) => {
      const matchesText = `${item.id} ${item.email} ${item.activeLicenseCount} ${item.latestLicenseExpiresAtUtc ?? ""}`.toLowerCase().includes(q);
      const matchesStatus = statusFilter === "all"
        || (statusFilter === "Active" && !item.isBlocked)
        || (statusFilter === "Blocked" && item.isBlocked)
        || !["Active", "Blocked"].includes(statusFilter);
      return matchesText && matchesStatus;
    });
  }, [users, query, statusFilter]);

  const filteredAuditLogs = useMemo(() => {
    const q = query.toLowerCase();
    return auditLogs.filter((item) => `${item.eventType} ${item.severity} ${item.message} ${item.userId ?? ""} ${item.licenseId ?? ""}`.toLowerCase().includes(q));
  }, [auditLogs, query]);

  const filteredTrialClaims = useMemo(() => {
    const q = query.toLowerCase();
    return trialClaims.filter((item) => `${item.userId ?? ""} ${item.deviceId} ${item.licenseId} ${item.appVersion} ${item.ipHash}`.toLowerCase().includes(q));
  }, [trialClaims, query]);
  const filteredSalesRecords = useMemo(() => {
    const q = query.toLowerCase();
    return salesRecords.filter((item) => `${item.customerEmail} ${item.plan} ${item.channel} ${item.status} ${item.licenseKeyId ?? ""} ${item.notes}`.toLowerCase().includes(q));
  }, [salesRecords, query]);
  const filteredSupportCases = useMemo(() => {
    const q = query.toLowerCase();
    return supportCases.filter((item) => `${item.customerEmail} ${item.subject} ${item.status} ${item.priority} ${item.diagnosticsFileName ?? ""} ${item.notes}`.toLowerCase().includes(q));
  }, [supportCases, query]);
  const diagnosticsFilterText = diagnosticsQuery.trim().toLowerCase();
  const filterDiagnostics = (items: string[]) => diagnosticsFilterText.length === 0
    ? items
    : items.filter((item) => item.toLowerCase().includes(diagnosticsFilterText));
  const diagnosticsIssues = diagnosticsSummary ? filterDiagnostics(diagnosticsSummary.issues) : [];
  const diagnosticsQaWarnings = diagnosticsSummary ? filterDiagnostics(diagnosticsSummary.qaWarnings) : [];
  const diagnosticsPerformanceRecommendations = diagnosticsSummary ? filterDiagnostics(diagnosticsSummary.performanceRecommendations) : [];
  const diagnosticsRecommendations = diagnosticsSummary ? filterDiagnostics(diagnosticsSummary.recommendations) : [];
  const diagnosticsRecentErrors = diagnosticsSummary ? filterDiagnostics(diagnosticsSummary.recentErrors) : [];
  const selectedPlanGuide = planGuides[plan] ?? planGuides.Paid30Days;
  const activeUnlimitedClientLicenses = licenses.filter((item) => item.unlimitedClientsUntilUtc && new Date(item.unlimitedClientsUntilUtc) > new Date()).length;
  const generatedKeyStock = keys.filter((item) => item.status === "Generated").length;
  const activeLicenses = licenses.filter((item) => item.status === "Active");
  const projectedActiveRevenue = activeLicenses.reduce((sum, item) => sum + (planPrices[item.plan] ?? 0), 0);
  const expiringSoonLicenses = activeLicenses.filter((item) => {
    const expiresAt = new Date(item.expiresAtUtc).getTime();
    const days = (expiresAt - Date.now()) / 86_400_000;
    return days >= 0 && days <= 3;
  }).length;
  const trialFollowUps = trialClaims.filter((item) => {
    const expiresAt = new Date(item.expiresAtUtc).getTime();
    const days = (expiresAt - Date.now()) / 86_400_000;
    return days >= -2 && days <= 2;
  }).length;
  const blockedUsers = users.filter((item) => item.isBlocked).length;
  const paidSalesTotal = salesRecords
    .filter((item) => item.status.toLowerCase() === "paid")
    .reduce((sum, item) => sum + item.amount, 0);
  const pendingDeliveryCount = salesRecords.filter((item) => item.status.toLowerCase() === "paid" && item.deliveryStatus !== "Delivered").length;
  const openSupportCases = supportCases.filter((item) => item.status.toLowerCase() !== "closed").length;
  const renewals = activeLicenses
    .filter((item) => {
      const days = (new Date(item.expiresAtUtc).getTime() - Date.now()) / 86_400_000;
      return days >= 0 && days <= 3;
    })
    .slice(0, 5);
  const supportRisk = selectedUser
    ? (selectedUser.user.isBlocked ? 40 : 0)
      + selectedUser.devices.filter((item) => item.isBlocked).length * 20
      + selectedUser.auditLogs.filter((item) => item.severity === "Critical" || item.severity === "Warning").length * 4
    : 0;
  const planSummary = useMemo(() => {
    return ["Paid7Days", "Paid15Days", "Paid30Days"].map((planName) => {
      const planLicenses = licenses.filter((item) => item.plan === planName);
      const active = planLicenses.filter((item) => item.status === "Active").length;
      const unlimited = planLicenses.filter((item) => item.unlimitedClientsUntilUtc && new Date(item.unlimitedClientsUntilUtc) > new Date()).length;
      return {
        planName,
        total: planLicenses.length,
        active,
        unlimited
      };
    });
  }, [licenses]);
  const salesAutomationSummary = useMemo(() => {
    const paid = salesRecords.filter((item) => item.status.toLowerCase() === "paid");
    const pending = salesRecords.filter((item) => item.status.toLowerCase() === "pending");
    const deliveryReady = paid.filter((item) => item.licenseKeyId || item.licenseId).length;
    const delivered = paid.filter((item) => item.deliveryStatus === "Delivered").length;
    return {
      paidCount: paid.length,
      pendingCount: pending.length,
      deliveryReady,
      delivered,
      averageOrder: paid.length === 0 ? 0 : paid.reduce((sum, item) => sum + item.amount, 0) / paid.length
    };
  }, [salesRecords]);
  const customerLedger = useMemo(() => {
    const rows = new Map<string, { email: string; total: number; paid: number; lastPlan: string; lastSaleAt: string; deliveries: number; pending: number }>();
    for (const item of salesRecords) {
      const key = item.customerEmail.toLowerCase();
      const current = rows.get(key) ?? {
        email: item.customerEmail,
        total: 0,
        paid: 0,
        lastPlan: item.plan,
        lastSaleAt: item.createdAtUtc,
        deliveries: 0,
        pending: 0
      };
      current.total += item.amount;
      current.paid += item.status.toLowerCase() === "paid" ? item.amount : 0;
      current.deliveries += item.deliveryStatus === "Delivered" ? 1 : 0;
      current.pending += item.deliveryStatus !== "Delivered" ? 1 : 0;
      if (new Date(item.createdAtUtc) > new Date(current.lastSaleAt)) {
        current.lastSaleAt = item.createdAtUtc;
        current.lastPlan = item.plan;
      }
      rows.set(key, current);
    }

    return Array.from(rows.values())
      .sort((a, b) => b.paid - a.paid)
      .slice(0, 8);
  }, [salesRecords]);
  const keyBatchSummary = useMemo(() => {
    const batches = new Map<string, { total: number; generated: number; activated: number; plan: string }>();
    for (const item of keys) {
      const id = item.batchId ?? "manual";
      const current = batches.get(id) ?? { total: 0, generated: 0, activated: 0, plan: item.plan };
      current.total += 1;
      current.generated += item.status === "Generated" ? 1 : 0;
      current.activated += item.status === "Activated" ? 1 : 0;
      batches.set(id, current);
    }

    return Array.from(batches.entries()).slice(0, 8).map(([id, item]) => ({ id, ...item }));
  }, [keys]);
  const deviceResetCandidates = useMemo(() => {
    return users
      .filter((user) => !user.isBlocked && user.activeLicenseCount > 0)
      .filter((user) => auditLogs.some((log) => log.userId === user.id && /device|reset|fingerprint|blocked/i.test(log.message)))
      .slice(0, 8);
  }, [users, auditLogs]);
  const operationTimeline = useMemo(() => {
    const rows = [
      ...salesRecords.map((item) => ({ at: item.createdAtUtc, type: "Sale", title: item.customerEmail, detail: `${item.plan} ${item.status} ${formatCurrency(item.amount)}` })),
      ...supportCases.map((item) => ({ at: item.createdAtUtc, type: "Support", title: item.customerEmail, detail: `${item.priority} ${item.status} ${item.subject}` })),
      ...auditLogs.slice(0, 80).map((item) => ({ at: item.createdAtUtc, type: item.severity, title: item.eventType, detail: item.message }))
    ];
    return rows.sort((a, b) => new Date(b.at).getTime() - new Date(a.at).getTime()).slice(0, 12);
  }, [salesRecords, supportCases, auditLogs]);

  async function login(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    try {
      const auth = await api.login(email, password);
      localStorage.setItem("babemacro_admin_token", auth.accessToken);
      setToken(auth.accessToken);
      setMessage(`${auth.email} olarak giris yapildi.`);
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        setMessage("Giris basarisiz. Kullanici prest121, parola 12131213 olarak ayarlandi.");
      } else if (error instanceof TypeError && /fetch/i.test(error.message)) {
        setMessage(`API'ye ulasilamadi. ${api.baseUrl} calisiyor mu kontrol et.`);
      } else {
        setMessage(error instanceof Error ? error.message : "Giris basarisiz.");
      }
    } finally {
      setBusy(false);
    }
  }

  async function generate(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    try {
      const result = await api.generateKeys(token, plan, count, notes);
      setGeneratedKeys(result.keys);
      setMessage(`${result.keys.length} key uretildi.`);
      await load();
    } catch (error) {
      handleAdminError(error, "Key uretilemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function createSalesRecord(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    try {
      let linkedKey = salesForm.licenseKeyId || null;
      if (salesForm.autoGenerateKey && !linkedKey) {
        const generated = await api.generateKeys(token, salesForm.plan, 1, `Auto sale: ${salesForm.customerEmail}`);
        linkedKey = generated.keys[0] ?? null;
        setGeneratedKeys(generated.keys);
      }

      const created = await api.createSalesRecord(token, {
        customerEmail: salesForm.customerEmail,
        plan: salesForm.plan,
        amount: Number(salesForm.amount) || 0,
        currency: salesForm.currency || "TRY",
        channel: salesForm.channel,
        status: salesForm.status,
        licenseKeyId: linkedKey,
        licenseId: salesForm.licenseId || null,
        paymentReference: salesForm.paymentReference || null,
        deliveryStatus: salesForm.deliveryStatus === "Auto" ? null : salesForm.deliveryStatus,
        notes: salesForm.notes || null
      });
      setSalesForm((current) => ({ ...current, customerEmail: "", licenseKeyId: "", licenseId: "", paymentReference: "", notes: "" }));
      if (created.status.toLowerCase() === "paid" && (created.licenseKeyId || created.licenseId)) {
        await copySalesDeliveryMessage(created);
        await api.updateSalesRecord(token, created.id, {
          status: created.status,
          paymentReference: created.paymentReference,
          deliveryStatus: "Delivered",
          notes: created.notes
        });
      }
      await load();
      setMessage(linkedKey ? `Satis kaydi eklendi, teslim metni panoya kopyalandi. Key: ${linkedKey}` : "Satis kaydi eklendi.");
    } catch (error) {
      handleAdminError(error, "Satis kaydi eklenemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function createSupportCase(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    try {
      await api.createSupportCase(token, {
        customerEmail: supportForm.customerEmail,
        subject: supportForm.subject,
        status: supportForm.status,
        priority: supportForm.priority,
        diagnosticsFileName: supportForm.diagnosticsFileName || null,
        userId: supportForm.userId || null,
        licenseId: supportForm.licenseId || null,
        notes: supportForm.notes || null
      });
      setSupportForm((current) => ({ ...current, customerEmail: "", diagnosticsFileName: "", userId: "", licenseId: "", notes: "" }));
      setMessage("Destek kaydi eklendi.");
      await load();
    } catch (error) {
      handleAdminError(error, "Destek kaydi eklenemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function summarizeDiagnostics(file?: File | null) {
    if (!file) {
      return;
    }

    setBusy(true);
    try {
      const summary = await api.diagnosticsSummary(token, file);
      setDiagnosticsSummary(summary);
      const priority = summary.healthScore < 45 ? "Critical" : summary.healthScore < 70 ? "High" : "Normal";
      setSupportForm((current) => ({
        ...current,
        diagnosticsFileName: summary.fileName,
        subject: `${summary.profileName} diagnostics`,
        priority,
        status: "Investigating",
        notes: [
          current.notes,
          `Diagnostics skor: ${summary.healthScore}/100`,
          `QA skor: ${summary.qaScore}/100`,
          `Kategori: ${summary.primaryCategory}`,
          `Onem: ${summary.severity}`,
          `Aksiyon: ${summary.suggestedAction}`,
          `Kullanici cevabi: ${summary.customerReply}`,
          ...summary.issues.map((item) => `Sorun: ${item}`),
          ...summary.qaWarnings.map((item) => `QA: ${item}`),
          ...summary.performanceRecommendations.map((item) => `Perf: ${item}`),
          ...summary.recommendations.map((item) => `Oneri: ${item}`)
        ].filter(Boolean).join("\n")
      }));
      setMessage("Diagnostics ozeti hazirlandi.");
    } catch (error) {
      handleAdminError(error, "Diagnostics ozeti alinamadi.");
    } finally {
      setBusy(false);
    }
  }

  async function copyRenewalMessages() {
    const lines = renewals.map((item) => [
      `Lisans: ${shortId(item.id)}`,
      `Plan: ${item.plan}`,
      `Bitis: ${formatDate(item.expiresAtUtc)}`,
      item.unlimitedClientsUntilUtc ? `Sinirsiz Client: ${formatDate(item.unlimitedClientsUntilUtc)}` : "Client: 3 limit",
      "Mesaj: BabeMacro lisansiniz yakinda bitiyor. Sure uzatmak icin yeni key alabilirsiniz; sinirsiz Client icin 30 gunluk paket gerekir."
    ].join("\n"));
    await navigator.clipboard.writeText(lines.join("\n\n"));
    setMessage(`${renewals.length} yenileme mesaji panoya kopyalandi.`);
  }

  async function copyDiagnosticsActionPlan() {
    if (!diagnosticsSummary) {
      return;
    }

    const lines = [
      "BabeMacro diagnostics aksiyon plani",
      `Dosya: ${diagnosticsSummary.fileName}`,
      `Skor: ${diagnosticsSummary.healthScore}/100`,
      `QA: ${diagnosticsSummary.qaScore}/100`,
      `Kategori: ${diagnosticsSummary.primaryCategory} / ${diagnosticsSummary.severity}`,
      `Profil: ${diagnosticsSummary.profileName}`,
      `Modul: ${diagnosticsSummary.gameModule}`,
      `Client: ${diagnosticsSummary.enabledClientCount}/${diagnosticsSummary.clientCount} aktif, ${diagnosticsSummary.targetBoundClientCount} hedef bagli`,
      "Sorunlar:",
      ...(diagnosticsSummary.issues.length === 0 ? ["- Belirgin sorun yok"] : diagnosticsSummary.issues.map((item) => `- ${item}`)),
      "Oneriler:",
      `- Aksiyon: ${diagnosticsSummary.suggestedAction}`,
      ...diagnosticsSummary.performanceRecommendations.map((item) => `- Perf: ${item}`),
      ...diagnosticsSummary.recommendations.map((item) => `- ${item}`),
      "Kullanici mesaji:",
      diagnosticsSummary.customerReply
    ];
    await navigator.clipboard.writeText(lines.join("\n"));
    setMessage("Diagnostics aksiyon plani panoya kopyalandi.");
  }

  async function copySalesDeliveryMessage(item: AdminSalesRecordListItem) {
    const guide = planGuides[item.plan];
    const reference = item.licenseKeyId ?? shortId(item.licenseId);
    const lines = [
      "BabeMacro lisans teslimi",
      `Email: ${item.customerEmail}`,
      `Plan: ${guide?.title ?? item.plan}`,
      `Tutar: ${formatCurrency(item.amount)}`,
      `Referans/Key: ${reference}`,
      item.paymentReference ? `Odeme referansi: ${item.paymentReference}` : "",
      guide?.text ?? "Key hesaba eklendiginde lisans suresi mevcut bitis tarihinin uzerine eklenir.",
      item.plan === "Paid30Days"
        ? "30 gunluk paket suresi boyunca sinirsiz Client acabilirsiniz."
        : "Bu paket en fazla 3 Client kullanir; sinirsiz Client icin 30 gunluk paket gerekir.",
      "Aktivasyon: BabeMacro > Hesap veya lisans ekraninda key alanina bu referansi girip Aktive Et butonuna basin.",
      item.notes ? `Not: ${item.notes}` : ""
    ].filter(Boolean);
    await navigator.clipboard.writeText(lines.join("\n"));
    setMessage("Satis teslim mesaji panoya kopyalandi.");
  }

  async function updateSalesRecord(item: AdminSalesRecordListItem) {
    const id = item.id;
    const currentStatus = item.status;
    const currentNotes = item.notes;
    const status = window.prompt("Satis durumu", currentStatus) ?? currentStatus;
    const paymentReference = window.prompt("Odeme referansi", item.paymentReference ?? "") ?? item.paymentReference ?? "";
    const deliveryStatus = window.prompt("Teslim durumu", item.deliveryStatus ?? "Auto") ?? item.deliveryStatus ?? "";
    const notes = window.prompt("Satis notu", currentNotes) ?? currentNotes;
    setBusy(true);
    try {
      await api.updateSalesRecord(token, id, { status, paymentReference, deliveryStatus, notes });
      setMessage("Satis kaydi guncellendi.");
      await load();
    } catch (error) {
      handleAdminError(error, "Satis kaydi guncellenemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function markSaleDelivered(item: AdminSalesRecordListItem) {
    setBusy(true);
    try {
      await api.updateSalesRecord(token, item.id, {
        status: item.status,
        paymentReference: item.paymentReference,
        deliveryStatus: "Delivered",
        notes: item.notes
      });
      setMessage("Satis teslim edildi olarak isaretlendi.");
      await load();
    } catch (error) {
      handleAdminError(error, "Teslim durumu guncellenemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function updateSupportCase(id: string, currentStatus: string, currentPriority: string, currentDiagnostics: string | null | undefined, currentNotes: string) {
    const status = window.prompt("Destek durumu", currentStatus) ?? currentStatus;
    const priority = window.prompt("Oncelik", currentPriority) ?? currentPriority;
    const diagnosticsFileName = window.prompt("Diagnostics dosyasi", currentDiagnostics ?? "") ?? currentDiagnostics ?? "";
    const notes = window.prompt("Destek notu", currentNotes) ?? currentNotes;
    setBusy(true);
    try {
      await api.updateSupportCase(token, id, { status, priority, diagnosticsFileName, notes });
      setMessage("Destek kaydi guncellendi.");
      await load();
    } catch (error) {
      handleAdminError(error, "Destek kaydi guncellenemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function closeSupportCase(item: AdminSupportCaseListItem) {
    setBusy(true);
    try {
      await api.updateSupportCase(token, item.id, {
        status: "Closed",
        priority: item.priority,
        diagnosticsFileName: item.diagnosticsFileName ?? null,
        notes: item.notes
      });
      setMessage("Destek kaydi kapatildi.");
      await load();
    } catch (error) {
      handleAdminError(error, "Destek kaydi kapatilamadi.");
    } finally {
      setBusy(false);
    }
  }

  async function revokeKey(id: string) {
    const reason = window.prompt("Revocation reason", "Admin revoked");
    if (!reason) {
      return;
    }

    setBusy(true);
    try {
      await api.revokeKey(token, id, reason);
      await load();
    } catch (error) {
      handleAdminError(error, "Key iptal edilemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function revokeLicense(id: string) {
    const reason = window.prompt("Revocation reason", "Admin revoked");
    if (!reason) {
      return;
    }

    setBusy(true);
    try {
      await api.revokeLicense(token, id, reason);
      await load();
    } catch (error) {
      handleAdminError(error, "Lisans iptal edilemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function extendLicense(id: string) {
    const daysText = window.prompt("Kac gun uzatilacak?", "30");
    if (!daysText) {
      return;
    }

    const days = Number(daysText);
    if (!Number.isFinite(days) || days < 1) {
      setMessage("Gecerli gun sayisi gir.");
      return;
    }

    const extendUnlimited = window.confirm("Sinirsiz Client yetkisi de bu sure kadar uzasin mi?");
    const reason = window.prompt("Uzatma notu", extendUnlimited ? "30 gun sinirsiz client uzatma" : "Lisans sure uzatma") ?? "";

    setBusy(true);
    try {
      await api.extendLicense(token, id, days, extendUnlimited, reason);
      setMessage(`Lisans ${days} gun uzatildi.`);
      await load();
    } catch (error) {
      handleAdminError(error, "Lisans uzatilamadi.");
    } finally {
      setBusy(false);
    }
  }

  async function resetDevice(id: string) {
    const reason = window.prompt("Reset reason", "Device reset approved");
    if (!reason) {
      return;
    }

    setBusy(true);
    try {
      await api.resetDevice(token, id, reason);
      await load();
    } catch (error) {
      handleAdminError(error, "Cihaz sifirlanamadi.");
    } finally {
      setBusy(false);
    }
  }

  async function openUserDetail(id: string) {
    setBusy(true);
    try {
      const detail = await api.userDetail(token, id);
      setSelectedUser(detail);
      setMessage(`${detail.user.email} detaylari yuklendi.`);
    } catch (error) {
      handleAdminError(error, "Kullanici detayi yuklenemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function createAdminUser(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    try {
      await api.createAdminUser(token, {
        email: adminForm.email,
        password: adminForm.password,
        role: adminForm.role
      });
      setAdminForm((current) => ({ ...current, email: "", password: "" }));
      setMessage("Admin kullanici olusturuldu.");
      await load();
    } catch (error) {
      handleAdminError(error, "Admin kullanici olusturulamadi.");
    } finally {
      setBusy(false);
    }
  }

  async function resetUserPassword(item: AdminUserListItem) {
    const password = window.prompt(`${item.email} icin yeni parola`, "");
    if (!password) {
      return;
    }

    setBusy(true);
    try {
      await api.updateUserPassword(token, item.id, password);
      setMessage(`${item.email} parolasi guncellendi.`);
      await load();
    } catch (error) {
      handleAdminError(error, "Parola guncellenemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function setUserBlock(item: AdminUserListItem, isBlocked: boolean) {
    const reason = window.prompt(isBlocked ? "Bloklama notu" : "Aktif etme notu", isBlocked ? "Admin blocked" : "Admin unblocked");
    if (reason === null) {
      return;
    }

    setBusy(true);
    try {
      await api.setUserBlocked(token, item.id, isBlocked, reason);
      setMessage(isBlocked ? `${item.email} bloklandi.` : `${item.email} aktif edildi.`);
      await load();
      if (selectedUser?.user.id === item.id) {
        await openUserDetail(item.id);
      }
    } catch (error) {
      handleAdminError(error, "Kullanici durumu guncellenemedi.");
    } finally {
      setBusy(false);
    }
  }

  function exportCurrentView() {
    if (view === "keys") {
      downloadCsv("babemacro-keys", filteredKeys.map((item) => ({
        keyId: item.keyId,
        plan: item.plan,
        status: item.status,
        generatedAtUtc: item.generatedAtUtc,
        activatedAtUtc: item.activatedAtUtc ?? "",
        notes: item.notes ?? ""
      })));
      return;
    }

    if (view === "licenses") {
      downloadCsv("babemacro-licenses", filteredLicenses.map((item) => ({
        id: item.id,
        userId: item.userId,
        plan: item.plan,
        status: item.status,
        expiresAtUtc: item.expiresAtUtc,
        unlimitedClientsUntilUtc: item.unlimitedClientsUntilUtc ?? "",
        maxDevices: item.maxDevices
      })));
      return;
    }

    if (view === "users") {
      downloadCsv("babemacro-users", filteredUsers.map((item) => ({
        id: item.id,
        email: item.email,
        isBlocked: item.isBlocked,
        activeLicenseCount: item.activeLicenseCount,
        latestLicenseExpiresAtUtc: item.latestLicenseExpiresAtUtc ?? ""
      })));
      return;
    }

    if (view === "audit") {
      downloadCsv("babemacro-audit", filteredAuditLogs.map((item) => ({
        createdAtUtc: item.createdAtUtc,
        eventType: item.eventType,
        severity: item.severity,
        userId: item.userId ?? "",
        licenseId: item.licenseId ?? "",
        message: item.message
      })));
      return;
    }

    if (view === "operations") {
      downloadCsv("babemacro-operations", [
        ...filteredSalesRecords.map((item) => ({
          type: "sale",
          createdAtUtc: item.createdAtUtc,
          customerEmail: item.customerEmail,
          status: item.status,
          plan: item.plan,
          amount: item.amount,
          channel: item.channel,
          reference: item.licenseKeyId ?? item.licenseId ?? "",
          notes: item.notes
        })),
        ...filteredSupportCases.map((item) => ({
          type: "support",
          createdAtUtc: item.createdAtUtc,
          customerEmail: item.customerEmail,
          status: item.status,
          plan: "",
          amount: "",
          channel: item.priority,
          reference: item.diagnosticsFileName ?? "",
          notes: `${item.subject} ${item.notes}`
        }))
      ]);
      return;
    }

    downloadCsv("babemacro-trials", filteredTrialClaims.map((item) => ({
      claimedAtUtc: item.claimedAtUtc,
      expiresAtUtc: item.expiresAtUtc,
      userId: item.userId ?? "",
      deviceId: item.deviceId,
      licenseId: item.licenseId,
      appVersion: item.appVersion
    })));
  }

  if (!token) {
    return (
      <main className="login-shell">
        <section className="login-panel">
          <div className="brand-row">
            <img src="/babemacro-icon.png" alt="BabeMacro" />
            <div>
              <h1>BabeMacro License Admin</h1>
              <p>Key, lisans, trial ve audit yonetimi</p>
            </div>
          </div>
          <form onSubmit={login} className="login-form">
            <label>
              Kullanici
              <input value={email} onChange={(event) => setEmail(event.target.value)} type="text" autoComplete="username" placeholder="prest121" required />
            </label>
            <label>
              Parola
              <input value={password} onChange={(event) => setPassword(event.target.value)} type="password" autoComplete="current-password" placeholder="12131213" required />
            </label>
            <button disabled={isBusy} type="submit">
              <Lock size={16} />
              Giris
            </button>
          </form>
          <p className="status">{message}</p>
          <p className="api-url">API: {api.baseUrl}</p>
        </section>
      </main>
    );
  }

  return (
    <main className="app-shell">
      <aside className="sidebar">
        <div className="brand-row compact">
          <img src="/babemacro-icon.png" alt="BabeMacro" />
          <div>
            <h1>BabeMacro Admin</h1>
            <p>License Console</p>
          </div>
        </div>
        <button className={view === "keys" ? "active nav-button" : "nav-button"} onClick={() => setView("keys")}><KeyRound size={16} /> Keys</button>
        <button className={view === "licenses" ? "active nav-button" : "nav-button"} onClick={() => setView("licenses")}><LayoutDashboard size={16} /> Licenses</button>
        <button className={view === "users" ? "active nav-button" : "nav-button"} onClick={() => setView("users")}><ShieldCheck size={16} /> Users</button>
        <button className={view === "audit" ? "active nav-button" : "nav-button"} onClick={() => setView("audit")}><ListRestart size={16} /> Audit</button>
        <button className={view === "trials" ? "active nav-button" : "nav-button"} onClick={() => setView("trials")}><ShieldCheck size={16} /> Trials</button>
        <button className={view === "operations" ? "active nav-button" : "nav-button"} onClick={() => setView("operations")}><BadgeDollarSign size={16} /> Operations</button>
        <button className="nav-button subtle" onClick={() => clearSession("Cikis yapildi.")}>Cikis</button>
      </aside>

      <section className="workspace">
        <header className="topbar">
          <div>
            <h2>{view === "keys" ? "License Keys" : view === "licenses" ? "Licenses" : view === "users" ? "Users" : view === "audit" ? "Audit Logs" : view === "operations" ? "Sales & Support" : "Trial Claims"}</h2>
            <p>{message}</p>
          </div>
          <div className="top-actions">
            <div className="search">
              <Search size={15} />
              <input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Ara" />
            </div>
            <select className="compact-select" value={planFilter} onChange={(event) => setPlanFilter(event.target.value)}>
              <option value="all">Tum planlar</option>
              <option value="Trial">Trial</option>
              <option value="Paid7Days">7 Gun</option>
              <option value="Paid15Days">15 Gun</option>
              <option value="Paid30Days">30 Gun</option>
            </select>
            <select className="compact-select" value={statusFilter} onChange={(event) => setStatusFilter(event.target.value)}>
              <option value="all">Tum durumlar</option>
              <option value="Active">Active</option>
              <option value="Generated">Generated</option>
              <option value="Activated">Activated</option>
              <option value="Expired">Expired</option>
              <option value="Revoked">Revoked</option>
              <option value="Blocked">Blocked</option>
            </select>
            <button onClick={exportCurrentView}><Download size={16} /> CSV</button>
            <button onClick={load} disabled={isBusy}><RefreshCw size={16} /> Yenile</button>
          </div>
        </header>

        <section className="metrics">
          <Metric label="Aktif key" value={keys.filter((item) => item.status === "Generated").length} />
          <Metric label="Aktif lisans" value={licenses.filter((item) => item.status === "Active").length} />
          <Metric label="Kullanici" value={users.length} />
          <Metric label="Trial" value={trialClaims.length} />
          <Metric label="Sinirsiz Client" value={activeUnlimitedClientLicenses} />
          <Metric label="Audit" value={auditLogs.length} />
          <Metric label="Satis TL" value={paidSalesTotal} />
          <Metric label="Teslim bekleyen" value={pendingDeliveryCount} />
          <Metric label="Acik destek" value={openSupportCases} />
        </section>

        <section className="policy-strip">
          <article>
            <strong>Trial / 7 Gun / 15 Gun</strong>
            <span>En fazla 3 Client. Sure uzar, sinirsiz Client acilmaz.</span>
          </article>
          <article>
            <strong>30 Gun</strong>
            <span>30 gun boyunca sinirsiz Client. Yetki bitince yeniden 30 gun gerekir.</span>
          </article>
          <article>
            <strong>Oyun Modulleri</strong>
            <span>Rise aktif, Knight beta, Diger MMORPG genel profil olarak takip edilir.</span>
          </article>
        </section>

        <section className="plan-board">
          {planSummary.map((item) => (
            <article key={item.planName}>
              <strong>{item.planName === "Paid7Days" ? "7 Gun" : item.planName === "Paid15Days" ? "15 Gun" : "30 Gun"}</strong>
              <span>{item.active} aktif / {item.total} toplam</span>
              <small>{item.planName === "Paid30Days" ? `${item.unlimited} sinirsiz Client yetkisi` : "3 Client limiti"}</small>
            </article>
          ))}
        </section>

        <section className="ops-board">
          <article>
            <span>Aktif paket geliri</span>
            <strong>{formatCurrency(projectedActiveRevenue)}</strong>
            <small>Aktif lisanslarin liste fiyatina gore tahmini degeri</small>
          </article>
          <article>
            <span>3 gun icinde bitecek</span>
            <strong>{expiringSoonLicenses}</strong>
            <small>Yenileme icin takip edilecek aktif lisans</small>
          </article>
          <article>
            <span>Key stogu</span>
            <strong>{generatedKeyStock}</strong>
            <small>Generated durumundaki satisa hazir key</small>
          </article>
          <article>
            <span>Trial takip</span>
            <strong>{trialFollowUps}</strong>
            <small>Yeni biten veya bitmek uzere olan denemeler</small>
          </article>
          <article>
            <span>Bloklu hesap</span>
            <strong>{blockedUsers}</strong>
            <small>Destek veya guvenlik incelemesi gereken kullanici</small>
          </article>
          <article>
            <span>Otomasyon teslim</span>
            <strong>{salesAutomationSummary.delivered}/{salesAutomationSummary.paidCount}</strong>
            <small>{salesAutomationSummary.deliveryReady} key/lisans referansi hazir, {pendingDeliveryCount} teslim bekliyor</small>
          </article>
          <article>
            <span>Ortalama siparis</span>
            <strong>{formatCurrency(salesAutomationSummary.averageOrder)}</strong>
            <small>{salesAutomationSummary.pendingCount} bekleyen odeme kaydi</small>
          </article>
        </section>

        {view === "operations" && (
          <section className="ops-v3-grid">
            <article className="panel">
              <h3>Operasyon timeline</h3>
              {operationTimeline.map((item) => (
                <div className="timeline-row" key={`${item.type}-${item.at}-${item.title}`}>
                  <span>{formatDate(item.at)}</span>
                  <strong>{item.type}</strong>
                  <p>{item.title} · {item.detail}</p>
                </div>
              ))}
            </article>
            <article className="panel">
              <h3>Key batch ozeti</h3>
              {keyBatchSummary.map((item) => (
                <div className="timeline-row" key={item.id}>
                  <span>{shortId(item.id)}</span>
                  <strong>{item.plan}</strong>
                  <p>{item.generated} stok / {item.activated} aktif / {item.total} toplam</p>
                </div>
              ))}
            </article>
            <article className="panel">
              <h3>Cihaz reset adaylari</h3>
              {deviceResetCandidates.length === 0 ? <p className="empty">Reset adayi yok.</p> : deviceResetCandidates.map((item) => (
                <div className="timeline-row" key={item.id}>
                  <span>{shortId(item.id)}</span>
                  <strong>{item.email}</strong>
                  <p>{item.activeLicenseCount} aktif lisans · son bitis {formatDate(item.latestLicenseExpiresAtUtc)}</p>
                </div>
              ))}
            </article>
          </section>
        )}

        <section className="support-board">
          <article>
            <div>
              <strong>Yenileme takibi</strong>
              <span>{renewals.length === 0 ? "3 gun icinde bitecek aktif lisans yok." : renewals.map((item) => `${shortId(item.id)} ${formatDate(item.expiresAtUtc)}`).join(" / ")}</span>
            </div>
            <button onClick={copyRenewalMessages}>Mesajlari kopyala</button>
          </article>
          <article>
            <div>
              <strong>Destek paketi akisi</strong>
              <span>Kullanicidan Hesap sekmesindeki Diagnostics Zip dosyasini iste.</span>
            </div>
            <button onClick={() => copySupportTemplate(selectedUser)}>Sablon kopyala</button>
          </article>
        </section>

        {view === "keys" && (
          <>
            <section className="panel">
              <form className="generate-form" onSubmit={generate}>
                <label>Plan<select value={plan} onChange={(event) => setPlan(event.target.value)}><option>Paid7Days</option><option>Paid15Days</option><option>Paid30Days</option></select></label>
                <label>Adet<input value={count} onChange={(event) => setCount(Number(event.target.value))} type="number" min={1} max={1000} /></label>
                <label>Not<input value={notes} onChange={(event) => setNotes(event.target.value)} placeholder="Batch notu" /></label>
                <button type="submit" disabled={isBusy}><KeyRound size={16} /> Key uret</button>
              </form>
              <p className="plan-hint"><strong>{selectedPlanGuide.title}</strong><span>{selectedPlanGuide.text}</span></p>
              {generatedKeys.length > 0 && (
                <div className="generated">
                  <button onClick={() => navigator.clipboard.writeText(generatedKeys.join("\n"))}><Copy size={15} /> Kopyala</button>
                  <pre>{generatedKeys.join("\n")}</pre>
                </div>
              )}
            </section>
            <DataTable headers={["Key", "Plan", "Status", "Generated", "Activated", "Notes", "Satis", ""]}>
              {filteredKeys.map((item) => (
                <tr key={item.id}>
                  <td>{item.keyId}</td>
                  <td>{item.plan}</td>
                  <td><Badge value={item.status} /></td>
                  <td>{formatDate(item.generatedAtUtc)}</td>
                  <td>{formatDate(item.activatedAtUtc)}</td>
                  <td>{item.notes ?? "-"}</td>
                  <td><input className="inline-input" value={salesNotes[item.id] ?? ""} onChange={(event) => saveSalesNote(item.id, event.target.value)} placeholder="Musteri / odeme / kanal" /></td>
                  <td><button className="icon-action" onClick={() => revokeKey(item.id)}><Ban size={15} /> Revoke</button></td>
                </tr>
              ))}
            </DataTable>
          </>
        )}

        {view === "licenses" && (
          <DataTable headers={["Id", "User", "Type", "Plan", "Status", "Expires", "Client", "Devices", ""]}>
            {filteredLicenses.map((item) => (
              <tr key={item.id}>
                <td>{shortId(item.id)}</td>
                <td>{shortId(item.userId)}</td>
                <td>{item.licenseType}</td>
                <td>{item.plan}</td>
                <td><Badge value={item.status} /></td>
                <td>{formatDate(item.expiresAtUtc)}</td>
                <td>{item.unlimitedClientsUntilUtc ? `Sinirsiz: ${formatDate(item.unlimitedClientsUntilUtc)}` : "3 client"}</td>
                <td>{item.maxDevices}</td>
                <td className="actions"><button onClick={() => extendLicense(item.id)}>Uzat</button><button onClick={() => resetDevice(item.id)}>Reset</button><button onClick={() => revokeLicense(item.id)}>Revoke</button></td>
              </tr>
            ))}
          </DataTable>
        )}

        {view === "users" && (
          <>
            <section className="panel admin-user-panel">
              <form className="operation-form compact-admin-form" onSubmit={createAdminUser}>
                <h3><UserPlus size={17} /> Admin kullanici</h3>
                <label>Kullanici / Email<input value={adminForm.email} onChange={(event) => setAdminForm((current) => ({ ...current, email: event.target.value }))} type="text" placeholder="prest121 veya email" required /></label>
                <label>Parola<input value={adminForm.password} onChange={(event) => setAdminForm((current) => ({ ...current, password: event.target.value }))} type="password" minLength={8} required /></label>
                <label>Rol<select value={adminForm.role} onChange={(event) => setAdminForm((current) => ({ ...current, role: event.target.value }))}><option>Admin</option><option>SuperAdmin</option></select></label>
                <button disabled={isBusy} type="submit"><UserPlus size={16} /> Olustur</button>
              </form>
              <article>
                <strong>Kullanici aksiyonlari</strong>
                <span>Detay ile lisans/cihaz/audit acilir. Blokla hesabi giristen keser; Sifre butonu parolayi resetler.</span>
              </article>
            </section>
            <DataTable headers={["User", "Email", "Status", "Created", "Last Login", "Active Licenses", "Latest Expire", ""]}>
              {filteredUsers.map((item) => (
                <tr key={item.id}>
                  <td>{shortId(item.id)}</td>
                  <td>{item.email}</td>
                  <td><Badge value={item.isBlocked ? "Blocked" : "Active"} /></td>
                  <td>{formatDate(item.createdAtUtc)}</td>
                  <td>{formatDate(item.lastLoginAtUtc)}</td>
                  <td>{item.activeLicenseCount}</td>
                  <td>{formatDate(item.latestLicenseExpiresAtUtc)}</td>
                  <td className="actions">
                    <button className="icon-action" onClick={() => openUserDetail(item.id)}><Eye size={15} /> Detay</button>
                    <button className="icon-action" onClick={() => resetUserPassword(item)}>Sifre</button>
                    <button className="icon-action" onClick={() => setUserBlock(item, !item.isBlocked)}>{item.isBlocked ? "Aktif et" : "Blokla"}</button>
                  </td>
                </tr>
              ))}
            </DataTable>
          </>
        )}

        {view === "audit" && (
          <DataTable headers={["Date", "Event", "Severity", "User", "License", "Message"]}>
            {filteredAuditLogs.map((item) => (
              <tr key={item.id}>
                <td>{formatDate(item.createdAtUtc)}</td>
                <td>{item.eventType}</td>
                <td><Badge value={item.severity} /></td>
                <td>{shortId(item.userId)}</td>
                <td>{shortId(item.licenseId)}</td>
                <td>{item.message}</td>
              </tr>
            ))}
          </DataTable>
        )}

        {view === "trials" && (
          <DataTable headers={["Claimed", "Expires", "User", "Device", "Version", "IP hash"]}>
            {filteredTrialClaims.map((item) => (
              <tr key={item.id}>
                <td>{formatDate(item.claimedAtUtc)}</td>
                <td>{formatDate(item.expiresAtUtc)}</td>
                <td>{shortId(item.userId)}</td>
                <td>{shortId(item.deviceId)}</td>
                <td>{item.appVersion}</td>
                <td>{shortId(item.ipHash)}</td>
              </tr>
            ))}
          </DataTable>
        )}

        {view === "operations" && (
          <>
            <section className="panel ops-forms">
              <form className="operation-form" onSubmit={createSalesRecord}>
                <h3><BadgeDollarSign size={17} /> Satis kaydi</h3>
                <label>Email<input value={salesForm.customerEmail} onChange={(event) => setSalesForm((current) => ({ ...current, customerEmail: event.target.value }))} type="email" required /></label>
                <label>Plan<select value={salesForm.plan} onChange={(event) => setSalesForm((current) => ({ ...current, plan: event.target.value, amount: planPrices[event.target.value] ?? current.amount }))}><option>Paid7Days</option><option>Paid15Days</option><option>Paid30Days</option></select></label>
                <label>Tutar<input value={salesForm.amount} onChange={(event) => setSalesForm((current) => ({ ...current, amount: Number(event.target.value) }))} type="number" min={0} /></label>
                <label>Kanal<input value={salesForm.channel} onChange={(event) => setSalesForm((current) => ({ ...current, channel: event.target.value }))} /></label>
                <label>Durum<select value={salesForm.status} onChange={(event) => setSalesForm((current) => ({ ...current, status: event.target.value }))}><option>Paid</option><option>Pending</option><option>Refunded</option><option>Cancelled</option></select></label>
                <label>Odeme Ref<input value={salesForm.paymentReference} onChange={(event) => setSalesForm((current) => ({ ...current, paymentReference: event.target.value }))} placeholder="Papara / IBAN / not" /></label>
                <label>Teslim<select value={salesForm.deliveryStatus} onChange={(event) => setSalesForm((current) => ({ ...current, deliveryStatus: event.target.value }))}><option>Auto</option><option>PaymentPending</option><option>NeedsKey</option><option>Ready</option><option>Delivered</option></select></label>
                <label className="check-label"><input type="checkbox" checked={salesForm.autoGenerateKey} onChange={(event) => setSalesForm((current) => ({ ...current, autoGenerateKey: event.target.checked }))} /> Otomatik key uret</label>
                <label>Key<select value={salesForm.licenseKeyId} onChange={(event) => setSalesForm((current) => ({ ...current, licenseKeyId: event.target.value }))}><option value="">Key secme</option>{keys.filter((item) => item.status === "Generated").slice(0, 100).map((item) => <option key={item.id} value={item.keyId}>{item.keyId} - {item.plan}</option>)}</select></label>
                <label>Lisans<select value={salesForm.licenseId} onChange={(event) => setSalesForm((current) => ({ ...current, licenseId: event.target.value }))}><option value="">Lisans secme</option>{licenses.slice(0, 100).map((item) => <option key={item.id} value={item.id}>{shortId(item.id)} - {item.plan} - {item.status}</option>)}</select></label>
                <label className="form-wide">Not<input value={salesForm.notes} onChange={(event) => setSalesForm((current) => ({ ...current, notes: event.target.value }))} placeholder="Musteri, odeme, teslim notu" /></label>
                <button disabled={isBusy} type="submit"><BadgeDollarSign size={16} /> Kaydet</button>
              </form>

              <form className="operation-form" onSubmit={createSupportCase}>
                <h3><LifeBuoy size={17} /> Destek kaydi</h3>
                <label>Email<input value={supportForm.customerEmail} onChange={(event) => setSupportForm((current) => ({ ...current, customerEmail: event.target.value }))} type="email" required /></label>
                <label>Konu<input value={supportForm.subject} onChange={(event) => setSupportForm((current) => ({ ...current, subject: event.target.value }))} required /></label>
                <label>Durum<select value={supportForm.status} onChange={(event) => setSupportForm((current) => ({ ...current, status: event.target.value }))}><option>Open</option><option>WaitingUser</option><option>Investigating</option><option>Closed</option></select></label>
                <label>Oncelik<select value={supportForm.priority} onChange={(event) => setSupportForm((current) => ({ ...current, priority: event.target.value }))}><option>Low</option><option>Normal</option><option>High</option><option>Critical</option></select></label>
                <label>Diagnostics<input value={supportForm.diagnosticsFileName} onChange={(event) => setSupportForm((current) => ({ ...current, diagnosticsFileName: event.target.value }))} placeholder="zip dosya adi" /></label>
                <label>User<select value={supportForm.userId} onChange={(event) => setSupportForm((current) => ({ ...current, userId: event.target.value }))}><option value="">User secme</option>{users.slice(0, 100).map((item) => <option key={item.id} value={item.id}>{item.email}</option>)}</select></label>
                <label>Lisans<select value={supportForm.licenseId} onChange={(event) => setSupportForm((current) => ({ ...current, licenseId: event.target.value }))}><option value="">Lisans secme</option>{licenses.slice(0, 100).map((item) => <option key={item.id} value={item.id}>{shortId(item.id)} - {item.plan}</option>)}</select></label>
                <label>Zip ozet<input type="file" accept=".zip" onChange={(event) => summarizeDiagnostics(event.target.files?.[0])} /></label>
                <label className="form-wide">Not<input value={supportForm.notes} onChange={(event) => setSupportForm((current) => ({ ...current, notes: event.target.value }))} placeholder="Log, cihaz, lisans, cozum notu" /></label>
                <button disabled={isBusy} type="submit"><LifeBuoy size={16} /> Kaydet</button>
              </form>
            </section>

            {diagnosticsSummary && (
              <section className="panel diagnostics-summary">
                <h3>
                  Diagnostics Ozeti
                  <span className="diagnostics-tools">
                    <input value={diagnosticsQuery} onChange={(event) => setDiagnosticsQuery(event.target.value)} placeholder="Sorun, QA, perf veya log ara" />
                    <button onClick={copyDiagnosticsActionPlan}>Aksiyon planini kopyala</button>
                  </span>
                </h3>
                <div>
                  <span>Dosya</span><strong>{diagnosticsSummary.fileName}</strong>
                  <span>Surum</span><strong>{diagnosticsSummary.appVersion}</strong>
                  <span>Profil</span><strong>{diagnosticsSummary.profileName}</strong>
                  <span>Modul</span><strong>{diagnosticsSummary.gameModule}</strong>
                  <span>Client</span><strong>{diagnosticsSummary.enabledClientCount}/{diagnosticsSummary.clientCount} aktif</strong>
                  <span>Hedef</span><strong>{diagnosticsSummary.targetBoundClientCount} bagli</strong>
                  <span>Hata</span><strong>{diagnosticsSummary.recentErrorCount}</strong>
                  <span>Skor</span><strong>{diagnosticsSummary.healthScore}/100</strong>
                  <span>QA</span><strong>{diagnosticsSummary.qaScore}/100</strong>
                  <span>Kategori</span><strong>{diagnosticsSummary.primaryCategory}</strong>
                  <span>Onem</span><strong>{diagnosticsSummary.severity}</strong>
                </div>
                <article className="diagnostics-classification">
                  <strong>{diagnosticsSummary.suggestedAction}</strong>
                  <span>{diagnosticsSummary.customerReply}</span>
                  <button onClick={() => navigator.clipboard.writeText(diagnosticsSummary.customerReply).then(() => setMessage("Kullanici cevabi panoya kopyalandi."))}>Cevabi kopyala</button>
                </article>
                {diagnosticsIssues.length > 0 && <ul>{diagnosticsIssues.map((item) => <li key={item}>{item}</li>)}</ul>}
                {diagnosticsQaWarnings.length > 0 && <ul>{diagnosticsQaWarnings.map((item) => <li key={item}>{item}</li>)}</ul>}
                {diagnosticsPerformanceRecommendations.length > 0 && <ul className="recommendations">{diagnosticsPerformanceRecommendations.map((item) => <li key={item}>Perf: {item}</li>)}</ul>}
                {diagnosticsRecommendations.length > 0 && <ul className="recommendations">{diagnosticsRecommendations.map((item) => <li key={item}>{item}</li>)}</ul>}
                {diagnosticsRecentErrors.length > 0 && <pre>{diagnosticsRecentErrors.join("\n")}</pre>}
                {diagnosticsFilterText && diagnosticsIssues.length + diagnosticsQaWarnings.length + diagnosticsPerformanceRecommendations.length + diagnosticsRecommendations.length + diagnosticsRecentErrors.length === 0 && (
                  <p className="empty">Filtreye uyan diagnostics satiri yok.</p>
                )}
              </section>
            )}

            {customerLedger.length > 0 && (
              <section className="panel">
                <h3>Musteri odeme gecmisi</h3>
                <DataTable headers={["Email", "Paid", "Toplam", "Son Plan", "Son Satis", "Teslim", "Bekleyen"]}>
                  {customerLedger.map((item) => (
                    <tr key={item.email}>
                      <td>{item.email}</td>
                      <td>{formatCurrency(item.paid)}</td>
                      <td>{formatCurrency(item.total)}</td>
                      <td>{item.lastPlan}</td>
                      <td>{formatDate(item.lastSaleAt)}</td>
                      <td>{item.deliveries}</td>
                      <td>{item.pending}</td>
                    </tr>
                  ))}
                </DataTable>
              </section>
            )}

            <section className="dual-table">
              <div>
                <h3>Satislar</h3>
                <DataTable headers={["Date", "Email", "Plan", "Tutar", "Kanal", "Status", "Odeme", "Teslim", "Referans", "Not", ""]}>
                  {filteredSalesRecords.map((item) => (
                    <tr key={item.id}>
                      <td>{formatDate(item.createdAtUtc)}</td>
                      <td>{item.customerEmail}</td>
                      <td>{item.plan}</td>
                      <td>{formatCurrency(item.amount)}</td>
                      <td>{item.channel}</td>
                      <td><Badge value={item.status} /></td>
                      <td>{item.paymentReference || "-"}</td>
                      <td><Badge value={item.deliveryStatus || "-"} /> {formatDate(item.deliveredAtUtc)}</td>
                      <td>{item.licenseKeyId ?? shortId(item.licenseId)}</td>
                      <td>{item.notes || "-"}</td>
                      <td className="actions">
                        <button className="icon-action" onClick={() => copySalesDeliveryMessage(item)}>Teslim</button>
                        <button className="icon-action" onClick={() => markSaleDelivered(item)}>OK</button>
                        <button className="icon-action" onClick={() => updateSalesRecord(item)}>Guncelle</button>
                      </td>
                    </tr>
                  ))}
                </DataTable>
              </div>
              <div>
                <h3>Destek</h3>
                <DataTable headers={["Date", "Email", "Konu", "Status", "Oncelik", "Diagnostics", "Not", ""]}>
                  {filteredSupportCases.map((item) => (
                    <tr key={item.id}>
                      <td>{formatDate(item.createdAtUtc)}</td>
                      <td>{item.customerEmail}</td>
                      <td>{item.subject}</td>
                      <td><Badge value={item.status} /></td>
                      <td>{item.priority}</td>
                      <td>{item.diagnosticsFileName ?? "-"}</td>
                      <td>{item.notes || "-"}</td>
                      <td className="actions"><button onClick={() => updateSupportCase(item.id, item.status, item.priority, item.diagnosticsFileName, item.notes)}>Guncelle</button><button onClick={() => closeSupportCase(item)}>Kapat</button></td>
                    </tr>
                  ))}
                </DataTable>
              </div>
            </section>
          </>
        )}

        {selectedUser && (
          <section className="detail-panel">
            <div className="detail-header">
              <div>
                <h3>{selectedUser.user.email}</h3>
                <p>Risk {supportRisk} / destek icin Diagnostics Zip iste.</p>
                <p>{shortId(selectedUser.user.id)} · {selectedUser.user.activeLicenseCount} aktif lisans · son bitis {formatDate(selectedUser.user.latestLicenseExpiresAtUtc)}</p>
              </div>
              <button onClick={() => copySupportTemplate(selectedUser)}>Destek sablonu</button>
              <button onClick={() => resetUserPassword(selectedUser.user)}>Sifre reset</button>
              <button onClick={() => setUserBlock(selectedUser.user, !selectedUser.user.isBlocked)}>{selectedUser.user.isBlocked ? "Aktif et" : "Blokla"}</button>
              <button onClick={() => setSelectedUser(null)}><X size={16} /> Kapat</button>
            </div>
            <div className="detail-grid">
              <section>
                <h4>Lisanslar</h4>
                {selectedUser.licenses.length === 0 ? <p className="empty">Lisans yok.</p> : selectedUser.licenses.map((item) => (
                  <article className="detail-row" key={item.id}>
                    <strong>{item.plan}</strong>
                    <span><Badge value={item.status} /> {formatDate(item.expiresAtUtc)}</span>
                    <small>{item.unlimitedClientsUntilUtc ? `Sinirsiz client: ${formatDate(item.unlimitedClientsUntilUtc)}` : "3 client"}</small>
                  </article>
                ))}
              </section>
              <section>
                <h4>Cihazlar</h4>
                {selectedUser.devices.length === 0 ? <p className="empty">Cihaz yok.</p> : selectedUser.devices.map((item) => (
                  <article className="detail-row" key={item.id}>
                    <strong>{item.deviceName || shortId(item.id)}</strong>
                    <span><Badge value={item.isBlocked ? "Blocked" : "Active"} /> {item.osVersion} · {item.appVersion}</span>
                    <small>{shortId(item.deviceFingerprintHash)} · son gorulme {formatDate(item.lastSeenAtUtc)}</small>
                  </article>
                ))}
              </section>
              <section className="detail-wide">
                <h4>Son Audit</h4>
                {selectedUser.auditLogs.length === 0 ? <p className="empty">Audit kaydi yok.</p> : selectedUser.auditLogs.slice(0, 8).map((item) => (
                  <article className="detail-row" key={item.id}>
                    <strong>{item.eventType}</strong>
                    <span><Badge value={item.severity} /> {formatDate(item.createdAtUtc)}</span>
                    <small>{item.message}</small>
                  </article>
                ))}
              </section>
            </div>
          </section>
        )}
      </section>
    </main>
  );
}

function Metric({ label, value }: { label: string; value: number }) {
  return (
    <article className="metric">
      <span>{label}</span>
      <strong>{value}</strong>
    </article>
  );
}

function Badge({ value }: { value: string }) {
  const text = String(value);
  return <span className={`badge ${text.toLowerCase()}`}>{text}</span>;
}

function DataTable({ headers, children }: { headers: string[]; children: React.ReactNode }) {
  return (
    <section className="table-wrap">
      <table>
        <thead>
          <tr>{headers.map((header) => <th key={header}>{header}</th>)}</tr>
        </thead>
        <tbody>{children}</tbody>
      </table>
    </section>
  );
}

createRoot(document.getElementById("root")!).render(<App />);
