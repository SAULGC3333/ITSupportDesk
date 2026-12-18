import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import App from "./App";
import "./styles.css";

// Punto de entrada del navegador: monta <App /> dentro del <div id="root"> de index.html.
// Este código se conecta con App.tsx (toda la aplicación) y styles.css (todo el diseño).
createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
