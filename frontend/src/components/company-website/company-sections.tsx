import { useEffect, useState } from "react";
import { ArrowDown, ArrowRight, ArrowUpRight, CalendarDays, Clock3, MapPin, MessageSquare, Plus, ReceiptText, ShieldCheck, Sparkles, Store } from "lucide-react";
import { money, type Company } from "../../lib/api";
import { button, darkButton, eyebrow, pageWidth, sectionTitle } from "../ui/classes";
import styles from "./company-sections.module.css";

type CompanySectionProps = { company: Company | undefined; onOpenChat: () => void };
type CompanyHeaderProps = CompanySectionProps & {
  companies: Company[];
  companyId: string;
  selectedCompanyId: string;
  loading: boolean;
  busy: boolean;
  onSelectCompany: (id: string) => void;
};

const days = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
const steps = [
  { icon: MessageSquare, title: "Tell us what you need.", text: "Ask about a service or tell our concierge what you have in mind." },
  { icon: ReceiptText, title: "Get a clear estimate.", text: "Answer a few service-specific questions. We'll break down the price for you." },
  { icon: CalendarDays, title: "Find your perfect time.", text: "Review available appointments and confirm when you're ready." },
];
const informationDetails = `${styles.informationDetails} rounded-[14px] border border-line bg-[#ffffff60] px-6 py-5`;

