"use client";

import { useEffect } from "react";
import { useBookingConcierge } from "../../hooks/use-booking-concierge";
import { ConciergeWidget } from "../concierge/concierge-widget";
import { pageWidth } from "../ui/classes";
import { BookingSteps, CompanyAbout, CompanyFaq, CompanyFooter, CompanyHeader, CompanyHero, ServiceCatalog, VisitCallToAction } from "./company-sections";
import styles from "./company-sections.module.css";

export function CompanyHome() {
  const concierge = useBookingConcierge();
  const { company, companyLoading, siteError, loading, busy, openChat, askAboutService, retry } = concierge;

  useEffect(() => {
    document.title = company ? `${company.name} | Services & Booking` : "Services & Booking";
  }, [company]);

  return (
    <div className={`${styles.site} min-h-screen`}>
      <a href="#main" className="fixed top-3 left-3 z-100 -translate-y-[160%] rounded-[10px] bg-forest px-5 py-3 text-white focus:translate-y-0">Skip to content</a>
      <CompanyHeader
        company={company}
        companies={concierge.companies}
        companyId={concierge.companyId}
        selectedCompanyId={concierge.selectedCompanyId}
        loading={loading}
        busy={busy}
        onSelectCompany={concierge.selectCompany}
        onOpenChat={openChat}
      />
      <main id="main">
        {siteError && <div className={`${pageWidth} mt-6`}><div className="mb-5 flex flex-wrap items-center gap-3 rounded-xl border border-[#e4bfb6] bg-[#fff0e9] px-5 py-4 text-xs leading-[1.8] text-[#953d28]" role="alert"><span className="flex-1">{siteError}</span><button onClick={retry} disabled={loading} className="ml-auto rounded-md border border-current px-2.5 py-1 text-[11px] font-medium">Retry</button></div></div>}
        <CompanyHero company={company} loading={companyLoading} busy={busy || loading} onOpenChat={openChat} onAskAboutService={askAboutService} />
        <ServiceCatalog company={company} loading={loading} companyLoading={companyLoading} busy={busy} onAskAboutService={askAboutService} />
        <CompanyAbout company={company} onOpenChat={openChat} />
        <BookingSteps />
        <CompanyFaq company={company} onOpenChat={openChat} />
        <VisitCallToAction onOpenChat={openChat} />
      </main>
      <CompanyFooter company={company} />
      <ConciergeWidget concierge={concierge} />
    </div>
  );
}
