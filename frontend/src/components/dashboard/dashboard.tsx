"use client";

import Link from "next/link";
import { useEffect, useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, ArrowRight, ArrowUpRight, CalendarDays, ClipboardList, LayoutGrid, Package, Plus, Settings2 } from "lucide-react";
import { api, money, slotLabel, type Company, type Service } from "../../lib/api";
import styles from "./dashboard.module.css";

type DashboardData = {
  estimates: { id: string; serviceName: string; total: number }[];
  bookings: { id: string; slot: string; serviceName: string; total: number }[];
};
type Section = "overview" | "estimates" | "bookings" | "catalog" | "settings";

const navigation = [
  { id: "overview", label: "Overview", icon: LayoutGrid },
  { id: "estimates", label: "Estimates", icon: ClipboardList },
  { id: "bookings", label: "Bookings", icon: CalendarDays },
  { id: "catalog", label: "Service catalog", icon: Package },
  { id: "settings", label: "Company settings", icon: Settings2 },
] as const;
const days = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
const card = `${styles.card} p-5 sm:p-6`;
const field = `${styles.field} w-full px-3 py-2.5 text-sm`;
const label = "grid gap-2 text-sm font-medium text-ink";
const primary = `${styles.primary} inline-flex items-center justify-center gap-2 px-4 py-2.5 text-sm font-semibold disabled:opacity-50`;

