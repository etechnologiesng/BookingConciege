import { Plus_Jakarta_Sans } from "next/font/google";
import { CompanyHome } from "../components/company-website/company-home";

const siteFont = Plus_Jakarta_Sans({ subsets: ["latin"], display: "swap" });

export default function Home() {
  return <div className={siteFont.className}><CompanyHome /></div>;
}
