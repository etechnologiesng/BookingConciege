type CompanyMarkProps = {
  name?: string;
  className?: string;
};

export function CompanyMark({ name, className }: CompanyMarkProps) {
  const companyName = name?.trim() ?? "";
  const key = companyName.toLowerCase();

  return <svg viewBox="0 0 40 40" className={className} fill="none" aria-hidden="true">
    {key === "sage home care" ? <>
      <path d="M11 34C15 26 21 18 29 7" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" />
      <path d="M18 25C12 25 9 22 9 17c5 0 9 3 9 8ZM22 20c0-6 3-10 8-11 0 5-3 9-8 11ZM27 13c-1-5 0-8 4-11 2 4 0 8-4 11Z" fill="currentColor" />
    </> : key === "tidy & co." ? <>
      <path d="M4 10h22M15 10v23M33 15a11 11 0 1 0 0 15" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" />
      <path d="M8 34h14" stroke="currentColor" strokeWidth="1" />
    </> : key === "paws & polish grooming" ? <>
      <path d="M11 34V7h10c7 0 11 3 11 8s-4 8-11 8H11" stroke="currentColor" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" />
      <path d="M18 29c4 0 7 2 10 5M24 7c2-3 4-4 7-4" stroke="currentColor" strokeWidth="1.4" strokeLinecap="round" />
    </> : <text x="20" y="29" textAnchor="middle" fill="currentColor" fontFamily="Georgia, serif" fontSize="30">{Array.from(companyName)[0]?.toLocaleUpperCase() ?? "C"}</text>}
  </svg>;
}