export function Dashboard() {
  const [selectedId, setSelectedId] = useState("");
  const [section, setSection] = useState<Section>("overview");
  const companiesQuery = useQuery({ queryKey: ["companies"], queryFn: ({ signal }) => api<Company[]>("/companies", { signal }) });
  const companies = companiesQuery.data ?? [];
  const companyId = selectedId || companies[0]?.id || "";
  const company = companies.find(item => item.id === companyId);
  const dashboardQuery = useQuery({
    queryKey: ["dashboard", companyId],
    enabled: !!company,
    queryFn: ({ signal }) => api<DashboardData>(`/companies/${companyId}/dashboard/`, { signal }),
  });

  useEffect(() => {
    const id = new URLSearchParams(window.location.search).get("company");
    if (id) setSelectedId(id);
  }, []);

  return (
    <div className={`${styles.root} min-h-screen lg:flex`}>
      <aside className={`${styles.sidebar} px-4 py-4 lg:sticky lg:top-0 lg:flex lg:h-screen lg:w-60 lg:shrink-0 lg:flex-col lg:px-4 lg:py-6`}>
        <Link href={`/?company=${encodeURIComponent(companyId)}`} className="flex items-center gap-3 px-2 text-base font-bold tracking-tight"><span className={styles.brandMark}>c</span><span>Concierge<span className={styles.brandDot}>.</span><small className="mt-0.5 block text-[10px] font-medium tracking-[.08em] text-muted uppercase">Business workspace</small></span></Link>
        <p className="mt-10 hidden px-3 text-[11px] font-semibold tracking-wide text-muted lg:block">WORKSPACE</p>
        <nav aria-label="Dashboard navigation" className="mt-5 flex gap-1 overflow-x-auto lg:mt-3 lg:flex-col">
          {navigation.map(({ id, label: title, icon: Icon }) => <button key={id} type="button" aria-current={section === id ? "page" : undefined} onClick={() => setSection(id)} className={`${styles.navItem} flex shrink-0 items-center gap-3 px-3 py-2.5 text-left text-sm ${section === id ? styles.navActive : ""}`}><Icon size={17} strokeWidth={1.8} />{title}</button>)}
        </nav>
        <div className="mt-auto hidden border-t border-line pt-5 lg:block"><Link href={`/?company=${encodeURIComponent(companyId)}`} className="flex items-center gap-2 px-3 text-sm font-medium text-muted hover:text-ink"><ArrowLeft size={16} /> Back to website</Link><p className="mt-6 px-3 text-xs leading-relaxed text-muted">Public demo workspace<br />No real appointments or payments.</p></div>
      </aside>
      <main className="min-w-0 flex-1">
        <header className={`${styles.topbar} flex flex-wrap items-center justify-between gap-4 px-5 py-4 sm:px-8 lg:px-10`}>
          <div className="text-sm"><span className="text-muted">Workspace</span><span className="mx-2 text-[#b8bcc3]">/</span><span className="font-semibold">{navigation.find(item => item.id === section)?.label}</span></div>
          <div className="flex items-center gap-3"><label htmlFor="dashboard-company" className="sr-only">Select company</label><select id="dashboard-company" value={companyId} onChange={event => setSelectedId(event.target.value)} className={`${styles.companySelect} max-w-48 px-3 py-2 text-sm`} disabled={!companies.length}>{selectedId && !company && <option value={selectedId}>Company unavailable</option>}{companies.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select><Link href={`/?company=${encodeURIComponent(companyId)}`} className="flex items-center gap-1 text-sm font-semibold">View website <ArrowUpRight size={15} /></Link></div>
        </header>
        <div className="mx-auto max-w-7xl px-5 py-7 sm:px-8 lg:px-10 lg:py-9">
          <div className={`${styles.notice} mb-8 px-4 py-3 text-xs leading-relaxed`} role="note"><strong>Public demo.</strong> Anyone can view estimates and bookings and change company information. Do not enter private information.</div>
          {companiesQuery.isLoading && <p>Loading your workspace...</p>}
          {companiesQuery.error && <ErrorMessage error={companiesQuery.error} />}
          {!companiesQuery.isLoading && !companiesQuery.error && !company && <p role="alert">Company unavailable. Select another company to continue.</p>}
          {company && <>
            <div className="mb-7 flex flex-wrap items-end justify-between gap-5">
              <div><p className="mb-2 text-xs font-medium text-muted">{company.name} / Workspace</p><h1 className="text-[26px] leading-tight font-bold tracking-[-.035em] sm:text-[30px]">{section === "overview" ? "Dashboard" : navigation.find(item => item.id === section)?.label}</h1><p className="mt-2 text-sm text-muted">{section === "overview" ? "A clear view of your booking activity and services." : section === "estimates" ? "Review estimates created through your concierge." : section === "bookings" ? "See confirmed appointments for your business." : section === "catalog" ? "Manage what your concierge offers customers." : "Keep your business details up to date."}</p></div>
              <span className={styles.demoBadge}><span /> Demo workspace</span>
            </div>
            {section === "catalog" ? <Catalog key={company.id} company={company} /> : section === "settings" ? <Settings key={company.id} company={company} /> : <>
              {dashboardQuery.isLoading && <p>Loading dashboard data...</p>}
              {dashboardQuery.error && <ErrorMessage error={dashboardQuery.error} />}
              {dashboardQuery.data && <DashboardContent data={dashboardQuery.data} company={company} section={section} navigate={setSection} />}
            </>}
          </>}
        </div>
      </main>
    </div>
  );
}

function DashboardContent({ data, company, section, navigate }: { data: DashboardData; company: Company; section: Section; navigate: (section: Section) => void }) {
  const stats = [
    { title: "Saved estimates", value: data.estimates.length, caption: "Latest estimate per conversation", icon: ClipboardList, section: "estimates" as const },
    { title: "Bookings", value: data.bookings.length, caption: "Confirmed appointments", icon: CalendarDays, section: "bookings" as const },
    { title: "Services", value: company.services.length, caption: "Available in your catalog", icon: Package, section: "catalog" as const },
  ];
  return <>
    {section === "overview" && <>
      <div className="mb-4 flex items-center justify-between"><h2 className="text-base font-semibold">Business overview</h2><span className="text-xs text-muted">All time</span></div>
      <div className="grid gap-3 md:grid-cols-3">{stats.map(({ title, value, caption, icon: Icon, section: target }) => <button key={title} onClick={() => navigate(target)} className={`${styles.stat} p-5 text-left`}><div className="flex items-start justify-between gap-4"><span className="text-sm font-medium text-muted">{title}</span><span className={styles.statIcon}><Icon size={16} strokeWidth={1.8} /></span></div><p className="mt-4 text-[30px] leading-none font-semibold tracking-tight tabular-nums">{value}</p><p className="mt-3 text-xs text-muted">{caption}</p></button>)}</div>
      <div className="mt-7 grid items-start gap-4 xl:grid-cols-[1.5fr_1fr]"><Bookings data={data.bookings.slice(0, 5)} /><section className={card}><div className="flex items-start justify-between gap-3"><div><h2 className="text-base font-semibold">Business settings</h2><p className="mt-1 text-sm text-muted">Keep your concierge ready for customers.</p></div><Settings2 size={18} className="text-muted" /></div><div className="mt-5 divide-y divide-line"><button type="button" onClick={() => navigate("catalog")} className={styles.actionRow}><span><strong>Service catalog</strong><small>{company.services.length} {company.services.length === 1 ? "service" : "services"} available</small></span><ArrowRight size={16} /></button><button type="button" onClick={() => navigate("settings")} className={styles.actionRow}><span><strong>Company details</strong><small>Hours, policies and profile</small></span><ArrowRight size={16} /></button></div></section></div>
    </>}
    {section === "estimates" && <div className={card}><div className="mb-6"><h2 className="text-xl font-semibold">Saved estimates</h2><p className="mt-1 text-sm text-muted">The most recent estimate from each conversation. Answers and messages stay private.</p></div>{data.estimates.length ? <div className="divide-y divide-line">{data.estimates.map(estimate => <div key={estimate.id} className="flex items-center justify-between gap-4 py-4"><div><p className="font-semibold">{estimate.serviceName}</p><p className="mt-1 text-xs text-muted">Conversation estimate</p></div><strong className="text-sm">{money(estimate.total)}</strong></div>)}</div> : <Empty text="No estimates yet. Estimates will appear here when customers use the concierge." />}</div>}
    {section === "bookings" && <Bookings data={data.bookings} />}
  </>;
}

function Bookings({ data }: { data: DashboardData["bookings"] }) {
  return <section className={card}><div className="mb-6 flex items-start justify-between gap-3"><div><h2 className="text-base font-semibold">Confirmed bookings</h2><p className="mt-1 text-sm text-muted">Appointment times are shown in the company&apos;s time zone.</p></div><CalendarDays className="text-muted" size={18} /></div>{data.length ? <div className="divide-y divide-line">{data.map(booking => <div key={booking.id} className="flex flex-wrap items-center justify-between gap-3 py-4"><div><p className="font-semibold">{booking.serviceName}</p><p className="mt-1 text-xs text-muted">{slotLabel(booking.slot)}</p></div><div className="text-right"><p className="text-sm font-semibold">{money(booking.total)}</p><span className={styles.confirmed}>Confirmed</span></div></div>)}</div> : <Empty text="No bookings yet. Confirmed appointments will show up here." />}</section>;
}

function Empty({ text }: { text: string }) {
  return <div className="rounded-xl border border-dashed border-line bg-paper px-5 py-9 text-center text-sm leading-relaxed text-muted">{text}</div>;
}

function ErrorMessage({ error }: { error: Error }) {
  return <p role="alert" className="rounded-lg border border-[#e4bfb6] bg-[#fff0e9] p-4 text-sm text-[#953d28]">{error.message}</p>;
}

function useCompanyUpdate(companyId: string) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: ({ path, method, data }: { path: string; method: "POST" | "PUT"; data: object }) => api<Company>(`/companies/${companyId}/dashboard${path}`, { method, data }),
    onSuccess: updated => {
      client.setQueryData<Company[]>(["companies"], previous => previous?.map(item => item.id === updated.id ? updated : item));
    },
  });
}

