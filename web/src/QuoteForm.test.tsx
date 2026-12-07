import { cleanup, fireEvent, render, screen } from "@testing-library/react"
import { afterEach, expect, it, vi } from "vitest"
import QuoteForm from "./QuoteForm"

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

function enter(label: string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } });
}

it("recalculates the total when quantity changes", () => {
  render(<QuoteForm onSaved={vi.fn()} onCancel={vi.fn()} />);
  enter("Цена", "100.25");
  expect(screen.getByRole("status").textContent).toBe("100.25");
  enter("Количество", "2");
  expect(screen.getByRole("status").textContent).toBe("200.50");
});

it("keeps the form values when saving returns HTTP 500", async () => {
  const fetchMock = vi.fn().mockResolvedValue(
    new Response(JSON.stringify({ title: "Save failed" }), {
      status: 500, headers: { "Content-Type": "application/json" }
    })
  );
  vi.stubGlobal("fetch", fetchMock);
  const saved = vi.fn();
  render(<QuoteForm onSaved={saved} onCancel={vi.fn()} />);
  enter("Клиент", "Northwind");
  enter("Описание", "Design");
  enter("Количество", "2");
  enter("Цена", "100.25");
  fireEvent.click(screen.getByRole("button", { name: "Сохранить черновик" }));

  expect((await screen.findByRole("alert")).textContent).toBe("Save failed");
  expect(fetchMock).toHaveBeenCalledTimes(1);
  expect(saved).not.toHaveBeenCalled();
  expect(screen.getByDisplayValue("Northwind")).toBeTruthy();
  expect(screen.getByDisplayValue("Design")).toBeTruthy();
  expect(screen.getByDisplayValue("2")).toBeTruthy();
  expect(screen.getByDisplayValue("100.25")).toBeTruthy();
  const submit = screen.getByRole("button", {
    name: "Сохранить черновик"
  }) as HTMLButtonElement;
  expect(submit.disabled).toBe(false);
});
