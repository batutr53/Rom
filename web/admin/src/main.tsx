import React, { useCallback, useEffect, useMemo, useState } from "react";
import { createRoot } from "react-dom/client";
import { Ban, Copy, KeyRound, LayoutDashboard, ListRestart, Lock, RefreshCw, Search, ShieldCheck } from "lucide-react";
import { api, AuditLogListItem, LicenseKeyListItem, LicenseListItem, TrialClaimListItem } from "./api";
import "./styles.css";

type View = "keys" | "licenses" | "audit" | "trials";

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

function App() {
  const [token, setToken] = useState(() => localStorage.getItem("babemacro_admin_token") ?? "");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [message, setMessage] = useState("Admin girisi bekleniyor.");
  const [isBusy, setBusy] = useState(false);
  const [view, setView] = useState<View>("keys");
  const [keys, setKeys] = useState<LicenseKeyListItem[]>([]);
  const [licenses, setLicenses] = useState<LicenseListItem[]>([]);
  const [auditLogs, setAuditLogs] = useState<AuditLogListItem[]>([]);
  const [trialClaims, setTrialClaims] = useState<TrialClaimListItem[]>([]);
  const [generatedKeys, setGeneratedKeys] = useState<string[]>([]);
  const [plan, setPlan] = useState("Paid30Days");
  const [count, setCount] = useState(10);
  const [notes, setNotes] = useState("");
  const [query, setQuery] = useState("");

  const load = useCallback(async () => {
    if (!token) {
      return;
    }

    setBusy(true);
    try {
      const [nextKeys, nextLicenses, nextAuditLogs, nextTrialClaims] = await Promise.all([
        api.keys(token),
        api.licenses(token),
        api.auditLogs(token),
        api.trialClaims(token)
      ]);
      setKeys(nextKeys);
      setLicenses(nextLicenses);
      setAuditLogs(nextAuditLogs);
      setTrialClaims(nextTrialClaims);
      setMessage("Veriler guncellendi.");
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Veri yuklenemedi.");
    } finally {
      setBusy(false);
    }
  }, [token]);

  useEffect(() => {
    void load();
  }, [load]);

  const filteredKeys = useMemo(() => {
    const q = query.toLowerCase();
    return keys.filter((item) => `${item.keyId} ${item.plan} ${item.status} ${item.notes ?? ""}`.toLowerCase().includes(q));
  }, [keys, query]);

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
      setMessage(error instanceof Error ? error.message : "Key uretilemedi.");
    } finally {
      setBusy(false);
    }
  }

  async function revokeKey(id: string) {
    const reason = window.prompt("Revocation reason", "Admin revoked");
    if (!reason) {
      return;
    }

    await api.revokeKey(token, id, reason);
    await load();
  }

  async function revokeLicense(id: string) {
    const reason = window.prompt("Revocation reason", "Admin revoked");
    if (!reason) {
      return;
    }

    await api.revokeLicense(token, id, reason);
    await load();
  }

  async function resetDevice(id: string) {
    const reason = window.prompt("Reset reason", "Device reset approved");
    if (!reason) {
      return;
    }

    await api.resetDevice(token, id, reason);
    await load();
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
        <button className={view === "audit" ? "active nav-button" : "nav-button"} onClick={() => setView("audit")}><ListRestart size={16} /> Audit</button>
        <button className={view === "trials" ? "active nav-button" : "nav-button"} onClick={() => setView("trials")}><ShieldCheck size={16} /> Trials</button>
        <button className="nav-button subtle" onClick={() => { localStorage.removeItem("babemacro_admin_token"); setToken(""); }}>Cikis</button>
      </aside>

      <section className="workspace">
        <header className="topbar">
          <div>
            <h2>{view === "keys" ? "License Keys" : view === "licenses" ? "Licenses" : view === "audit" ? "Audit Logs" : "Trial Claims"}</h2>
            <p>{message}</p>
          </div>
          <div className="top-actions">
            <div className="search">
              <Search size={15} />
              <input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Ara" />
            </div>
            <button onClick={load} disabled={isBusy}><RefreshCw size={16} /> Yenile</button>
          </div>
        </header>

        <section className="metrics">
          <Metric label="Aktif key" value={keys.filter((item) => item.status === "Generated").length} />
          <Metric label="Aktif lisans" value={licenses.filter((item) => item.status === "Active").length} />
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
            {licenses.map((item) => (
              <tr key={item.id}>
                <td>{shortId(item.id)}</td>
                <td>{shortId(item.userId)}</td>
                <td>{item.licenseType}</td>
                <td>{item.plan}</td>
                <td><Badge value={item.status} /></td>
                <td>{formatDate(item.expiresAtUtc)}</td>
                <td>{item.unlimitedClientsUntilUtc ? `Sinirsiz: ${formatDate(item.unlimitedClientsUntilUtc)}` : "3 client"}</td>
                <td>{item.maxDevices}</td>
                <td className="actions"><button onClick={() => resetDevice(item.id)}>Reset</button><button onClick={() => revokeLicense(item.id)}>Revoke</button></td>
              </tr>
            ))}
          </DataTable>
        )}

        {view === "audit" && (
          <DataTable headers={["Date", "Event", "Severity", "User", "License", "Message"]}>
            {auditLogs.map((item) => (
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
            {trialClaims.map((item) => (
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
