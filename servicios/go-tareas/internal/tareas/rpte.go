package tareas

import (
	"context"
	"encoding/csv"
	"fmt"
	"io"
	"time"

	"github.com/jackc/pgx/v5/pgxpool"
)

// RegistroRPTE representa una fila del Registro Provincial de Transporte Escolar (Art. 8).
type RegistroRPTE struct {
	ID                 string
	NumeroHabilitacion string
	Estado             string
	TitularNombre      string
	TitularCUIT        string
	VehiculoDominio    string
	FechaEmision       time.Time
	FechaVencimiento   time.Time
}

// RPTEStore abstrae la lectura de registros para exportación RPTE.
type RPTEStore interface {
	ListarParaRPTE(ctx context.Context) ([]RegistroRPTE, error)
}

type pgxRPTEStore struct {
	pool *pgxpool.Pool
}

func (s *pgxRPTEStore) ListarParaRPTE(ctx context.Context) ([]RegistroRPTE, error) {
	const query = `
		SELECT
			id::text,
			numero_habilitacion,
			estado,
			titular_nombre,
			titular_cuit,
			vehiculo_dominio,
			fecha_emision,
			fecha_vencimiento
		FROM habilitaciones
		WHERE estado IN ('HABILITADA', 'SUSPENDIDA', 'VENCIDA')
		ORDER BY numero_habilitacion ASC`

	rows, err := s.pool.Query(ctx, query)
	if err != nil {
		return nil, fmt.Errorf("consultar registros RPTE: %w", err)
	}
	defer rows.Close()

	var registros []RegistroRPTE
	for rows.Next() {
		var r RegistroRPTE
		if err := rows.Scan(
			&r.ID,
			&r.NumeroHabilitacion,
			&r.Estado,
			&r.TitularNombre,
			&r.TitularCUIT,
			&r.VehiculoDominio,
			&r.FechaEmision,
			&r.FechaVencimiento,
		); err != nil {
			return nil, fmt.Errorf("escanear registro RPTE: %w", err)
		}
		registros = append(registros, r)
	}
	if err := rows.Err(); err != nil {
		return nil, fmt.Errorf("iterar registros RPTE: %w", err)
	}
	return registros, nil
}

// ExportarRPTE consulta PostgreSQL y escribe el CSV del RPTE Art. 8 en w.
func ExportarRPTE(ctx context.Context, pool *pgxpool.Pool, w io.Writer) (int, error) {
	return ExportarRPTEConStore(ctx, &pgxRPTEStore{pool: pool}, w)
}

// ExportarRPTEConStore escribe el CSV del RPTE Art. 8 usando RPTEStore.
func ExportarRPTEConStore(ctx context.Context, store RPTEStore, w io.Writer) (int, error) {
	registros, err := store.ListarParaRPTE(ctx)
	if err != nil {
		return 0, err
	}

	cw := csv.NewWriter(w)
	encabezado := []string{
		"id",
		"numero_habilitacion",
		"estado",
		"titular_nombre",
		"titular_cuit",
		"vehiculo_dominio",
		"fecha_emision",
		"fecha_vencimiento",
	}
	if err := cw.Write(encabezado); err != nil {
		return 0, fmt.Errorf("escribir encabezado RPTE: %w", err)
	}

	for _, r := range registros {
		fila := []string{
			neutralizarCeldaCsv(r.ID),
			neutralizarCeldaCsv(r.NumeroHabilitacion),
			neutralizarCeldaCsv(r.Estado),
			neutralizarCeldaCsv(r.TitularNombre),
			neutralizarCeldaCsv(r.TitularCUIT),
			neutralizarCeldaCsv(r.VehiculoDominio),
			r.FechaEmision.UTC().Format("2006-01-02"),
			r.FechaVencimiento.UTC().Format("2006-01-02"),
		}
		if err := cw.Write(fila); err != nil {
			return 0, fmt.Errorf("escribir fila RPTE: %w", err)
		}
	}

	cw.Flush()
	if err := cw.Error(); err != nil {
		return 0, fmt.Errorf("volcar CSV RPTE: %w", err)
	}
	return len(registros), nil
}

func neutralizarCeldaCsv(valor string) string {
	if len(valor) == 0 {
		return valor
	}
	switch valor[0] {
	case '=', '+', '-', '@', '\t', '\r':
		return "'" + valor
	default:
		return valor
	}
}
