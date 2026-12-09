import { afterEach, describe, expect, it, vi } from "vitest";
import { api, ApiError, setUnauthorizedHandler, ticketQueryString } from "./client";

function mockFetch(status: number, body?: unknown) {
  const fetchMock = vi.fn().mockResolvedValue(
    new Response(body === undefined ? null : JSON.stringify(body), {
      status,
      headers: { "Content-Type": "application/json" },
    }),
  );
  vi.stubGlobal("fetch", fetchMock);
  return fetchMock;
}

afterEach(() => {
  vi.unstubAllGlobals();
  setUnauthorizedHandler(() => {});
});

describe("ticketQueryString", () => {
  it("incluye siempre la paginación y solo los filtros con valor", () => {
    expect(ticketQueryString({ page: 2, pageSize: 25, search: "", status: "", priority: "" })).toBe(
      "page=2&pageSize=25",
    );

    const full = ticketQueryString({ page: 1, pageSize: 10, search: "  red ", status: "En proceso", priority: "Alta" });
    const params = new URLSearchParams(full);

    expect(params.get("search")).toBe("red");
    expect(params.get("status")).toBe("En proceso");
    expect(params.get("priority")).toBe("Alta");
  });
});

describe("api client", () => {
  it("avisa de que la sesión expiró cuando el servidor responde 401", async () => {
    const onUnauthorized = vi.fn();
    setUnauthorizedHandler(onUnauthorized);
    mockFetch(401);

    await expect(api.me()).rejects.toMatchObject({ status: 401 });
    expect(onUnauthorized).toHaveBeenCalledOnce();
  });

  it("un 401 del login es una credencial incorrecta, no una sesión expirada", async () => {
    const onUnauthorized = vi.fn();
    setUnauthorizedHandler(onUnauthorized);
    mockFetch(401, { message: "Usuario o contraseña incorrectos." });

    await expect(api.login("admin", "mal")).rejects.toThrow("Usuario o contraseña incorrectos.");
    expect(onUnauthorized).not.toHaveBeenCalled();
  });

  it("usa el mensaje del servidor en los errores 400", async () => {
    mockFetch(400, { message: "El asunto es obligatorio." });

    const error = await api
      .createTicket({ title: "", requester: "a", category: "Hardware", priority: "Media", description: "" })
      .catch((e: unknown) => e);

    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).message).toBe("El asunto es obligatorio.");
    expect((error as ApiError).status).toBe(400);
  });

  it("explica la falta de permisos en los errores 403", async () => {
    mockFetch(403);

    await expect(api.deleteTicket(1)).rejects.toThrow("No tienes permisos para esta acción.");
  });

  it("usa un mensaje por defecto si el error no trae JSON", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response("<html>boom</html>", { status: 500 })));

    await expect(api.listUsers()).rejects.toThrow("No se pudieron cargar los usuarios.");
  });

  it("devuelve undefined en las respuestas 204", async () => {
    mockFetch(204);

    await expect(api.deleteTicket(5)).resolves.toBeUndefined();
  });
});
