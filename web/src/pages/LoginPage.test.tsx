import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { LoginPage } from "./LoginPage";

afterEach(() => vi.unstubAllGlobals());

function respond(status: number, body: unknown) {
  vi.stubGlobal(
    "fetch",
    vi.fn().mockResolvedValue(
      new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } }),
    ),
  );
}

describe("LoginPage", () => {
  it("entrega el usuario cuando las credenciales son correctas", async () => {
    const user = { username: "admin", displayName: "Administrador", role: "Administrador" };
    respond(200, user);
    const onLoggedIn = vi.fn();

    render(<LoginPage onLoggedIn={onLoggedIn} />);
    await userEvent.type(screen.getByLabelText("Usuario"), "  admin ");
    await userEvent.type(screen.getByLabelText("Contraseña"), "secreta");
    await userEvent.click(screen.getByRole("button", { name: "Iniciar sesión" }));

    await waitFor(() => expect(onLoggedIn).toHaveBeenCalledWith(user));

    const [, init] = (fetch as unknown as ReturnType<typeof vi.fn>).mock.calls[0];
    expect(JSON.parse(init.body)).toEqual({ username: "admin", password: "secreta" });
  });

  it("muestra el error del servidor y limpia la contraseña", async () => {
    respond(401, { message: "Usuario o contraseña incorrectos." });
    const onLoggedIn = vi.fn();

    render(<LoginPage onLoggedIn={onLoggedIn} />);
    await userEvent.type(screen.getByLabelText("Usuario"), "admin");
    await userEvent.type(screen.getByLabelText("Contraseña"), "mal");
    await userEvent.click(screen.getByRole("button", { name: "Iniciar sesión" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Usuario o contraseña incorrectos.");
    expect(screen.getByLabelText("Contraseña")).toHaveValue("");
    expect(onLoggedIn).not.toHaveBeenCalled();
    expect(screen.getByRole("button", { name: "Iniciar sesión" })).toBeEnabled();
  });
});
