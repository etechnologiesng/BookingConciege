import { useEffect, useState } from "react";
import Image from "next/image";
import Link from "next/link";
import { ArrowDown, ArrowRight, ArrowUpRight, CalendarDays, Check, Clock3, MapPin, MessageSquare, Plus, ReceiptText, ShieldCheck } from "lucide-react";
import { money, type Company } from "../../lib/api";
import { pageWidth } from "../ui/classes";
import { CompanyMark } from "./company-mark";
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
  { icon: MessageSquare, title: "Tell us what you need", text: "Choose a service or ask the concierge about what you have in mind." },
  { icon: ReceiptText, title: "Review your estimate", text: "Answer a few questions and get an itemized price for your service." },
  { icon: CalendarDays, title: "Choose a time", text: "Explore available appointments and confirm when you're ready." },
];
const primary = `${styles.primary} inline-flex items-center justify-center gap-3 px-5 py-3.5 text-sm font-semibold`;
const heading = "text-[clamp(28px,3vw,40px)] font-bold leading-[1.2] tracking-[-.045em]";
const eyebrow = `${styles.eyebrow} text-xs font-semibold`;
const servicePhotos = new Map([
  ["A bath, blow dry, brush out, and ear cleaning for dogs.", "/images/demo-services/dog-bath.jpg"],
  ["A bath and brush with a haircut shaped to your dog's coat and your requested style.", "/images/demo-services/dog-groom.jpg"],
  ["Routine maintenance cleaning for lived-in homes, including common surfaces, floors, kitchens, and bathrooms.", "/images/demo-services/cleaning-floor.jpg"],
  ["Everyday residential cleaning focused on maintaining kitchens, bathrooms, floors, and reachable surfaces.", "/images/demo-services/cleaning-floor.jpg"],
  ["A more detailed cleaning for buildup and less frequently cleaned areas, in addition to routine cleaning tasks.", "/images/demo-services/cleaning-detail.jpg"],
  ["A detailed residential cleaning visit that adds extra attention to buildup and hard-to-reach or infrequently cleaned areas.", "/images/demo-services/cleaning-detail.jpg"],
]);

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

  return <>
    <div className={styles.demoBar}>
      <div className={`${pageWidth} flex flex-wrap items-center justify-between gap-2 py-2`}>
        <p className="text-[11px]"><strong>Demo website</strong><span className="ml-2 hidden sm:inline">Fictional businesses. No real appointments or payments.</span></p>
        <div className="flex items-center gap-2"><label htmlFor="company" className="text-[11px] font-medium">Switch website</label>
          <select id="company" className={styles.companySelect} value={companyId} disabled={busy || loading || !companies.length} onChange={event => onSelectCompany(event.target.value)}>
            {!companies.length && <option value="">{loading ? "Loading..." : "No companies"}</option>}
            {selectedCompanyId && !company && <option value={selectedCompanyId}>Company unavailable</option>}
            {companies.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
          </select>
        </div>
      </div>
    </div>
    <header className={`${styles.header} sticky top-0 z-50 focus-within:translate-y-0 motion-safe:transition-transform motion-safe:duration-200 ${hidden ? "-translate-y-full" : ""}`}>
      <div className={`${styles.headerContent} ${pageWidth} flex min-h-[76px] items-center justify-between gap-3 py-3`}>
        <a className={`${styles.brand} flex min-w-0 items-center gap-2.5 text-base font-bold tracking-tight sm:text-lg`} href="#main" aria-label={`${company?.name ?? "Service company"} home`}>
          <CompanyMark name={company?.name} className={styles.brandMark} />
          <span className={`${styles.brandName} [overflow-wrap:anywhere]`}>{company?.name ?? "Service company"}</span>
        </a>
        <nav aria-label="Main navigation" className="hidden items-center gap-8 text-sm font-medium lg:flex">
          <a href="#services" className={styles.navLink}>Services</a>
          <a href="#about" className={styles.navLink}>About</a>
          <a href="#faq" className={styles.navLink}>FAQs</a>
          <Link href={`/dashboard?company=${encodeURIComponent(companyId)}`} className={styles.navLink}>Dashboard</Link>
        </nav>
        <div className={`${styles.headerActions} flex shrink-0 items-center gap-3`}>
          <Link href={`/dashboard?company=${encodeURIComponent(companyId)}`} className="text-xs font-semibold lg:hidden">Dashboard</Link>
          <button onClick={onOpenChat} className={`${primary} max-sm:px-3 max-sm:py-3 max-sm:text-xs`}>Book a service <ArrowUpRight size={15} /></button>
        </div>
      </div>
    </header>
  </>;
}

