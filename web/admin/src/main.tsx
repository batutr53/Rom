import React, { useCallback, useEffect, useMemo, useState } from "react";
import { createRoot } from "react-dom/client";
import { Ban, Copy, Download, Eye, KeyRound, LayoutDashboard, ListRestart, Lock, RefreshCw, Search, ShieldCheck, X } from "lucide-react";
import { api, AdminUserDetailResponse, AdminUserListItem, ApiError, AuditLogListItem, LicenseKeyListItem, LicenseListItem, TrialClaimListItem } from "./api";
import "./styles.css";

type View = "keys" | "licenses" | "users" | "audit" | "trials";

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

function App() {
  const [token, setToken] = useState(() => localStorage.getItem("babemacro_admin_token") ?? "");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [message, setMessage] = useState("Admin girisi bekleniyor.");
  const [isBusy, setBusy] = useState(false);
  const [view, setView] = useState<View>("keys");
  const [keys, setKeys] = useState<LicenseKeyListItem[]>([]);
  const [licenses, setLicenses] = useState<LicenseListItem[]>([]);
  const [users, setUsers] = useState<AdminUserListItem[]>([]);
  const [auditLogs, setAuditLogs] = useState<AuditLogListItem[]>([]);
  const [trialClaims, setTrialClaims] = useState<TrialClaimListItem[]>([]);
  const [generatedKeys, setGeneratedKeys] = useState<string[]>([]);
  const [plan, setPlan] = useState("Paid30Days");
  const [count, setCount] = useState(10);
  const [notes, setNotes] = useState("");
  const [query, setQuery] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const [planFilter, setPlanFilter] = useState("all");
  const [selectedUser, setSelectedUser] = useState<AdminUserDetailResponse | null>(null);

  function clearSession(nextMessage = "Oturum suresi doldu. Lutfen tekrar giris yap.") {
    localStorage.removeItem("babemacro_admin_token");
    setToken("");
    setKeys([]);
    setLicenses([]);
    setUsers([]);
    setAuditLogs([]);
    setTrialClaims([]);
    setGeneratedKeys([]);
    setSelectedUser(null);
    setMessage(nextMessage);
  }

  function handleAdminError(error: unknown, fallback: string) {
    if (error instanceof ApiError && error.status === 401) {
      clearSession();
      return;
    }

    setMessage(error instanceof Error ? error.message : fallback);
  }

  const load = useCallback(async () => {
    if (!token) {
      return;
    }

    setBusy(true);
    try {
      const [nextKeys, nextLicenses, nextUsers, nextAuditLogs, nextTrialClaims] = await Promise.all([
        api.keys(token),
        api.licenses(token),
        api.users(token),
        api.auditLogs(token),
        api.trialClaims(token)
      ]);
      setKeys(nextKeys);
      setLicenses(nextLicenses);
      setUsers(nextUsers);
      setAuditLogs(nextAuditLogs);
      setTrialClaims(nextTrialClaims);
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

  async function login(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    try {
      const auth = await api.login(email, password);
      localStorage.setItem("babemacro_admin_token", auth.accessToken);
      setToken(auth.accessToken);
      setMessage(`${auth.email} olarak giris yapildi.`);
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Giris basarisiz.");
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
              Email
              <input value={email} onChange={(event) => setEmail(event.target.value)} type="email" autoComplete="email" required />
            </label>
            <label>
              Password
              <input value={password} onChange={(event) => setPassword(event.target.value)} type="password" autoComplete="current-password" required />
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
        <button className="nav-button subtle" onClick={() => clearSession("Cikis yapildi.")}>Cikis</button>
      </aside>

      <section className="workspace">
        <header className="topbar">
          <div>
            <h2>{view === "keys" ? "License Keys" : view === "licenses" ? "Licenses" : view === "users" ? "Users" : view === "audit" ? "Audit Logs" : "Trial Claims"}</h2>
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
          <Metric label="Audit" value={auditLogs.length} />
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
              {generatedKeys.length > 0 && (
                <div className="generated">
                  <button onClick={() => navigator.clipboard.writeText(generatedKeys.join("\n"))}><Copy size={15} /> Kopyala</button>
                  <pre>{generatedKeys.join("\n")}</pre>
                </div>
              )}
            </section>
            <DataTable headers={["Key", "Plan", "Status", "Generated", "Activated", "Notes", ""]}>
              {filteredKeys.map((item) => (
                <tr key={item.id}>
                  <td>{item.keyId}</td>
                  <td>{item.plan}</td>
                  <td><Badge value={item.status} /></td>
                  <td>{formatDate(item.generatedAtUtc)}</td>
                  <td>{formatDate(item.activatedAtUtc)}</td>
                  <td>{item.notes ?? "-"}</td>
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
                <td><button className="icon-action" onClick={() => openUserDetail(item.id)}><Eye size={15} /> Detay</button></td>
              </tr>
            ))}
          </DataTable>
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

        {selectedUser && (
          <section className="detail-panel">
            <div className="detail-header">
              <div>
                <h3>{selectedUser.user.email}</h3>
                <p>{shortId(selectedUser.user.id)} · {selectedUser.user.activeLicenseCount} aktif lisans · son bitis {formatDate(selectedUser.user.latestLicenseExpiresAtUtc)}</p>
              </div>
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
