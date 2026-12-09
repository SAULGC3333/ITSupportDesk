import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { Pagination } from "./Pagination";

function setup(overrides: Partial<Parameters<typeof Pagination>[0]> = {}) {
  const props = {
    page: 2,
    pageSize: 10,
    total: 25,
    totalPages: 3,
    onPageChange: vi.fn(),
    onPageSizeChange: vi.fn(),
    ...overrides,
  };

  render(<Pagination {...props} />);
  return props;
}

describe("Pagination", () => {
  it("muestra el rango visible y la página actual", () => {
    setup();

    expect(screen.getByText("Mostrando 11–20 de 25")).toBeInTheDocument();
    expect(screen.getByText("Página 2 de 3")).toBeInTheDocument();
  });

  it("el último rango no pasa del total", () => {
    setup({ page: 3 });

    expect(screen.getByText("Mostrando 21–25 de 25")).toBeInTheDocument();
  });

  it("desactiva Anterior en la primera página y Siguiente en la última", () => {
    const { rerender } = render(
      <Pagination page={1} pageSize={10} total={25} totalPages={3} onPageChange={vi.fn()} onPageSizeChange={vi.fn()} />,
    );
    expect(screen.getByRole("button", { name: /anterior/i })).toBeDisabled();
    expect(screen.getByRole("button", { name: /siguiente/i })).toBeEnabled();

    rerender(
      <Pagination page={3} pageSize={10} total={25} totalPages={3} onPageChange={vi.fn()} onPageSizeChange={vi.fn()} />,
    );
    expect(screen.getByRole("button", { name: /siguiente/i })).toBeDisabled();
  });

  it("avisa de la página a la que se quiere ir", async () => {
    const props = setup();

    await userEvent.click(screen.getByRole("button", { name: /siguiente/i }));
    await userEvent.click(screen.getByRole("button", { name: /anterior/i }));

    expect(props.onPageChange).toHaveBeenNthCalledWith(1, 3);
    expect(props.onPageChange).toHaveBeenNthCalledWith(2, 1);
  });

  it("permite cambiar el tamaño de página", async () => {
    const props = setup();

    await userEvent.selectOptions(screen.getByLabelText(/por página/i), "25");

    expect(props.onPageSizeChange).toHaveBeenCalledWith(25);
  });

  it("no muestra nada cuando no hay resultados", () => {
    const { container } = render(
      <Pagination page={1} pageSize={10} total={0} totalPages={1} onPageChange={vi.fn()} onPageSizeChange={vi.fn()} />,
    );

    expect(container).toBeEmptyDOMElement();
  });
});