export function CompanyHero({ company, loading, busy, onOpenChat, onAskAboutService }: CompanySectionProps & {
  loading: boolean; busy: boolean; onAskAboutService: (name: string) => void;
}) {
  const heroPhoto = company?.services.map(service => servicePhotos.get(service.description)).find(Boolean);

  return <>
    <section className={`${styles.hero} border-b border-line`} aria-labelledby="hero-title">
      <div className={`${pageWidth} grid items-center gap-10 py-14 lg:min-h-[550px] lg:grid-cols-[1.05fr_.8fr] lg:gap-20 lg:py-20`}>
        <div className="max-w-2xl motion-safe:animate-enter">
          <p className={`${eyebrow} flex items-center gap-2`}><MapPin size={15} />{company ? `Serving ${company.area}` : "Your local service company"}</p>
          <h1 id="hero-title" className="mt-5 text-[clamp(38px,4.7vw,64px)] leading-[1.1] font-bold tracking-[-.055em]">{company?.tagline ?? (loading ? "Good service starts here." : "Find the right service for you.")}</h1>
          <p className="mt-6 max-w-xl text-base leading-[1.8] text-muted">{company?.description ?? "Explore services, get a clear estimate, and find a time that works for you."}</p>
          <div className="mt-8 flex flex-wrap items-center gap-5">
            <button onClick={onOpenChat} className={primary}>Get an estimate <ArrowUpRight size={16} /></button>
            <a href="#services" className="inline-flex items-center gap-2 text-sm font-semibold">Explore services <ArrowDown size={16} /></a>
          </div>
          <p className="mt-7 flex items-center gap-2 text-xs text-muted"><ShieldCheck size={16} />Review your estimate before confirming a booking.</p>
        </div>
        <div className={`${styles.heroPanel} motion-safe:animate-enter motion-safe:[animation-delay:.1s]`}>
          {heroPhoto && <div className={styles.heroPhoto}><Image src={heroPhoto} alt="" fill sizes="(max-width: 1023px) 100vw, 40vw" className={styles.photo} /><span>Stock photo</span></div>}
          <div className="flex items-start justify-between gap-4"><div><p className={eyebrow}>GET STARTED</p><h2 className="mt-2 text-xl font-bold tracking-tight">What can we help with?</h2><p className="mt-2 text-sm leading-relaxed text-muted">Choose a service to ask about pricing and availability.</p></div><span className={styles.panelIcon}><CalendarDays size={20} /></span></div>
          <div className="mt-6 border-t border-line">
            {company?.services.slice(0, 3).map(service => <button key={service.id} onClick={() => onAskAboutService(service.name)} disabled={busy} className={styles.heroService}><span><strong>{service.name}</strong><small>{service.durationMinutes} min · Base price {money(service.basePrice)}</small></span><ArrowUpRight size={17} /></button>)}
            {!company && <p className="py-6 text-sm text-muted">{loading ? "Loading services..." : "Services are currently unavailable."}</p>}
            {company && !company.services.length && <p className="py-6 text-sm text-muted">Services are currently being updated.</p>}
          </div>
          <div className={styles.panelFooter}><MessageSquare size={16} /><span>Not sure? <button onClick={onOpenChat}>Ask the concierge</button></span><ArrowRight size={15} /></div>
        </div>
      </div>
    </section>
    <div className={styles.benefitBar}><div className={`${pageWidth} grid gap-4 py-5 sm:grid-cols-3`}>
      <span><ReceiptText size={17} /> Clear, itemized estimates</span><span><CalendarDays size={17} /> Company-local scheduling</span><span><ShieldCheck size={17} /> You confirm every booking</span>
    </div></div>
  </>;
}

