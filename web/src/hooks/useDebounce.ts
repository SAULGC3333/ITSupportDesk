import { useEffect, useState } from "react";

// Se usa en Dashboard.tsx con la caja de búsqueda: sin esto se haría una petición al servidor
// por cada tecla pulsada. Devuelve el valor solo después de que deje de cambiar durante `delay` ms
export function useDebounce<T>(value: T, delay = 300): T {
  const [debounced, setDebounced] = useState(value);

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delay);
    return () => clearTimeout(timer);
  }, [value, delay]);

  return debounced;
}
