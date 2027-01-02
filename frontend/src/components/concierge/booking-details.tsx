import { ArrowRight, CalendarDays, Check, CheckCheck, Download, ReceiptText, Workflow } from "lucide-react";
import { money, slotLabel, type Company, type Conversation } from "../../lib/api";
import { darkButton, finePrint } from "../ui/classes";

type BookingDetailsProps = {
  company: Company | undefined;
  conversation: Conversation | undefined;
  busy: boolean;
  loading: boolean;
  onConfirm: () => void;
  onDownloadEstimate: () => void;
  downloadingEstimate: boolean;
  onBackToChat: () => void;
};

export function BookingDetails({ company, conversation, busy, loading, onConfirm, onDownloadEstimate, downloadingEstimate, onBackToChat }: BookingDetailsProps) {
  const estimate = conversation?.estimate;
  const booking = conversation?.booking;
  const proposal = conversation?.proposal;
  const appointment = booking ?? proposal;
  const service = company?.services.find(item => item.id === estimate?.serviceId);

  return (
    <div className="min-h-0 flex-1 overflow-y-auto overscroll-contain bg-paper p-[15px] [scrollbar-width:thin]">
      <section className={`rounded-[18px] border p-[25px] ${booking ? "border-[#93b69b] bg-[#f5f9f0]" : "border-line bg-white"}`} aria-label="Estimate and booking">
        <div className="flex items-center justify-between gap-3">
          <h3 className="text-sm font-semibold">{booking ? "Demo booking confirmed" : proposal ? "Ready when you are" : "Your estimate"}</h3>
          {booking ? <CheckCheck size={19} /> : <ReceiptText size={19} className="text-muted" />}
        </div>
        {estimate ? <>
          <p className="mt-5 text-lg font-semibold tracking-tight">{estimate.serviceName}</p>
          {(estimate.customerName || estimate.customerEmail) && <dl className="mt-3 space-y-2 border-b border-line pb-3 text-xs text-muted">
            {estimate.customerName && <div className="flex justify-between gap-3"><dt>Prepared for</dt><dd className="font-medium text-ink">{estimate.customerName}</dd></div>}
            {estimate.customerEmail && <div className="flex justify-between gap-3"><dt>Email</dt><dd className="break-all text-right font-medium text-ink">{estimate.customerEmail}</dd></div>}
          </dl>}
          <dl className="mt-3 space-y-2">{Object.entries(estimate.answers).map(([id, value]) => {
            const question = service?.questions.find(item => item.id === id);
            return <div key={id} className="flex justify-between gap-3 text-xs text-muted"><dt>{question?.prompt ?? id}</dt><dd className="shrink-0 font-medium text-ink">{question?.options.find(option => option.value === value)?.label ?? value}</dd></div>;
          })}</dl>
          <div className="mt-5 space-y-3">{estimate.items.map((item, index) => <div className="flex justify-between gap-3 text-xs text-muted" key={`${item.label}:${index}`}><span>{item.label}</span><span className="shrink-0 text-ink">{money(item.amount)}</span></div>)}</div>
          <div className="mt-5 flex items-end justify-between border-t border-dashed border-line pt-5"><span className="text-xs">Estimated total</span><strong className="text-2xl tracking-tight">{money(estimate.total)}<small className="ml-1 text-[9px] font-normal text-muted">USD</small></strong></div>
          <button type="button" className="mt-5 inline-flex w-full items-center justify-center gap-2 rounded-xl border border-line bg-white px-4 py-3 text-xs font-semibold text-ink hover:bg-sand disabled:cursor-wait disabled:opacity-60" disabled={loading || downloadingEstimate || !conversation?.estimatePdfUrl} onClick={onDownloadEstimate}>
            <Download size={15} />{downloadingEstimate ? "Preparing PDF..." : "Download estimate PDF"}
          </button>
          {appointment && <div className="mt-5 flex gap-3 rounded-xl bg-sand p-3"><CalendarDays size={17} className="mt-1 shrink-0" /><div className="text-xs">{slotLabel(appointment.slot)}<p className="mt-1 text-[10px] text-muted">{company?.timeZone}</p></div></div>}
          {booking ? <>
            <p className="mt-5 flex items-center gap-2 text-xs font-medium"><Check size={16} />Saved to the demo schedule</p>
            <p className={finePrint}>Reference: {booking.id.slice(0, 8).toUpperCase()}. No real appointment has been made.</p>
          </> : proposal ? <>
            <button className={`${darkButton} mt-5 w-full text-xs [&]:justify-between`} disabled={busy || loading} onClick={onConfirm}>Confirm demo booking <ArrowRight size={16} /></button>
            <p className={finePrint}>This slot is not held until you confirm.</p>
          </> : <p className={finePrint}>An illustrative estimate, not a binding quote. Ask our concierge for available times.</p>}
        </> : <div className="py-7 text-center">
          <span className="mx-auto flex size-12 items-center justify-center rounded-xl bg-sand text-muted"><ReceiptText size={22} strokeWidth={1.4} /></span>
          <p className="mt-4 font-editorial text-xl italic">Let&apos;s plan your visit.</p>
          <p className="mt-3 text-xs leading-relaxed text-muted">Tell us the service you have in mind.<br />Your itemized estimate will appear here.</p>
          <button onClick={onBackToChat} className="mt-5 text-xs font-semibold underline underline-offset-4">Back to the conversation</button>
        </div>}
      </section>
      <section className="mt-4 rounded-2xl border border-line bg-white p-5">
        <h3 className="flex items-center gap-2 text-xs font-semibold"><Workflow size={15} />Behind the conversation</h3>
        <p className="mt-3 text-[10px] leading-relaxed text-muted">Actual tool results from the latest request.</p>
        {conversation?.activity.length ? <ol className="mt-4 space-y-3">{conversation.activity.map((activity, index) => <li key={index} className="flex gap-2"><span className="mt-0.5 flex size-4 shrink-0 items-center justify-center rounded-full bg-lime"><Check size={10} /></span><div className="min-w-0"><code className="break-words text-[10px]">{activity.name}</code><p className="mt-1 text-[11px] leading-relaxed text-muted">{activity.detail}</p></div></li>)}</ol> : <p className="mt-4 text-xs leading-relaxed text-muted">No tools called yet. Ask for an estimate to see the concierge in action.</p>}
      </section>
    </div>
  );
}
