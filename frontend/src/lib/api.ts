export type Service = { id: string; name: string; basePrice: number; perBedroom: number; perBathroom: number };
export type Company = { id: string; name: string; tagline: string; area: string; timeZone: string; services: Service[] };
export type Estimate = {
  serviceId: string; serviceName: string; bedrooms: number; bathrooms: number;
  items: { label: string; amount: number }[]; total: number;
};
export type Proposal = { id: string; slot: string; estimate: Estimate };
export type Booking = { id: string; companyId: string; conversationId: string; slot: string; estimate: Estimate };
export type Conversation = {
  id: string; companyId: string;
  messages: { role: string; text: string }[];
  activity: { name: string; detail: string }[];
  estimate: Estimate | null; proposal: Proposal | null; booking: Booking | null;
};

export class ApiError extends Error {
  constructor(message: string, public status: number) { super(message); }
}

export async function api<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`/api${path}`, {
    ...init,
    headers: { "Content-Type": "application/json", ...init?.headers },
  });
  if (!response.ok) {
    const contentType = response.headers.get("content-type") ?? "";
    const problem = contentType.includes("json") ? await response.json() : null;
    throw new ApiError(
      problem?.detail ?? (response.status === 429
        ? "Demo request limit reached. Please wait a minute."
        : `The API could not complete this request (${response.status}). Check that the .NET backend is running.`),
      response.status,
    );
  }
  return response.json() as Promise<T>;
}

export const money = (amount: number) => new Intl.NumberFormat("en-US", {
  style: "currency", currency: "USD", maximumFractionDigits: 0,
}).format(amount);

// Slots are company-local wall times, not timestamps in the visitor's timezone.
export const slotLabel = (slot: string) => new Intl.DateTimeFormat("en-US", {
  weekday: "short", month: "short", day: "numeric", hour: "numeric", minute: "2-digit", timeZone: "UTC",
}).format(new Date(`${slot}:00Z`));