function Catalog({ company }: { company: Company }) {
  const [adding, setAdding] = useState(false);
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [price, setPrice] = useState("0");
  const [duration, setDuration] = useState("60");
  const update = useCompanyUpdate(company.id);
  function addService(event: FormEvent) {
    event.preventDefault();
    update.mutate({ path: "/services", method: "POST", data: { name, description, basePrice: Number(price), durationMinutes: Number(duration) } }, { onSuccess: () => { setName(""); setDescription(""); setPrice("0"); setDuration("60"); setAdding(false); } });
  }
  return <div className="space-y-5"><div className="flex flex-wrap items-center justify-between gap-3"><p className="text-sm text-muted">Manage the services your concierge can offer.</p><button className={primary} onClick={() => setAdding(value => !value)}><Plus size={16} />{adding ? "Close form" : "Add service"}</button></div>
    {adding && <form onSubmit={addService} className={`${card} grid gap-4`}><h2 className="text-xl font-semibold">Add a service</h2><div className="grid gap-4 md:grid-cols-2"><label className={label}>Service name<input className={field} required maxLength={120} value={name} onChange={e => setName(e.target.value)} /></label><label className={label}>Description<input className={field} required maxLength={1000} value={description} onChange={e => setDescription(e.target.value)} /></label><label className={label}>Base price (USD)<input className={field} type="number" min="0" max="1000000" step="0.01" required value={price} onChange={e => setPrice(e.target.value)} /></label><label className={label}>Duration (minutes)<input className={field} type="number" min="1" max="1440" step="1" required value={duration} onChange={e => setDuration(e.target.value)} /></label></div>{update.error && <ErrorMessage error={update.error} />}<div><button className={primary} disabled={update.isPending}>Save service</button></div></form>}
    {company.services.length ? company.services.map(service => <ServiceCard key={service.id} companyId={company.id} service={service} />) : <Empty text="No services yet. Add your first service to get started." />}
  </div>;
}

