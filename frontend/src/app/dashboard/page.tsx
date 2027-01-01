import { Plus_Jakarta_Sans } from "next/font/google";
import { Dashboard } from "../../components/dashboard/dashboard";

const dashboardFont = Plus_Jakarta_Sans({ subsets: ["latin"], display: "swap" });

export default function DashboardPage() {
  return <div className={dashboardFont.className}><Dashboard /></div>;
}
