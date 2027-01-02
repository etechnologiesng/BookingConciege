"use client";

import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, ApiError, type Company, type Conversation, type ConversationSession } from "../lib/api";

export function useBookingConcierge() {
  const [selectedCompanyId, setSelectedCompanyId] = useState("");
  const [draft, setDraft] = useState("");
  const [reload, setReload] = useState(0);
  const [chatOpen, setChatOpen] = useState(true);
  const [chatTab, setChatTab] = useState<"chat" | "details">("chat");
  const [actionError, setActionError] = useState("");
  const [downloadingEstimate, setDownloadingEstimate] = useState(false);
  const queryClient = useQueryClient();
  useEffect(() => {
    const companyId = new URLSearchParams(window.location.search).get("company");
    if (companyId) setSelectedCompanyId(companyId);
  }, []);
  const companyQuery = useQuery({
    queryKey: ["companies"],
    queryFn: ({ signal }) => api<Company[]>("/companies", { signal }),
  });
  const healthQuery = useQuery({
    queryKey: ["health"],
    queryFn: ({ signal }) => api<{ aiConfigured: boolean }>("/health", { signal }),
  });
  const companies = companyQuery.data ?? [];
  const companyId = selectedCompanyId || companies[0]?.id || "";
  const company = companies.find(item => item.id === companyId);
  const aiReady = healthQuery.data?.aiConfigured ?? false;
  const conversationKey = ["conversation", companyId, reload] as const;
  const conversationQuery = useQuery({
    queryKey: conversationKey,
    enabled: !!company && healthQuery.isSuccess,
    staleTime: Infinity,
    refetchOnReconnect: false,
    refetchOnMount: false,
    queryFn: async ({ signal }) => {
      const conversationStorageKey = `concierge:${companyId}`;
      const tokenStorageKey = `${conversationStorageKey}:access-token`;
      const saved = localStorage.getItem(conversationStorageKey);
      const savedToken = localStorage.getItem(tokenStorageKey);
      let next: Conversation | undefined;
      if (saved && savedToken) {
        try {
          next = await api<Conversation>(`/companies/${companyId}/conversations/${saved}`, {
            signal,
            headers: { "X-Conversation-Token": savedToken },
          });
        } catch (err) {
          if (!(err instanceof ApiError) || ![401, 404].includes(err.status)) throw err;
          localStorage.removeItem(conversationStorageKey);
          localStorage.removeItem(tokenStorageKey);
        }
      }

      if (!next) {
        const session = await api<ConversationSession>(`/companies/${companyId}/conversations/`, { method: "POST", signal });
        next = session.conversation;
        if (!signal.aborted) {
          localStorage.setItem(conversationStorageKey, next.id);
          localStorage.setItem(tokenStorageKey, session.accessToken);
        }
      }
      return next;
    },
  });
  const current = conversationQuery.data;
  const messageMutation = useMutation({
    mutationFn: ({ id, text }: { id: string; text: string }) => api<Conversation>(
      `/companies/${companyId}/conversations/${id}/messages`, {
        method: "POST",
        data: { text },
        headers: { "X-Conversation-Token": localStorage.getItem(`concierge:${companyId}:access-token`) ?? "" },
      }),
    onMutate: async ({ id, text }) => {
      await queryClient.cancelQueries({ queryKey: conversationKey });
      const previousConversation = queryClient.getQueryData<Conversation>(conversationKey);
      if (previousConversation?.id === id) {
        queryClient.setQueryData<Conversation>(conversationKey, {
          ...previousConversation,
          messages: [...previousConversation.messages, { role: "user", text }],
        });
      }
      return { previousConversation };
    },
    onError: (_error, _variables, context) => {
      if (context?.previousConversation)
        queryClient.setQueryData(conversationKey, context.previousConversation);
    },
    onSuccess: next => {
      queryClient.setQueryData(conversationKey, next);
      setDraft("");
    },
  });
  const confirmMutation = useMutation({
    mutationFn: ({ id, proposalId }: { id: string; proposalId: string }) => api<Conversation>(
      `/companies/${companyId}/conversations/${id}/confirm`, {
        method: "POST",
        data: { proposalId },
        headers: { "X-Conversation-Token": localStorage.getItem(`concierge:${companyId}:access-token`) ?? "" },
      }),
    onSuccess: next => queryClient.setQueryData(conversationKey, next),
  });
  const busy = messageMutation.isPending || confirmMutation.isPending;
  const loading = companyQuery.isFetching || healthQuery.isFetching || conversationQuery.isFetching;
  const unavailable = companyQuery.isSuccess && !company
    ? companies.length ? "This company is no longer available. Choose another company to continue."
      : "No demo companies are available. Add a company in the backend, then retry."
    : null;
  const queryError = companyQuery.error ?? healthQuery.error ?? conversationQuery.error;
  const error = actionError || messageMutation.error?.message || confirmMutation.error?.message
    || queryError?.message || unavailable || "";
  const disabled = loading || busy || !current || !aiReady || companyQuery.isError || healthQuery.isError;

  useEffect(() => {
    setDraft("");
    setActionError("");
  }, [selectedCompanyId, reload]);

  function send(text: string) {
    if (!current || loading || busy || !text.trim() || !aiReady) return;
    confirmMutation.reset();
    setActionError("");
    messageMutation.mutate({ id: current.id, text: text.trim() });
  }

  function confirm() {
    if (!current?.proposal || loading || busy) return;
    messageMutation.reset();
    setActionError("");
    confirmMutation.mutate({ id: current.id, proposalId: current.proposal.id });
  }

  async function downloadEstimate() {
    if (!current?.estimatePdfUrl || !current.estimate || downloadingEstimate) return;
    setActionError("");
    setDownloadingEstimate(true);
    try {
      const blob = await api<Blob>(current.estimatePdfUrl, {
        responseType: "blob",
        headers: { "X-Conversation-Token": localStorage.getItem(`concierge:${companyId}:access-token`) ?? "" },
      });
      const url = URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = "estimate.pdf";
      document.body.appendChild(link);
      link.click();
      link.remove();
      window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    } catch (err) {
      setActionError(err instanceof Error ? err.message : "Could not download the estimate. Please try again.");
    } finally {
      setDownloadingEstimate(false);
    }
  }

  function newChat() {
    try {
      localStorage.removeItem(`concierge:${companyId}`);
      localStorage.removeItem(`concierge:${companyId}:access-token`);
    } catch {
      setActionError("Browser storage is unavailable. Enable local storage to start a new chat.");
      return;
    }
    queryClient.removeQueries({ queryKey: ["conversation", companyId] });
    messageMutation.reset();
    confirmMutation.reset();
    setChatTab("chat");
    setReload(value => value + 1);
  }

  function retry() {
    setActionError("");
    messageMutation.reset();
    confirmMutation.reset();
    void companyQuery.refetch();
    void healthQuery.refetch();
    if (company && healthQuery.isSuccess) void conversationQuery.refetch();
  }

  function openChat() {
    setChatTab("chat");
    setChatOpen(true);
  }

  function askAboutService(name: string) {
    setDraft(`I'd like to book ${name}. What do you need to know to give me an estimate?`);
    openChat();
  }

  function selectCompany(id: string) {
    messageMutation.reset();
    confirmMutation.reset();
    setSelectedCompanyId(id);
    openChat();
  }

  return {
    companies, company, companyId, selectedCompanyId,
    companyLoading: companyQuery.isFetching,
    siteError: companyQuery.error?.message ?? unavailable,
    current, aiReady, healthReady: healthQuery.isSuccess,
    busy, loading, disabled, error,
    draft, setDraft, chatOpen, setChatOpen, chatTab, setChatTab,
    send, confirm, downloadEstimate, downloadingEstimate, newChat, retry, openChat, askAboutService, selectCompany,
  };
}

export type BookingConciergeState = ReturnType<typeof useBookingConcierge>;
