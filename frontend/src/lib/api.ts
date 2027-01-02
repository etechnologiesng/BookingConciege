import axios, { type AxiosRequestConfig } from "axios";

export type ServiceQuestion = {
  id: string; prompt: string; type: string; required: boolean;
  min: number | null; max: number | null; pricePerUnit: number;
  options: { value: string; label: string; priceAdjustment: number }[];
};
export type Service = {
  id: string; name: string; description: string; basePrice: number; durationMinutes: number;
  questions: ServiceQuestion[]; faqs: { question: string; answer: string }[];
};
export type Company = {
  id: string; name: string; tagline: string; description: string; area: string; timeZone: string;
  workingHours: { day: number; opensAt: string | null; closesAt: string | null; isClosed: boolean }[];
  policies: { id: string; title: string; description: string }[]; services: Service[];
};
export type Estimate = {
  serviceId: string; serviceName: string; answers: Record<string, string>;
  items: { label: string; amount: number }[]; total: number; customerName: string | null; customerEmail: string | null;
};
export type Proposal = { id: string; slot: string; estimate: Estimate };
export type Booking = { id: string; companyId: string; conversationId: string; slot: string; estimate: Estimate };
export type Conversation = {
  id: string; companyId: string;
  messages: { role: string; text: string }[];
  activity: { name: string; detail: string }[];
  estimate: Estimate | null; proposal: Proposal | null; booking: Booking | null;
  estimatePdfUrl: string | null;
};
export type ConversationSession = { conversation: Conversation; accessToken: string };

export class ApiError extends Error {
  constructor(message: string, public status: number) { super(message); }
}

const client = axios.create({ baseURL: "/api", headers: { "Content-Type": "application/json" } });

export async function api<T>(path: string, config?: AxiosRequestConfig): Promise<T> {
  try {
    const response = await client.request<T>({ ...config, url: path });
    return response.data;
  } catch (error) {
    if (!axios.isAxiosError(error) || axios.isCancel(error)) throw error;
    const status = error.response?.status ?? 0;
    const problem: unknown = error.response?.data;
    const detail = problem && typeof problem === "object" && "detail" in problem
      && typeof problem.detail === "string" ? problem.detail : null;
    throw new ApiError(detail ?? (status === 429
      ? "Demo request limit reached. Please wait a minute."
      : status === 0
        ? "Could not connect to the API. Check that the .NET backend is running and try again."
        : `The API could not complete this request (${status}). Please try again.`), status);
  }
}

export const money = (amount: number) => new Intl.NumberFormat("en-US", {
  style: "currency", currency: "USD", maximumFractionDigits: 2,
}).format(amount);

// Slots are company-local wall times, not timestamps in the visitor's timezone.
export const slotLabel = (slot: string) => new Intl.DateTimeFormat("en-US", {
  weekday: "short", month: "short", day: "numeric", hour: "numeric", minute: "2-digit", timeZone: "UTC",
}).format(new Date(`${slot}:00Z`));
