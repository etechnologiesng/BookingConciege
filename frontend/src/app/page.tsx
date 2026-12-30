"use client";

import { useEffect, useRef, useState } from "react";
import { ArrowRight, ArrowUp, Bot, CalendarDays, Check, CheckCheck, ChevronDown, CircleHelp, Clock3, House, LoaderCircle, MapPin, MessageSquare, Plus, ReceiptText, ShieldCheck, Sparkles, Terminal, Workflow } from "lucide-react";
import { api, ApiError, money, slotLabel, type Company, type Conversation } from "../lib/api";

const prompts = [
  { icon: ReceiptText, title: "Get an estimate", text: "How much is a standard clean for 2 bedrooms and 1 bathroom?" },
  { icon: CalendarDays, title: "Book a cleaning", text: "I'd like to book a deep clean for 2 bedrooms and 2 bathrooms. What times are available?" },
  { icon: CircleHelp, title: "Explore services", text: "What's the difference between a standard clean and a deep clean?" },
];

export default function Home() {
  const [companies, setCompanies] = useState<Company[]>([]);
  const [companyId, setCompanyId] = useState("tidy");
  const [conversation, setConversation] = useState<Conversation | null>(null);
  const [aiReady, setAiReady] = useState(false);
  const [draft, setDraft] = useState("");
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [reload, setReload] = useState(0);
  const bottom = useRef<HTMLDivElement>(null);
  const company = companies.find(c => c.id === companyId);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setConversation(null);
    setError("");
    setDraft("");
    async function load() {
      try {
        const [list, health] = await Promise.all([
          api<Company[]>("/companies", { signal: controller.signal }),
          api<{ aiConfigured: boolean }>("/health", { signal: controller.signal }),
        ]);
        if (controller.signal.aborted) return;
        setCompanies(list);
        setAiReady(health.aiConfigured);
        const saved = localStorage.getItem(`concierge:${companyId}`);
        let current: Conversation;
        if (saved) {
          try {
            current = await api<Conversation>(`/companies/${companyId}/conversations/${saved}`, { signal: controller.signal });
          } catch (err) {
            if (err instanceof ApiError && err.status === 404) {
              localStorage.removeItem(`concierge:${companyId}`);
              throw new Error("The saved chat no longer exists. Click Retry to start a new one.");
            }
            throw err;
          }
        } else {
          current = await api<Conversation>(`/companies/${companyId}/conversations/`, { method: "POST", signal: controller.signal });
        }
        if (!controller.signal.aborted) {
          localStorage.setItem(`concierge:${companyId}`, current.id);
          setConversation(current);
        }
      } catch (err) {
        if (!controller.signal.aborted) setError(err instanceof Error ? err.message : "Could not load the demo.");
      } finally {
        if (!controller.signal.aborted) setLoading(false);
      }
    }
    void load();
    return () => controller.abort();
  }, [companyId, reload]);

  useEffect(() => {
    bottom.current?.scrollIntoView({ behavior: "smooth", block: "end" });
  }, [conversation?.messages.length, busy]);

  async function send(text: string) {
    if (!conversation || busy || !text.trim() || !aiReady) return;
    setBusy(true);
    setError("");
    try {
      const next = await api<Conversation>(`/companies/${companyId}/conversations/${conversation.id}/messages`, {
        method: "POST", body: JSON.stringify({ text }),
      });
      setConversation(next);
      setDraft("");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not send your message.");
    } finally { setBusy(false); }
  }

  async function confirm() {
    if (!conversation?.proposal || busy) return;
    setBusy(true);
    setError("");
    try {
      setConversation(await api<Conversation>(`/companies/${companyId}/conversations/${conversation.id}/confirm`, {
        method: "POST", body: JSON.stringify({ proposalId: conversation.proposal.id }),
      }));
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not confirm your booking.");
    } finally { setBusy(false); }
  }

  function newChat() {
    try {
      localStorage.removeItem(`concierge:${companyId}`);
      setReload(value => value + 1);
    } catch { setError("Browser storage is unavailable. Enable local storage to start a new chat."); }
  }

  const disabled = loading || busy || !conversation || !aiReady;
  const estimate = conversation?.estimate;
  const booking = conversation?.booking;
  const proposal = conversation?.proposal;

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <a className="brand" href="/"><span className="brand-mark"><Workflow size={23} /></span><span>fieldbookly<span className="brand-dot">.</span></span></a>
        <div className="sidebar-label">THE CONCIERGE LAB</div>
        <div className="nav-item active"><MessageSquare size={18} />Booking concierge<span className="small-dot" /></div>
        <div className="sidebar-note">
          <div className="note-icon"><Sparkles size={20} /></div>
          <h3>Small talk.<br />Real capabilities.</h3>
          <p>From a simple question to a clear estimate and a confirmed demo booking.</p>
          <div className="note-step"><Check size={14} /> Company-aware pricing</div>
          <div className="note-step"><Check size={14} /> Live demo availability</div>
          <div className="note-step"><Check size={14} /> Human-approved bookings</div>
        </div>
        <div className="sidebar-footer"><Terminal size={17} /><div>Built with Microsoft<br /><strong>Agent Framework + .NET</strong></div></div>
      </aside>

      <main>
        <header className="topbar">
          <div className="breadcrumb">Playground <span>/</span> <strong>Booking concierge</strong></div>
          <span className="demo-badge"><span className="small-dot" /> INTERACTIVE DEMO</span>
        </header>
        <div className="workspace">
          <section className="page-heading">
            <div><p className="eyebrow">LESS BACK-AND-FORTH. MORE BOOKED.</p><h1>Your next clean,<br className="mobile-break" /> one conversation away.</h1><p>A helpful AI concierge. Two companies. One simple experience.</p></div>
            <div className="company-picker">
              <label htmlFor="company">YOU&apos;RE CHATTING WITH</label>
              <div className="select-wrap"><House size={18} /><select id="company" value={companyId} disabled={busy || loading} onChange={e => setCompanyId(e.target.value)}>
                {companies.length ? companies.map(c => <option key={c.id} value={c.id}>{c.name}</option>) : <option value="tidy">Loading companies...</option>}
              </select><ChevronDown size={15} /></div>
            </div>
          </section>

          {!loading && !aiReady && <div className="setup-notice" role="status"><Terminal size={18} /><span><strong>Connect OpenAI to start chatting.</strong> Set <code>OpenAI:ApiKey</code> with .NET user-secrets and restart the API. No simulated AI replies.</span><button onClick={() => setReload(n => n + 1)}>Recheck</button></div>}
          {error && <div className="error-banner" role="alert"><span>{error}</span>{!conversation && <button disabled={loading} onClick={() => setReload(n => n + 1)}>Retry</button>}<button aria-label="Dismiss error" onClick={() => setError("")}>Dismiss</button></div>}

          <div className="content-grid">
            <section className="chat-panel" aria-label="Booking conversation">
              <div className="chat-header">
                <div className="agent-avatar"><Sparkles size={22} /></div>
                <div className="agent-name"><h2>{company?.name ?? "Your concierge"}</h2><span><span className={`status-dot ${aiReady ? "ready" : ""}`} />{aiReady ? "AI booking concierge" : "Waiting for connection"}</span></div>
                <button className="new-chat" onClick={newChat} disabled={loading || busy} title="Start a new conversation"><Plus size={16} /><span>New chat</span></button>
              </div>
              <div className="messages" role="log" aria-label="Chat messages" aria-live="polite" aria-busy={busy || loading}>
                <div className="conversation-date">YOUR HOME, A LITTLE HAPPIER</div>
                {loading && <div className="loading"><LoaderCircle className="spin" size={20} />Loading your conversation...</div>}
                {conversation?.messages.map((message, index) => <div className={`message ${message.role}`} key={`${conversation.id}:${index}`}>
                  {message.role === "assistant" && <div className="message-avatar"><Bot size={17} /></div>}
                  <div><div className="message-author">{message.role === "assistant" ? "Concierge" : "You"}</div><div className="bubble">{message.text}</div></div>
                </div>)}
                {conversation && conversation.messages.length === 1 && <div className="welcome">
                  <div className="welcome-icon"><House size={28} /><span><Sparkles size={13} /></span></div>
                  <h3>Let&apos;s take cleaning off your list.</h3>
                  <p>Pick a starting point, or just tell me what you need.</p>
                  <div className="starter-prompts">{prompts.map(({ icon: Icon, title, text }) => <button key={title} disabled={disabled} onClick={() => void send(text)}><Icon size={18} /><span>{title}</span><ArrowRight size={15} /></button>)}</div>
                </div>}
                {busy && <div className="thinking"><LoaderCircle size={15} className="spin" />Your concierge is working...</div>}
                <div ref={bottom} />
              </div>
              <form className="composer" onSubmit={e => { e.preventDefault(); void send(draft); }}>
                <div className="input-row"><input aria-label="Message your concierge" placeholder="Ask about a price, a service, or a time..." value={draft} maxLength={2000} disabled={disabled} onChange={e => setDraft(e.target.value)} /><button type="submit" aria-label="Send message" disabled={disabled || !draft.trim()}><ArrowUp size={20} /></button></div>
                <div className="composer-footer"><ShieldCheck size={12} /><span>Demo only. Please don&apos;t share personal or payment details.</span><span className="input-count">{draft.length}/2000</span></div>
              </form>
            </section>

            <aside className="context-panel">
              <section className="business-card">
                <div className="section-heading"><span className="eyebrow">MEET YOUR CLEANING COMPANY</span><House size={16} /></div>
                <h2>{company?.name ?? "Loading..."}</h2><p>{company?.tagline}</p>
                <div className="location"><MapPin size={14} />{company?.area ?? "Austin, TX"}<span>Fictional business</span></div>
                <div className="service-list">{company?.services.map(service => <div key={service.id}><span>{service.name}</span><strong>from {money(service.basePrice + service.perBathroom)}</strong></div>)}</div>
                <p className="fine-print">USD. Starting prices: studio + 1 bathroom. Your estimate uses your room counts.</p>
              </section>

              <section className={`summary-card ${booking ? "confirmed" : ""}`} aria-label="Estimate and booking">
                <div className="section-heading"><h3>{booking ? "Demo booking confirmed" : proposal ? "Ready when you are" : "Your cleaning estimate"}</h3>{booking ? <CheckCheck size={19} /> : <ReceiptText size={19} />}</div>
                {estimate ? <>
                  <p className="estimate-service">{estimate.serviceName}<span>{estimate.bedrooms} bed / {estimate.bathrooms} bath</span></p>
                  <div className="line-items">{estimate.items.map(item => <div key={item.label}><span>{item.label}</span><span>{money(item.amount)}</span></div>)}</div>
                  <div className="estimate-total"><span>Estimated total</span><strong>{money(estimate.total)}<small> USD</small></strong></div>
                  {(booking || proposal) && <div className="slot"><CalendarDays size={17} /><div>{slotLabel((booking ?? proposal)!.slot)}<small>{company?.timeZone}</small></div></div>}
                  {booking ? <><div className="confirmed-label"><Check size={16} />Saved to the demo schedule</div><p className="fine-print">Reference: {booking.id.slice(0, 8).toUpperCase()}. No real appointment has been made.</p></> : proposal ? <><button className="confirm-button" disabled={busy || loading} onClick={() => void confirm()}>Confirm demo booking<ArrowRight size={16} /></button><p className="fine-print">This slot is not held until you confirm.</p></> : <p className="fine-print">An illustrative estimate, not a binding quote. Ask the concierge for available times.</p>}
                </> : <div className="empty-estimate"><div><ReceiptText size={25} /></div><p>A little detail goes a long way.</p><span>Tell us your service and room counts.<br />Your itemized estimate will appear here.</span></div>}
              </section>

              <section className="activity-card">
                <div className="section-heading"><h3><Workflow size={16} />Behind the conversation</h3><span className="tool-badge">TOOLS</span></div>
                <p className="activity-caption">Actual tool results from the latest request.</p>
                {conversation?.activity.length ? <ol className="activity-list">{conversation.activity.map((activity, index) => <li key={index}><span className="activity-check"><Check size={12} /></span><div><code>{activity.name}</code><p>{activity.detail}</p></div></li>)}</ol> : <div className="no-activity"><Clock3 size={16} /><span>No tools called yet. Ask for an estimate to see the agent in action.</span></div>}
              </section>
              <p className="tenant-note"><ShieldCheck size={14} />Switch companies to try a separate price list, schedule and conversation.</p>
            </aside>
          </div>
          <footer className="page-footer"><span>AI that helps. Tools that do. You stay in control.</span><span>OPENAI <span className="footer-dot">/</span> MICROSOFT AGENT FRAMEWORK</span></footer>
        </div>
      </main>
    </div>
  );
}