function ServiceCard({ companyId, service }: { companyId: string; service: Service }) {
  const [open, setOpen] = useState(false);
  const [prompt, setPrompt] = useState("");
  const [type, setType] = useState<"text" | "number">("text");
  const [required, setRequired] = useState(true);
  const [min, setMin] = useState("0");
  const [max, setMax] = useState("10");
  const [rate, setRate] = useState("0");
  const update = useCompanyUpdate(companyId);
  function addQuestion(event: FormEvent) {
    event.preventDefault();
    update.mutate({ path: `/services/${service.id}/questions`, method: "POST", data: { prompt, type, required, min: type === "number" ? Number(min) : null, max: type === "number" ? Number(max) : null, pricePerUnit: type === "number" ? Number(rate) : 0 } }, { onSuccess: () => { setPrompt(""); setOpen(false); } });
  }
  return <article className={card}><div className="flex flex-wrap justify-between gap-4"><div><p className="text-[10px] font-semibold uppercase tracking-[.16em] text-muted">Service / {service.durationMinutes} min</p><h2 className="mt-2 text-xl font-semibold">{service.name}</h2><p className="mt-2 max-w-2xl text-sm leading-relaxed text-muted">{service.description}</p></div><strong>{money(service.basePrice)}</strong></div><div className="mt-6 border-t border-line pt-5"><div className="flex flex-wrap items-center justify-between gap-3"><h3 className="text-sm font-semibold">Service questions <span className="ml-1 text-muted">({service.questions.length})</span></h3><button type="button" onClick={() => setOpen(value => !value)} className="flex items-center gap-1 text-sm font-semibold text-forest"><Plus size={16} />{open ? "Close form" : "Add question"}</button></div>{service.questions.length ? <ul className="mt-3 divide-y divide-line">{service.questions.map(question => <li key={question.id} className="flex flex-wrap justify-between gap-2 py-3 text-sm"><span>{question.prompt}</span><span className="text-xs text-muted">{question.type} {question.required ? "· required" : "· optional"}</span></li>)}</ul> : <p className="mt-3 text-sm text-muted">No questions added yet.</p>}
    {open && <form onSubmit={addQuestion} className="mt-4 grid gap-4 rounded-xl bg-paper p-4"><label className={label}>Question<input className={field} required maxLength={300} value={prompt} onChange={e => setPrompt(e.target.value)} /></label><label className={label}>Answer type<select className={field} value={type} onChange={e => setType(e.target.value === "number" ? "number" : "text")}><option value="text">Text</option><option value="number">Number with optional per-unit price</option></select></label>{type === "number" && <div className="grid gap-4 sm:grid-cols-3"><label className={label}>Minimum<input className={field} type="number" min="0" max="1000000" step="any" required value={min} onChange={e => setMin(e.target.value)} /></label><label className={label}>Maximum<input className={field} type="number" min={min} max="1000000" step="any" required value={max} onChange={e => setMax(e.target.value)} /></label><label className={label}>Price per unit (USD)<input className={field} type="number" min="0" max="1000000" step="0.01" required value={rate} onChange={e => setRate(e.target.value)} /></label></div>}<label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={required} onChange={e => setRequired(e.target.checked)} /> Required answer</label>{update.error && <ErrorMessage error={update.error} />}<div><button className={primary} disabled={update.isPending}>Save question</button></div></form>}</div></article>;
}

