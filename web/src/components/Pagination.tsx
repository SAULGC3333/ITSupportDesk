// Controles de paginación. No calcula nada por su cuenta: muestra lo que el servidor devolvió
// (page, total, totalPages) y avisa a Dashboard.tsx cuando la persona cambia de página.
export const PAGE_SIZES = [10, 25, 50];

interface PaginationProps {
  page: number;
  pageSize: number;
  total: number;
  totalPages: number;
  onPageChange: (page: number) => void;
  onPageSizeChange: (pageSize: number) => void;
}

export function Pagination({
  page,
  pageSize,
  total,
  totalPages,
  onPageChange,
  onPageSizeChange,
}: PaginationProps) {
  if (total === 0) return null;

  const from = (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, total);

  return (
    <nav className="pagination" aria-label="Paginación de tickets">
      <span className="pagination-info">
        Mostrando {from}–{to} de {total}
      </span>

      <div className="pagination-controls">
        <label className="page-size">
          Por página
          <select
            value={pageSize}
            onChange={(e) => onPageSizeChange(Number(e.target.value))}
          >
            {PAGE_SIZES.map((size) => (
              <option key={size} value={size}>
                {size}
              </option>
            ))}
          </select>
        </label>

        <button
          type="button"
          className="secondary-button"
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
        >
          ← Anterior
        </button>

        <span className="pagination-page" aria-current="page">
          Página {page} de {totalPages}
        </span>

        <button
          type="button"
          className="secondary-button"
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
        >
          Siguiente →
        </button>
      </div>
    </nav>
  );
}
