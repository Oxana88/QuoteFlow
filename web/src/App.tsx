import { useEffect, useState } from "react"
import QuoteForm from "./QuoteForm"
import {
	errorText,
	getQuote,
	listQuotes,
	markSent,
	type Detail,
	type Status,
	type Summary
} from "./api"

function QuoteList({ onOpen }: { onOpen: (id: number) => void }) {
  const [filter, setFilter] = useState<Status | "">("");
  const [rows, setRows] = useState<Summary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [retry, setRetry] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;
    setLoading(true);
    setError("");
    listQuotes(filter, signal)
      .then(data => { if (!signal.aborted) setRows(data); })
      .catch(e => { if (!signal.aborted) setError(errorText(e)); })
      .finally(() => { if (!signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [filter, retry]);

  return <section>
    <h2>Список смет</h2>
    <label>Статус
      <select value={filter} onChange={e => setFilter(e.target.value as Status | "")}>
        <option value="">Все</option>
        <option value="Draft">Черновики</option>
        <option value="Sent">Отправленные</option>
      </select>
    </label>
    {loading ? <p role="status">Загрузка…</p> : error ? <div>
      <p role="alert">{error}</p>
      <button onClick={() => setRetry(retry + 1)}>Повторить</button>
    </div> : rows.length === 0 ? <p>Смет с таким фильтром пока нет.</p> :
      <ul>{rows.map(q => <li key={q.id}>
        <button onClick={() => onOpen(q.id)}>№{q.id} · {q.clientName}</button>
        {" — "}{q.status} · {q.total.toFixed(2)}
      </li>)}</ul>}
  </section>;
}

function QuoteDetails({ id }: { id: number }) {
  const [quote, setQuote] = useState<Detail | null>(null);
  const [error, setError] = useState("");
  const [sending, setSending] = useState(false);
  const [retry, setRetry] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setError("");
    setQuote(null);
    getQuote(id, controller.signal)
      .then(data => { if (!controller.signal.aborted) setQuote(data); })
      .catch(e => { if (!controller.signal.aborted) setError(errorText(e)); });
    return () => controller.abort();
  }, [id, retry]);

  async function send() {
    if (!quote || sending) return;
    setSending(true);
    setError("");
    try {
      await markSent(id);
      setRetry(n => n + 1);
    } catch (e) {
      setError(errorText(e));
    } finally {
      setSending(false);
    }
  }

  if (!quote) return error ? <div>
    <p role="alert">{error}</p>
    <button onClick={() => setRetry(n => n + 1)}>Повторить</button>
  </div> : <p role="status">Загрузка сметы…</p>;

  return <section>
    <h2>Смета №{id} · {quote.clientName}</h2>
    <p>Статус: {quote.status}</p>
    <ul>{quote.items.map(item => <li key={item.id}>
      {item.description}: {item.quantity} × {item.unitPrice.toFixed(2)}
    </li>)}</ul>
    <p>Итог: <strong>{quote.total.toFixed(2)}</strong></p>
    {quote.status === "Draft" && <button disabled={sending} onClick={send}>
      {sending ? "Сохранение…" : "Отметить отправленной"}
    </button>}
    {error && <p role="alert">{error}</p>}
  </section>;
}

type Screen = "list" | "new" | number;

export default function App() {
  const [screen, setScreen] = useState<Screen>("list");
  return <main>
    <h1>QuoteFlow</h1>
    {screen === "new" ? <QuoteForm
      onSaved={q => setScreen(q.id)} onCancel={() => setScreen("list")} /> :
      screen === "list" ? <>
        <button onClick={() => setScreen("new")}>Создать смету</button>
        <QuoteList onOpen={setScreen} />
      </> : <>
        <button onClick={() => setScreen("list")}>К списку</button>
        <QuoteDetails key={screen} id={screen} />
      </>}
  </main>;
}