function Settings({ company }: { company: Company }) {
  const [draft, setDraft] = useState(company);
  const update = useCompanyUpdate(company.id);
  const hours = days.map((_, day) => draft.workingHours.find(item => item.day === day) ?? { day, opensAt: null, closesAt: null, isClosed: true });
  function changeHours(day: number, patch: Partial<Company["workingHours"][number]>) {
    setDraft(current => ({ ...current, workingHours: hours.map(item => item.day === day ? { ...item, ...patch } : item) }));
  }
  function save(event: FormEvent) {
    event.preventDefault();
    update.mutate({ path: "/company", method: "PUT", data: { name: draft.name, tagline: draft.tagline, description: draft.description, area: draft.area, workingHours: hours, policies: draft.policies } }, { onSuccess: setDraft });
  }
  return <form onSubmit={save} className="space-y-5"><section className={`${card} grid gap-4`}><div><h2 className="text-xl font-semibold">Company profile</h2><p className="mt-1 text-sm text-muted">This information appears on your website.</p></div><div className="grid gap-4 md:grid-cols-2"><label className={label}>Company name<input className={field} required maxLength={120} value={draft.name} onChange={e => setDraft({ ...draft, name: e.target.value })} /></label><label className={label}>Service area<input className={field} required maxLength={200} value={draft.area} onChange={e => setDraft({ ...draft, area: e.target.value })} /></label><label className={`${label} md:col-span-2`}>Tagline<input className={field} required maxLength={200} value={draft.tagline} onChange={e => setDraft({ ...draft, tagline: e.target.value })} /></label><label className={`${label} md:col-span-2`}>About your company<textarea className={field} required maxLength={2000} rows={3} value={draft.description} onChange={e => setDraft({ ...draft, description: e.target.value })} /></label></div></section>
    <section className={card}><h2 className="text-xl font-semibold">Working hours</h2><p className="mt-1 text-sm text-muted">Times are in {company.timeZone}. Closing time must be after opening time.</p><div className="mt-5 divide-y divide-line">{hours.map(item => <div key={item.day} className="grid items-center gap-3 py-3 sm:grid-cols-[1fr_auto_1fr_1fr]"><span className="text-sm font-semibold">{days[item.day]}</span><label className="flex items-center gap-2 text-xs"><input type="checkbox" checked={!item.isClosed} onChange={e => changeHours(item.day, e.target.checked ? { isClosed: false, opensAt: "09:00", closesAt: "17:00" } : { isClosed: true, opensAt: null, closesAt: null })} /> Open</label><label className="text-xs text-muted">Opens<input aria-label={`${days[item.day]} opening time`} className={`${field} mt-1`} type="time" required={!item.isClosed} disabled={item.isClosed} value={item.opensAt ?? ""} onChange={e => changeHours(item.day, { opensAt: e.target.value })} /></label><label className="text-xs text-muted">Closes<input aria-label={`${days[item.day]} closing time`} className={`${field} mt-1`} type="time" required={!item.isClosed} disabled={item.isClosed} value={item.closesAt ?? ""} onChange={e => changeHours(item.day, { closesAt: e.target.value })} /></label></div>)}</div></section>
    <section className={card}><div className="flex flex-wrap items-center justify-between gap-3"><div><h2 className="text-xl font-semibold">Policies</h2><p className="mt-1 text-sm text-muted">Share the details customers should know before booking.</p></div><button type="button" className="flex items-center gap-1 text-sm font-semibold" onClick={() => setDraft({ ...draft, policies: [...draft.policies, { id: "", title: "", description: "" }] })}><Plus size={16} /> Add policy</button></div><div className="mt-5 space-y-4">{draft.policies.map((policy, index) => <div key={`${policy.id}-${index}`} className="grid gap-3 rounded-xl bg-paper p-4"><label className={label}>Policy title<input className={field} required maxLength={120} value={policy.title} onChange={e => setDraft({ ...draft, policies: draft.policies.map((item, i) => i === index ? { ...item, title: e.target.value } : item) })} /></label><label className={label}>Policy details<textarea className={field} required maxLength={1000} rows={2} value={policy.description} onChange={e => setDraft({ ...draft, policies: draft.policies.map((item, i) => i === index ? { ...item, description: e.target.value } : item) })} /></label><button type="button" className="justify-self-start text-xs font-semibold text-coral" onClick={() => setDraft({ ...draft, policies: draft.policies.filter((_, i) => i !== index) })}>Remove policy</button></div>)}</div></section>
    {update.error && <ErrorMessage error={update.error} />}{update.isSuccess && <p role="status" className="text-sm font-semibold text-forest">Company settings saved.</p>}<button className={primary} disabled={update.isPending}>{update.isPending ? "Saving..." : "Save company settings"}</button>
  </form>;
}
