package tareas

import (
	"context"
	"encoding/json"
	"fmt"
	"time"

	"github.com/jackc/pgx/v5"
	"github.com/jackc/pgx/v5/pgxpool"
)

// HabilitacionVencible representa una habilitación candidata a vencer.
type HabilitacionVencible struct {
	ID      string
	Version int64
}

// VencerStore abstrae las operaciones transaccionales para facilitar pruebas unitarias.
type VencerStore interface {
	ListarVencibles(ctx context.Context, ahora time.Time) ([]HabilitacionVencible, error)
	MarcarVencida(ctx context.Context, id string, versionEsperada int64, ahora time.Time) (bool, error)
	RegistrarAuditoria(ctx context.Context, id string, detalles string, ahora time.Time) error
}

type pgxVencerStore struct {
	tx pgx.Tx
}

func (s *pgxVencerStore) ListarVencibles(ctx context.Context, ahora time.Time) ([]HabilitacionVencible, error) {
	const query = `
		SELECT id::text, version
		FROM habilitaciones
		WHERE estado = 'HABILITADA'
		  AND fecha_vencimiento < $1
		FOR UPDATE SKIP LOCKED`

	rows, err := s.tx.Query(ctx, query, ahora)
	if err != nil {
		return nil, fmt.Errorf("consultar habilitaciones vencibles: %w", err)
	}
	defer rows.Close()

	var resultado []HabilitacionVencible
	for rows.Next() {
		var h HabilitacionVencible
		if err := rows.Scan(&h.ID, &h.Version); err != nil {
			return nil, fmt.Errorf("escanear habilitación vencible: %w", err)
		}
		resultado = append(resultado, h)
	}
	if err := rows.Err(); err != nil {
		return nil, fmt.Errorf("iterar habilitaciones vencibles: %w", err)
	}
	return resultado, nil
}

func (s *pgxVencerStore) MarcarVencida(ctx context.Context, id string, versionEsperada int64, ahora time.Time) (bool, error) {
	const query = `
		UPDATE habilitaciones
		SET estado = 'VENCIDA',
		    version = version + 1,
		    actualizado_en = $1
		WHERE id::text = $2
		  AND version = $3
		  AND estado = 'HABILITADA'`

	tag, err := s.tx.Exec(ctx, query, ahora, id, versionEsperada)
	if err != nil {
		return false, fmt.Errorf("actualizar habilitación %s a VENCIDA: %w", id, err)
	}
	return tag.RowsAffected() == 1, nil
}

func (s *pgxVencerStore) RegistrarAuditoria(ctx context.Context, id string, detalles string, ahora time.Time) error {
	const query = `
		INSERT INTO eventos_auditoria (
			entidad_tipo,
			entidad_id,
			accion,
			estado_anterior,
			estado_nuevo,
			actor,
			detalles,
			ocurrido_en
		) VALUES (
			'Habilitacion',
			$1,
			'VENCIMIENTO_AUTOMATICO',
			'HABILITADA',
			'VENCIDA',
			'sistema:go-tareas',
			$2,
			$3
		)`

	if _, err := s.tx.Exec(ctx, query, id, detalles, ahora); err != nil {
		return fmt.Errorf("registrar auditoría para %s: %w", id, err)
	}
	return nil
}

// VencerHabilitaciones ejecuta el barrido idempotente en PostgreSQL dentro de una transacción.
func VencerHabilitaciones(ctx context.Context, pool *pgxpool.Pool, ahora time.Time) (int64, error) {
	tx, err := pool.Begin(ctx)
	if err != nil {
		return 0, fmt.Errorf("iniciar transacción de vencimiento: %w", err)
	}
	defer func() {
		_ = tx.Rollback(ctx)
	}()

	store := &pgxVencerStore{tx: tx}
	actualizadas, err := VencerHabilitacionesConStore(ctx, store, ahora)
	if err != nil {
		return 0, err
	}

	if err := tx.Commit(ctx); err != nil {
		return 0, fmt.Errorf("confirmar transacción de vencimiento: %w", err)
	}
	return actualizadas, nil
}

// VencerHabilitacionesConStore ejecuta la lógica de barrido idempotente usando VencerStore.
func VencerHabilitacionesConStore(ctx context.Context, store VencerStore, ahora time.Time) (int64, error) {
	candidatas, err := store.ListarVencibles(ctx, ahora)
	if err != nil {
		return 0, err
	}

	var actualizadas int64
	for _, h := range candidatas {
		ok, err := store.MarcarVencida(ctx, h.ID, h.Version, ahora)
		if err != nil {
			return actualizadas, err
		}
		if !ok {
			// Otra instancia o transacción modificó la versión; idempotente.
			continue
		}

		payload, _ := json.Marshal(map[string]any{
			"version_anterior": h.Version,
			"version_nueva":    h.Version + 1,
			"fecha_barrido":    ahora.UTC().Format(time.RFC3339),
		})
		if err := store.RegistrarAuditoria(ctx, h.ID, string(payload), ahora); err != nil {
			return actualizadas, err
		}
		actualizadas++
	}
	return actualizadas, nil
}