export function CompanyHeader({ company, companies, companyId, selectedCompanyId, loading, busy, onSelectCompany, onOpenChat }: CompanyHeaderProps) {
  const [hidden, setHidden] = useState(false);

  useEffect(() => {
    let previous = window.scrollY;
    function onScroll() {
      const next = window.scrollY;
      if (Math.abs(next - previous) < 8) return;
      setHidden(next > 100 && next > previous);
      previous = next;
    }
    window.addEventListener("scroll", onScroll, { passive: true });
    return () => window.removeEventListener("scroll", onScroll);
  }, []);

  return (
    <>
      <div className="bg-forest text-[#ffffffb0]">
        <div className={`${pageWidth} flex flex-wrap items-center justify-between gap-2 py-2`}>
          <p className="text-[10px] tracking-wide"><strong>DEMO WEBSITE</strong><span className="ml-3 hidden sm:inline">Fictional businesses. No real appointments or payments.</span></p>
          <div className="flex items-center gap-2">
            <label htmlFor="company" className="text-[10px] font-medium">Switch website</label>
            <select id="company" className="max-w-48 rounded-md border border-white/20 bg-forest px-2 py-1 text-xs text-white" value={companyId} disabled={busy || loading || !companies.length} onChange={event => onSelectCompany(event.target.value)}>
              {!companies.length && <option value="">{loading ? "Loading..." : "No companies"}</option>}
              {selectedCompanyId && !company && <option value={selectedCompanyId}>Company unavailable</option>}
              {companies.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
            </select>
          </div>
        </div>
      </div>
      <header className={`sticky top-0 z-50 border-b border-line bg-[#faf9f6ed] backdrop-blur-[16px] focus-within:translate-y-0 motion-safe:transition-transform motion-safe:duration-250 motion-safe:ease-[ease] ${hidden ? "-translate-y-full" : ""}`}>
        <div className={`${pageWidth} flex h-22 items-center justify-between gap-4 max-sm:h-[72px]`}>
          <a className="flex min-w-0 items-center gap-[11px] text-[25px] leading-[1.2] font-semibold tracking-[-.05em] max-sm:gap-[7px] max-sm:text-lg" href="#main" aria-label={`${company?.name ?? "Service company"} home`}>
            <span className="grid size-[34px] shrink-0 place-items-center rounded-[10px] bg-forest font-editorial text-xl text-lime italic">{company?.name.slice(0, 1) ?? <Store size={20} />}</span>
            <span className="[overflow-wrap:anywhere]">{company?.name ?? "Your service company"}<span className="text-coral">.</span></span>
          </a>
          <nav aria-label="Main navigation" className="hidden items-center gap-8 text-sm font-medium lg:flex">
            <a href="#services" className={`${styles.navLink} relative`}>Our services</a>
            <a href="#about" className={`${styles.navLink} relative`}>About us</a>
            <a href="#faq" className={`${styles.navLink} relative`}>Good to know</a>
          </nav>
          <button onClick={onOpenChat} className={`${darkButton} text-sm max-sm:gap-[7px] max-sm:px-[13px] max-sm:py-[11px] max-sm:text-[11px]`}>Book a service <ArrowUpRight size={16} /></button>
        </div>
      </header>
    </>
  );
}

export function CompanyHero({ company, loading, onOpenChat }: CompanySectionProps & { loading: boolean }) {
  return (
    <>
      <section className={`${pageWidth} relative grid items-center gap-12 py-16 lg:min-h-[670px] lg:grid-cols-[1.15fr_1fr] lg:py-20`} aria-labelledby="hero-title">
        <div className="relative z-10">
          <span className="inline-flex items-center gap-2 rounded-full border border-line px-[13px] py-2 text-[9px] font-semibold tracking-[.13em]"><MapPin size={12} />{company ? `AT YOUR SERVICE IN ${company.area.toUpperCase()}` : "GETTING TO KNOW YOUR COMPANY"}</span>
          <h1 id="hero-title" className="mt-8 text-[clamp(46px,5.7vw,80px)] leading-[1.05] font-medium tracking-[-.06em] motion-safe:animate-enter max-sm:text-[clamp(42px,10.5vw,64px)]">{company?.tagline ?? (loading ? "Good service starts here." : "Let's find your service company.")}</h1>
          <p className="mt-7 max-w-lg text-base leading-relaxed text-muted motion-safe:animate-enter motion-safe:[animation-delay:.12s]">{company?.description ?? "Explore our services, get a clear estimate, and find a time that works for you."}</p>
          <div className="mt-9 flex flex-wrap items-center gap-5">
            <button onClick={onOpenChat} className={darkButton}>Find your next appointment <ArrowUpRight size={18} /></button>
            <a href="#services" className="flex items-center gap-2 text-sm font-medium">Explore our services <ArrowDown size={16} /></a>
          </div>
          <p className="mt-7 flex items-center gap-2 text-xs text-muted motion-safe:animate-enter motion-safe:[animation-delay:.12s]"><MessageSquare size={15} />Have a question? Our concierge is right here to help.</p>
        </div>
        <div className={`${styles.heroArt} motion-safe:animate-enter motion-safe:[animation-delay:.2s]`} aria-label={`${company?.name ?? "Company"} service overview`}>
          <div className={`${styles.orbit} ${styles.orbitOne}`} /><div className={`${styles.orbit} ${styles.orbitTwo}`} />
          <Sparkles className={`${styles.sparkle} motion-safe:animate-float`} size={38} strokeWidth={1.2} />
          <span className={styles.artLabel}>GOOD CARE. A SIMPLER DAY.</span>
          <div className={`${styles.artNote} ${styles.noteTop}`}><span className="grid size-[38px] place-items-center rounded-xl bg-[#f4e7da] text-coral"><Store size={18} /></span><div><span className="text-xs text-muted">A little introduction</span><p className="mt-1 text-sm font-semibold">{company?.name ?? "Your local service company"}</p></div></div>
          <div className={styles.illustration}>
            <div className="flex items-center justify-between"><span className="text-xs uppercase tracking-[.18em] text-white/60">Made for your everyday</span><Sparkles size={20} className="text-lime" /></div>
            <div className="my-7 font-editorial text-[42px] italic leading-[1.1] tracking-tight text-lime">{company?.name ?? "Good service."}</div>
            <div className={styles.illustrationPath}>{company?.services.slice(0, 3).map((service, index) => <div key={service.id} className="flex items-center gap-3"><span>{String(index + 1).padStart(2, "0")}</span><p className="min-w-0 flex-1">{service.name}</p><strong className="shrink-0 text-xs font-medium text-lime">{money(service.basePrice)}</strong></div>)}</div>
            <p className="mt-6 border-t border-white/15 pt-5 text-xs leading-relaxed text-white/60">Base prices in USD. Ask us for an estimate tailored to your service.</p>
            <button onClick={onOpenChat} className="mt-5 flex items-center gap-2 text-xs text-lime">Let&apos;s plan your visit <ArrowUpRight size={14} /></button>
          </div>
          <div className={`${styles.artNote} ${styles.noteBottom}`}><span className="flex size-10 items-center justify-center rounded-full bg-lime"><CalendarDays size={18} /></span><div><p className="text-sm font-semibold">A time that works for you.</p><span className="text-xs text-muted">Ask us about available appointments.</span></div></div>
        </div>
      </section>
      <div className="border-y border-line bg-white/40"><div className={`${pageWidth} flex flex-wrap items-center justify-between gap-x-8 gap-y-4 py-6 text-sm`}>
        <span className={eyebrow}>{company?.name ?? "OUR PROMISE"} / A SIMPLER WAY TO BOOK</span>
        <span className="flex items-center gap-2"><ReceiptText size={17} className="text-muted" /> Itemized estimates</span>
        <span className="flex items-center gap-2"><CalendarDays size={17} className="text-muted" /> Company-local scheduling</span>
        <span className="flex items-center gap-2"><ShieldCheck size={17} className="text-muted" /> You confirm every booking</span>
      </div></div>
    </>
  );
}

type ServiceCatalogProps = {
  company: Company | undefined;
  loading: boolean;
  companyLoading: boolean;
  busy: boolean;
  onAskAboutService: (name: string) => void;
};

export function ServiceCatalog({ company, loading, companyLoading, busy, onAskAboutService }: ServiceCatalogProps) {
  return (
    <section id="services" className={`${pageWidth} py-16 lg:py-24`} aria-labelledby="services-title">
      <div className="flex flex-wrap items-end justify-between gap-6"><div><p className={`${eyebrow} mb-4`}>WHAT WE CAN DO FOR YOU</p><h2 id="services-title" className={sectionTitle}>Good care starts with<br /><span className="font-editorial italic">the right service.</span></h2></div><p className="max-w-xs text-sm leading-relaxed text-muted">Explore the services at {company?.name ?? "our company"}. Not sure where to start? Just ask our concierge.</p></div>
      <div className="mt-10 grid gap-5 md:grid-cols-2">{company?.services.map((service, index) => <article className="flex flex-col rounded-[18px] border border-line bg-paper p-7 motion-safe:transition-transform motion-safe:duration-250 motion-safe:ease-[ease] max-sm:p-[23px] [@media(hover:hover)_and_(pointer:fine)]:hover:-translate-y-[3px]" key={service.id}>
        <div className="flex items-center justify-between"><span className={eyebrow}>SERVICE / {String(index + 1).padStart(2, "0")}</span><ArrowUpRight size={22} strokeWidth={1.2} className="text-muted" /></div>
        <h3 className="mt-6 text-2xl font-semibold tracking-tight">{service.name}</h3><p className="mt-3 flex-1 text-sm leading-relaxed text-muted">{service.description}</p>
        <div className="mt-6 flex flex-wrap items-center gap-4 border-t border-line pt-5"><p className="text-sm"><span className="text-muted">Base price </span><strong>{money(service.basePrice)}</strong><span className="text-xs text-muted"> USD</span></p><span className="flex items-center gap-1.5 text-xs text-muted"><Clock3 size={14} />{service.durationMinutes} min</span></div>
        <p className="mt-2 text-xs leading-relaxed text-muted">Your final estimate depends on your answers to this service&apos;s questions.</p>
        <button className="mt-5 flex items-center justify-between text-sm font-semibold" disabled={loading || busy} onClick={() => onAskAboutService(service.name)}>Ask about this service <ArrowRight size={17} /></button>
      </article>)}</div>
      {!company && <p className="mt-8 text-sm text-muted">{companyLoading ? "Loading our services..." : "Services are currently unavailable."}</p>}
      {company && !company.services.length && <p className="mt-8 text-sm text-muted">Our service catalog is being updated. Please check back soon.</p>}
    </section>
  );
}

export function CompanyAbout({ company, onOpenChat }: CompanySectionProps) {
  return (
    <section id="about" className="border-y border-line bg-sand" aria-labelledby="about-title">
      <div className={`${pageWidth} grid gap-12 py-16 lg:grid-cols-2 lg:py-20`}>
        <div><p className={`${eyebrow} mb-4`}>A LITTLE ABOUT US</p><h2 id="about-title" className={sectionTitle}>Hello from<br /><span className="font-editorial italic">{company?.name ?? "your service company"}.</span></h2><p className="mt-6 text-sm leading-relaxed text-muted">{company?.description}</p>{company && <p className="mt-6 flex items-center gap-2 text-sm"><MapPin size={16} />Proudly serving {company.area}</p>}<button className="mt-8 flex items-center gap-2 text-sm font-semibold" onClick={onOpenChat}>Let&apos;s talk about what you need <ArrowUpRight size={16} /></button></div>
        <div className="rounded-2xl border border-line bg-paper p-7"><div className="mb-6 flex items-center justify-between"><h3 className="text-lg font-semibold">Our working hours</h3><Clock3 size={20} className="text-muted" /></div>{company?.workingHours.length ? company.workingHours.map(hours => <p key={hours.day} className="flex justify-between gap-4 border-b border-line/60 py-3 text-sm"><span>{days[hours.day]}</span><span className="text-muted">{hours.isClosed ? "Closed" : `${hours.opensAt} - ${hours.closesAt}`}</span></p>) : <p className="text-sm text-muted">Working hours are currently unavailable.</p>}<p className="mt-5 text-xs leading-relaxed text-muted">{company?.timeZone}. Available appointments depend on the selected service. Ask our concierge to find a time.</p></div>
      </div>
    </section>
  );
}

export function BookingSteps() {
  return (
    <section className={`${pageWidth} py-16 lg:py-20`} aria-labelledby="steps-title">
      <p className={`${eyebrow} mb-4`}>WE KEEP BOOKING SIMPLE</p><h2 id="steps-title" className={sectionTitle}>From a question to <span className="font-editorial italic">all sorted.</span></h2>
      <div className="mt-10 grid gap-8 md:grid-cols-3">{steps.map(({ icon: Icon, title, text }, index) => <article key={title} className="border-t border-line py-[25px]"><div className="flex items-center justify-between"><span className="grid size-[50px] place-items-center rounded-2xl border border-line"><Icon size={22} strokeWidth={1.5} /></span><span className="font-editorial text-3xl italic text-muted/50">0{index + 1}</span></div><h3 className="mt-7 text-lg font-semibold tracking-tight">{title}</h3><p className="mt-3 max-w-xs text-sm leading-relaxed text-muted">{text}</p></article>)}</div>
    </section>
  );
}

export function CompanyFaq({ company, onOpenChat }: CompanySectionProps) {
  return (
    <section id="faq" className={`${pageWidth} pb-20`} aria-labelledby="faq-title">
      <div className="grid gap-8 border-t border-line pt-12 lg:grid-cols-[.8fr_1.2fr]"><div><p className={`${eyebrow} mb-4`}>BEFORE WE SEE YOU</p><h2 id="faq-title" className={sectionTitle}>A few things<br /><span className="font-editorial italic">worth knowing.</span></h2><p className="mt-5 max-w-xs text-sm leading-relaxed text-muted">More questions? Our concierge can help with services, pricing, and booking.</p><button onClick={onOpenChat} className={`${darkButton} mt-6 text-sm`}>Ask us anything <MessageSquare size={16} /></button></div><div className="space-y-3">{company?.policies.map(policy => <details key={policy.id} className={informationDetails}><summary>{policy.title}<Plus size={16} /></summary><p className="pt-5 text-sm leading-relaxed text-muted">{policy.description}</p></details>)}{company?.services.map(service => service.faqs.map(faq => <details key={`${service.id}:${faq.question}`} className={informationDetails}><summary>{faq.question}<Plus size={16} /></summary><p className="pt-4 text-[10px] uppercase tracking-wider text-muted">{service.name}</p><p className="pt-2 text-sm leading-relaxed text-muted">{faq.answer}</p></details>))}</div></div>
    </section>
  );
}

export function VisitCallToAction({ onOpenChat }: { onOpenChat: () => void }) {
  return <section className="bg-forest text-white"><div className={`${pageWidth} flex flex-col items-start justify-between gap-7 py-14 md:flex-row md:items-center`}><div><p className={`${eyebrow} text-white/60`}>YOUR NEXT VISIT STARTS HERE</p><h2 className={`${sectionTitle} mt-4`}>Make room for <span className="font-editorial italic text-lime">a simpler day.</span></h2></div><button onClick={onOpenChat} className={`${button} bg-lime text-forest`}>Let&apos;s book your service <ArrowUpRight size={18} /></button></div></section>;
}

export function CompanyFooter({ company }: { company: Company | undefined }) {
  return <footer className="border-t border-line"><div className={`${pageWidth} flex flex-col justify-between gap-5 py-8 pb-24 md:flex-row md:items-center`}><div><a href="#main" className="text-lg font-semibold tracking-tight">{company?.name ?? "Your service company"}<span className="text-coral">.</span></a><p className="mt-2 text-xs text-muted">{company?.tagline}</p></div><p className="text-xs text-muted">{company?.area}<span className="mx-2">/</span>Fictional business · Demo bookings only</p></div></footer>;
}
