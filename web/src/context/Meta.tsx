import { createContext, useContext, type ReactNode } from "react";
import type { Meta } from "../types";

// Contexto con los valores permitidos que descargó App.tsx desde /api/meta. Cualquier
// componente que necesite categorías, prioridades, estados o roles los lee con useMeta()
// en lugar de tenerlos escritos a mano (así el servidor es la única fuente de verdad).
const MetaContext = createContext<Meta | null>(null);

// Categorías, prioridades, estados y roles vienen del servidor: una sola fuente de verdad
export function MetaProvider({ meta, children }: { meta: Meta; children: ReactNode }) {
  return <MetaContext.Provider value={meta}>{children}</MetaContext.Provider>;
}

export function useMeta(): Meta {
  const meta = useContext(MetaContext);
  if (!meta) throw new Error("useMeta debe usarse dentro de <MetaProvider>");
  return meta;
}
