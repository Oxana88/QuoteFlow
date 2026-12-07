export type Status = "Draft" | "Sent";
export type Item = {
  description: string;
  quantity: number;
  unitPrice: number;
};
export type CreateQuote = { clientName: string; items: Item[] };
export type Summary = {
  id: number;
  clientName: string;
  status: Status;
  total: number;
};
export type Detail = Summary & { items: (Item & { id: number })[] };

async function request(path: string, options?: RequestInit) {
  const response = await fetch("/api/quotes" + path, options);
  if (!response.ok) {
    let message = "Ошибка запроса: HTTP " + response.status;
    const problem = await response.json().catch(() => null);
    if (problem?.errors) {
      message = Object.values(problem.errors).flat().join(" ") || message;
    } else if (typeof problem?.title === "string") {
      message = problem.title;
    }
    throw new Error(message);
  }
  return response;
}

export async function listQuotes(status: Status | "", signal: AbortSignal) {
  const path = status ? "?status=" + status : "";
  const response = await request(path, { signal });
  return await response.json() as Summary[];
}

export async function getQuote(id: number, signal: AbortSignal) {
  const response = await request("/" + id, { signal });
  return await response.json() as Detail;
}

export async function createQuote(input: CreateQuote) {
  const response = await request("", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(input)
  });
  return await response.json() as Detail;
}

export async function markSent(id: number) {
  await request("/" + id + "/status", {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ status: "Sent" })
  });
}

export function errorText(error: unknown) {
  return error instanceof Error ? error.message : "Не удалось выполнить запрос.";
}
