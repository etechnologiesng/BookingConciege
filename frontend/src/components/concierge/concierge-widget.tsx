import { useEffect, useRef, useState } from "react";
import Image from "next/image";
import { ArrowRight, CalendarDays, CircleHelp, LoaderCircle, Plus, ReceiptText, Send, ShieldCheck, Volume2, VolumeX, X } from "lucide-react";
import { type BookingConciergeState } from "../../hooks/use-booking-concierge";
import { money } from "../../lib/api";
import { BookingDetails } from "./booking-details";
import styles from "./concierge-widget.module.css";
import { MessageContent } from "./message-content";

const viewButton = "rounded-lg px-[9px] py-[7px] text-[11px]";
const widgetNotice = "flex max-h-[125px] shrink-0 items-center gap-2 overflow-y-auto border-b px-4 py-2.5 text-[10px] leading-[1.6]";
const noticeButton = "ml-auto rounded-md border border-current px-[7px] py-[3px] text-[10px] font-medium";

export function ConciergeWidget({ concierge }: { concierge: BookingConciergeState }) {
  const {
    company, companyId, current, aiReady, healthReady, loading, busy, disabled, error,
    draft, setDraft, chatOpen, setChatOpen, chatTab, setChatTab, send, confirm, downloadEstimate, downloadingEstimate, newChat, retry, openChat,
  } = concierge;
  const messages = useRef<HTMLDivElement>(null);
  const audioContext = useRef<AudioContext | null>(null);
  const seenMessageCount = useRef<number | null>(null);
  const [soundEnabled, setSoundEnabled] = useState(true);
  const estimate = current?.estimate;
  const booking = current?.booking;
  const proposal = current?.proposal;
  const prompts = [
    { icon: ReceiptText, title: "Get an estimate", text: company?.services[0]
      ? `I'd like an estimate for ${company.services[0].name}. What details do you need?`
      : "What do you need to know to give me an estimate?" },
    { icon: CalendarDays, title: "Find a time", text: "I'd like to book a service. Can you help me choose a service and find an available time?" },
    { icon: CircleHelp, title: "Our services", text: "What services do you offer, and how do they differ?" },
  ];

  useEffect(() => {
    const viewport = messages.current;
    viewport?.scrollTo({ top: viewport.scrollHeight, behavior: "smooth" });
  }, [current?.messages.length, busy, chatOpen, chatTab, companyId]);

  useEffect(() => {
    const conversationMessages = current?.messages;
    if (!conversationMessages) return;

    const previousCount = seenMessageCount.current;
    seenMessageCount.current = conversationMessages.length;
    const lastMessage = conversationMessages.at(-1);
    if (previousCount === null || conversationMessages.length <= previousCount || lastMessage?.role !== "assistant" || !soundEnabled)
      return;

    const context = audioContext.current;
    if (!context) return;
    if (context.state === "suspended") void context.resume();

    const oscillator = context.createOscillator();
    const volume = context.createGain();
    const now = context.currentTime;
    oscillator.type = "sine";
    oscillator.frequency.setValueAtTime(660, now);
    oscillator.frequency.setValueAtTime(880, now + 0.11);
    volume.gain.setValueAtTime(0.0001, now);
    volume.gain.exponentialRampToValueAtTime(0.055, now + 0.025);
    volume.gain.exponentialRampToValueAtTime(0.0001, now + 0.22);
    oscillator.connect(volume);
    volume.connect(context.destination);
    oscillator.start(now);
    oscillator.stop(now + 0.23);
  }, [current?.messages.length, soundEnabled]);

  function sendWithSound(text: string) {
    if (soundEnabled && typeof window !== "undefined" && window.AudioContext) {
      audioContext.current ??= new window.AudioContext();
      if (audioContext.current.state === "suspended") void audioContext.current.resume();
    }
    send(text);
  }

  if (!chatOpen) {
    return <button onClick={openChat} className="fixed right-6 bottom-6 z-60 flex max-w-[calc(100%-32px)] items-center gap-2.5 rounded-full bg-forest py-2 pl-2 pr-[21px] text-[13px] font-medium text-white shadow-[0_8px_25px_#243e3530] max-sm:right-4 max-sm:bottom-4" aria-label={`Open chat with ${company?.name ?? "your concierge"}`} aria-expanded={false}><Image src="/images/concierge-avatar.svg" alt="" width={36} height={36} className="size-9 shrink-0 rounded-full" /><span>Chat with us</span><span className="ml-1 size-2 rounded-full bg-lime" /></button>;
  }

  return (
    <aside className={`${styles.widget} fixed right-6 bottom-6 z-60 flex flex-col overflow-hidden rounded-[16px] border border-line bg-white shadow-[0_15px_65px_#243e352a] max-sm:right-4 max-sm:bottom-4`} aria-label="Booking concierge">
      <div className="flex shrink-0 items-center gap-3 bg-forest px-5 py-4 text-white">
        <Image src="/images/concierge-avatar.svg" alt="" width={40} height={40} className="size-10 shrink-0 rounded-full" />
        <div className="min-w-0 flex-1">
          <h2 className="truncate text-sm font-semibold">{company?.name ?? "Your concierge"}</h2>
          <p className="mt-1 flex items-center gap-1.5 text-[10px] text-white/70"><span className={`inline-block size-1.5 shrink-0 rounded-full ${!aiReady || loading ? "bg-[#9a9d91]" : "bg-[#44815d]"}`} />{loading ? "AI concierge · connecting" : aiReady ? "AI booking concierge" : "AI concierge · chat not connected"}</p>
        </div>
        <button type="button" onClick={() => setSoundEnabled(enabled => !enabled)} aria-label={soundEnabled ? "Mute chat sounds" : "Enable chat sounds"} aria-pressed={soundEnabled} title={soundEnabled ? "Mute chat sounds" : "Enable chat sounds"} className="rounded-lg p-2 text-white/80 hover:bg-white/10 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white">
          {soundEnabled ? <Volume2 size={17} /> : <VolumeX size={17} />}
        </button>
        <button onClick={() => setChatOpen(false)} aria-label="Minimize chat" className="rounded-lg p-2 text-white/80"><X size={19} /></button>
      </div>
      <div className="flex shrink-0 items-center gap-1 border-b border-line px-4 py-2">
        <button className={`${viewButton} ${chatTab === "chat" ? "bg-sand font-semibold text-ink" : "text-muted"}`} aria-pressed={chatTab === "chat"} onClick={() => setChatTab("chat")}>Conversation</button>
        <button className={`${viewButton} ${chatTab === "details" ? "bg-sand font-semibold text-ink" : "text-muted"}`} aria-pressed={chatTab === "details"} onClick={() => setChatTab("details")}>Booking details{proposal && !booking && <span className="ml-1.5 inline-block size-1.5 rounded-full bg-coral" />}</button>
        <button onClick={newChat} disabled={loading || busy || !current} className="ml-auto rounded-lg p-2 text-muted" title="Start a new conversation" aria-label="New chat"><Plus size={16} /></button>
      </div>
      {error && <div className={`${widgetNotice} border-[#e4bfb6] bg-[#fff0e9] text-[#953d28]`} role="alert"><span className="flex-1">{error}</span><button disabled={loading || busy} onClick={retry} className={noticeButton}>Retry</button></div>}
      {!loading && healthReady && !aiReady && <div className={`${widgetNotice} border-[#dfcaa2] bg-[#fcf4e2] text-[#74532a]`} role="status"><p className="flex-1">AI chat needs an OpenAI connection. Set <code>OpenAI:ApiKey</code> in the API to enable replies.</p><button disabled={busy} onClick={retry} className={noticeButton}>Recheck</button></div>}
      {chatTab === "chat" ? <>
        <div ref={messages} className="min-h-0 flex-1 overflow-y-auto overscroll-contain p-5 [scrollbar-width:thin] max-sm:px-[15px] max-sm:py-[17px]" role="log" aria-label="Chat messages" aria-live="polite" aria-busy={busy || loading}>
          {loading && <div className="flex items-center justify-center gap-2 py-8 text-xs text-muted"><LoaderCircle className="motion-safe:animate-spin" size={17} />Loading your conversation...</div>}
          {current?.messages.map((message, index) => <div className={`mb-6 flex items-start gap-2.5 ${message.role === "assistant" ? "" : styles.user}`} key={`${current.id}:${index}`}>
            {message.role === "assistant" && <Image src="/images/concierge-avatar.svg" alt="" width={28} height={28} className="size-7 shrink-0 rounded-full" />}
            <div className="min-w-0 max-w-[88%]"><p className="mb-1.5 text-[10px] text-muted">{message.role === "assistant" ? "AI concierge" : "You"}</p><MessageContent className={styles.bubble} text={message.text} onChoice={message.role === "assistant" && index === (current.messages.length - 1) && !busy ? sendWithSound : undefined} /></div>
          </div>)}
          {current && current.messages.length <= 1 && <div className="my-5"><p className="mb-3 text-xs text-muted">A few easy places to start:</p><div className="flex flex-wrap gap-2">{prompts.map(({ icon: Icon, title, text }) => <button key={title} disabled={disabled} onClick={() => sendWithSound(text)} className="inline-flex items-center gap-[7px] rounded-[10px] border border-line bg-white px-3 py-2.5 text-[11px] font-medium motion-safe:transition-transform motion-safe:duration-250 motion-safe:ease-[ease] [@media(hover:hover)_and_(pointer:fine)]:enabled:hover:-translate-y-0.5"><Icon size={13} />{title}</button>)}</div></div>}
          {busy && <div className="flex items-center gap-2 py-2 text-xs text-muted"><LoaderCircle size={14} className="motion-safe:animate-spin" />Your concierge is working...</div>}
        </div>
        {estimate && <button className="flex shrink-0 items-center justify-between gap-3 border-t border-line bg-sand px-5 py-3 text-xs" onClick={() => setChatTab("details")}><span>{booking ? "Demo booking confirmed" : proposal ? "Review & confirm your booking" : "View your estimate"} <strong className="ml-1">{money(estimate.total)}</strong></span><ArrowRight size={15} /></button>}
        <form className="shrink-0 border-t border-line bg-white px-[15px] py-[13px]" onSubmit={event => { event.preventDefault(); sendWithSound(draft); }}>
          <div className="flex items-end gap-2 rounded-xl border border-line bg-paper p-2.5 focus-within:border-forest">
            <textarea aria-label="Message your concierge" placeholder="Ask about a service, a price, or a time..." value={draft} maxLength={2000} disabled={disabled} onChange={event => setDraft(event.target.value)} onKeyDown={event => { if (event.key === "Enter" && !event.shiftKey) { event.preventDefault(); event.currentTarget.form?.requestSubmit(); } }} className="block h-14 min-w-0 flex-1 resize-none bg-transparent p-1 text-base leading-relaxed outline-none placeholder:text-muted sm:text-xs" />
            <button type="submit" aria-label="Send message" disabled={disabled || !draft.trim()} className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-forest text-white"><Send size={15} /></button>
          </div>
          <div className="mt-2 flex items-center justify-between gap-2 text-[9px] leading-relaxed text-muted"><p className="flex items-center gap-1"><ShieldCheck size={11} />Your name and email are included with estimates. Never share payment details.</p><span>{draft.length}/2000</span></div>
        </form>
      </> : <BookingDetails company={company} conversation={current} busy={busy} loading={loading} onConfirm={confirm} onDownloadEstimate={downloadEstimate} downloadingEstimate={downloadingEstimate} onBackToChat={() => setChatTab("chat")} />}
      <p className="shrink-0 border-t border-line bg-paper py-2 text-center text-[8px] text-muted">AI concierge · You stay in control</p>
    </aside>
  );
}
