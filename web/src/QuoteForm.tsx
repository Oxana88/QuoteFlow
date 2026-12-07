import { useRef, useState, type FormEvent } from "react"
import { createQuote, errorText, type Detail } from "./api"

type Row = {
  key: number;
  description: string;
  quantity: string;
  price: string;
};
function blank(key: number): Row {
  return { key, description: "", quantity: "1", price: "" };
}

// Храним цену в минимальных денежных единицах при расчёте превью.
function cents(raw: string): bigint | null {
  if (!/^\d{1,10}([.,]\d{1,2})?$/.test(raw)) return null;
  const [whole, fraction = ""] = raw.replace(",", ".").split(".");
  return BigInt(whole) * 100n + BigInt(fraction.padEnd(2, "0"));
}
function count(raw: string): number | null {
  if (!/^\d+$/.test(raw)) return null;
  const n = Number(raw);
  return n >= 1 && n <= 2147483647 ? n : null;
}
function preview(rows: Row[]) {
  let total = 0n;
  for (const row of rows) {
    const price = cents(row.price);
    const quantity = count(row.quantity);
    if (price === null || quantity === null) return "—";
    total += price * BigInt(quantity);
  }
  return String(total / 100n) + "." + String(total % 100n).padStart(2, "0");
}

export default function QuoteForm({ onSaved, onCancel }: {
  onSaved: (q: Detail) => void;
  onCancel: () => void;
}) {
  const [client, setClient] = useState("");
  const [rows, setRows] = useState<Row[]>([blank(1)]);
  const nextKey = useRef(2);
  const pending = useRef(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  function edit(key: number, field: "description" | "quantity" | "price",
                value: string) {
    setRows(old => old.map(r => r.key === key ? { ...r, [field]: value } : r));
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (pending.current) return;
    setError("");
    if (!client.trim() || rows.some(r => !r.description.trim() ||
        count(r.quantity) === null || cents(r.price) === null)) {
      setError("Проверь имя, описание, целое количество и цену до двух знаков.");
      return;
    }
    pending.current = true;
    setSaving(true);
    try {
      const quote = await createQuote({
        clientName: client.trim(),
        items: rows.map(r => ({
          description: r.description.trim(),
          quantity: Number(r.quantity),
          unitPrice: Number(r.price.replace(",", "."))
        }))
      });
      onSaved(quote);
    } catch (e) {
      setError(errorText(e));
    } finally {
      pending.current = false;
      setSaving(false);
    }
  }

  return <form onSubmit={submit}>
    <h2>Новая смета</h2>
    <fieldset disabled={saving}>
      <label>Клиент
        <input required maxLength={120} value={client}
          onChange={e => setClient(e.target.value)} />
      </label>
      {rows.map((r, i) => <fieldset key={r.key}>
        <legend>Позиция {i + 1}</legend>
        <label>Описание
          <input required maxLength={200} value={r.description}
            onChange={e => edit(r.key, "description", e.target.value)} />
        </label>
        <label>Количество
          <input required inputMode="numeric" value={r.quantity}
            onChange={e => edit(r.key, "quantity", e.target.value)} />
        </label>
        <label>Цена
          <input required inputMode="decimal" value={r.price}
            onChange={e => edit(r.key, "price", e.target.value)} />
        </label>
        <button type="button" disabled={rows.length === 1}
          onClick={() => setRows(rows.filter(x => x.key !== r.key))}>
          Удалить позицию
        </button>
      </fieldset>)}
      <button type="button" disabled={rows.length >= 100}
        onClick={() => setRows([...rows, blank(nextKey.current++)])}>
        Добавить позицию
      </button>
      <p>Предварительный итог: <output>{preview(rows)}</output></p>
      <button type="button" onClick={onCancel}>Отмена</button>
      <button type="submit">{saving ? "Сохранение…" : "Сохранить черновик"}</button>
    </fieldset>
    {error && <p role="alert">{error}</p>}
  </form>;
}