type ServiceCatalogProps = {
  company: Company | undefined;
  loading: boolean;
  companyLoading: boolean;
  busy: boolean;
  onAskAboutService: (name: string) => void;
};

export function ServiceCatalog({ company, loading, companyLoading, busy, onAskAboutService }: ServiceCatalogProps) {
  return <section id="services" className={`${pageWidth} py-16 lg:py-24`} aria-labelledby="services-title">
    <div className="flex flex-wrap items-end justify-between gap-5"><div><p className={`${eyebrow} mb-3`}>OUR SERVICES</p><h2 id="services-title" className={heading}>Find the right service.</h2></div><p className="max-w-sm text-sm leading-relaxed text-muted">Explore the services at {company?.name ?? "our company"} and ask for an estimate tailored to your needs.</p></div>
    <div className="mt-9 grid gap-4 md:grid-cols-2">{company?.services.map((service, index) => {
      const photo = servicePhotos.get(service.description);
      return <article className={styles.serviceCard} key={service.id}>
      <div className={styles.servicePhoto} aria-hidden="true">{photo ? <Image src={photo} alt="" fill sizes="(max-width: 767px) 100vw, 50vw" className={styles.photo} /> : <div className={styles.servicePlaceholder}><span>THE SERVICE</span><strong>{String(index + 1).padStart(2, "0")}</strong></div>}</div>
      <div className="flex items-center justify-between gap-3"><span className={styles.serviceNumber}>{String(index + 1).padStart(2, "0")}</span><span className="flex items-center gap-1.5 text-xs text-muted"><Clock3 size={15} />{service.durationMinutes} min</span></div>
      <h3 className="mt-6 text-xl font-bold tracking-tight">{service.name}</h3><p className="mt-3 flex-1 text-sm leading-[1.8] text-muted">{service.description}</p>
      <div className="mt-7 flex flex-wrap items-end justify-between gap-3 border-t border-line pt-5"><div><p className="text-xs text-muted">Base price</p><p className="mt-1 text-lg font-bold">{money(service.basePrice)} <span className="text-xs font-normal text-muted">USD</span></p></div><button className={styles.textButton} disabled={loading || busy} onClick={() => onAskAboutService(service.name)}>Ask about service <ArrowRight size={16} /></button></div>
      <p className="mt-3 text-xs leading-relaxed text-muted">Your final estimate depends on your answers.</p>
    </article>})}</div>
    {!company && <p className="mt-8 text-sm text-muted">{companyLoading ? "Loading our services..." : "Services are currently unavailable."}</p>}
    {company && !company.services.length && <p className="mt-8 text-sm text-muted">Our service catalog is being updated. Please check back soon.</p>}
  </section>;
}

export function CompanyAbout({ company, onOpenChat }: CompanySectionProps) {
  return <section id="about" className={styles.about} aria-labelledby="about-title">
    <div className={`${pageWidth} grid gap-10 py-16 lg:grid-cols-[1fr_.85fr] lg:gap-20 lg:py-20`}>
      <div><p className={`${eyebrow} mb-3`}>ABOUT US</p><h2 id="about-title" className={heading}>Get to know {company?.name ?? "your service company"}</h2><p className="mt-5 max-w-xl text-sm leading-[1.9] text-muted">{company?.description}</p>{company && <p className="mt-6 flex items-center gap-2 text-sm font-medium"><MapPin size={17} />Serving {company.area}</p>}<button className={`${styles.textButton} mt-7`} onClick={onOpenChat}>Ask us a question <ArrowRight size={16} /></button></div>
      <div className={styles.hoursCard}><div className="mb-5 flex items-center justify-between"><div><h3 className="text-base font-bold">Working hours</h3><p className="mt-1 text-xs text-muted">{company?.timeZone}</p></div><span className={styles.panelIcon}><Clock3 size={18} /></span></div>{company?.workingHours.length ? company.workingHours.map(hours => <p key={hours.day} className="flex justify-between gap-4 border-b border-line py-3 text-sm"><span>{days[hours.day]}</span><span className="text-muted">{hours.isClosed ? "Closed" : `${hours.opensAt} – ${hours.closesAt}`}</span></p>) : <p className="text-sm text-muted">Working hours are currently unavailable.</p>}<p className="mt-4 text-xs leading-relaxed text-muted">Appointment availability depends on the selected service.</p></div>
    </div>
  </section>;
}

export function BookingSteps() {
  return <section className={`${pageWidth} py-16 lg:py-20`} aria-labelledby="steps-title">
    <p className={`${eyebrow} mb-3`}>HOW IT WORKS</p><h2 id="steps-title" className={heading}>Booking, made straightforward.</h2>
    <div className="mt-9 grid gap-6 md:grid-cols-3">{steps.map(({ icon: Icon, title, text }, index) => <article key={title} className={styles.step}><div className="flex items-center justify-between"><span className={styles.panelIcon}><Icon size={19} /></span><span className="text-xs font-semibold text-muted">0{index + 1}</span></div><h3 className="mt-6 text-base font-bold">{title}</h3><p className="mt-2 max-w-xs text-sm leading-[1.8] text-muted">{text}</p></article>)}</div>
  </section>;
}

export function CompanyFaq({ company, onOpenChat }: CompanySectionProps) {
  return <section id="faq" className={`${pageWidth} pb-20`} aria-labelledby="faq-title">
    <div className="grid gap-8 border-t border-line pt-14 lg:grid-cols-[.8fr_1.2fr]"><div><p className={`${eyebrow} mb-3`}>GOOD TO KNOW</p><h2 id="faq-title" className={heading}>Questions &amp; policies.</h2><p className="mt-4 max-w-xs text-sm leading-[1.8] text-muted">Find details about services and company policies, or ask the concierge.</p><button onClick={onOpenChat} className={`${styles.textButton} mt-6`}>Ask a question <ArrowRight size={16} /></button></div>
      <div className={styles.faqList}>{company?.policies.map(policy => <details key={policy.id} className={styles.informationDetails}><summary>{policy.title}<Plus size={17} /></summary><p>{policy.description}</p></details>)}{company?.services.map(service => service.faqs.map(faq => <details key={`${service.id}:${faq.question}`} className={styles.informationDetails}><summary>{faq.question}<Plus size={17} /></summary><p className="!pb-0 text-xs font-semibold">{service.name}</p><p>{faq.answer}</p></details>))}</div>
    </div>
  </section>;
}

export function VisitCallToAction({ onOpenChat }: { onOpenChat: () => void }) {
  return <section className={styles.cta}><div className={`${pageWidth} flex flex-col items-start justify-between gap-6 py-12 md:flex-row md:items-center`}><div><p className={`${eyebrow} mb-3`}>READY WHEN YOU ARE</p><h2 className={heading}>Let&apos;s plan your next service.</h2><p className="mt-3 text-sm text-muted">Get an estimate and explore available appointment times.</p></div><button onClick={onOpenChat} className={primary}>Start a conversation <ArrowUpRight size={16} /></button></div></section>;
}

export function CompanyFooter({ company }: { company: Company | undefined }) {
  return <footer className="border-t border-line bg-white"><div className={`${pageWidth} flex flex-col justify-between gap-5 py-8 pb-24 md:flex-row md:items-center`}><div><a href="#main" className={`${styles.brand} flex items-center gap-2.5`}><CompanyMark name={company?.name} className={styles.brandMark} /><span className={styles.brandName}>{company?.name ?? "Your service company"}</span></a><p className="mt-2 text-xs text-muted">{company?.tagline}</p></div><p className="flex items-center gap-2 text-xs text-muted"><Check size={14} />{company?.area} · Fictional business · Demo bookings only</p></div></footer>;
}
