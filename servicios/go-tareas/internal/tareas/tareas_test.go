package tareas

import (
	"bytes"
	"context"
	"strings"
	"testing"
	"time"
)

type mockVencerStore struct {
	candidatas []HabilitacionVencible
	conflictos map[string]bool
	marcadas   []string
	auditorias []string
}

func (m *mockVencerStore) ListarVencibles(_ context.Context, _ time.Time) ([]HabilitacionVencible, error) {
	return m.candidatas, nil
}

func (m *mockVencerStore) MarcarVencida(_ context.Context, id string, _ int64, _ time.Time) (bool, error) {
	if m.conflictos[id] {
		return false, nil
	}
	m.marcadas = append(m.marcadas, id)
	return true, nil
}

func (m *mockVencerStore) RegistrarAuditoria(_ context.Context, id string, _ string, _ time.Time) error {
	m.auditorias = append(m.auditorias, id)
	return nil
}

func TestVencerHabilitacionesConStore_IdempotenciaYVersion(t *testing.T) {
	store := &mockVencerStore{
		candidatas: []HabilitacionVencible{
			{ID: "hab-1", Version: 1},
			{ID: "hab-2", Version: 3},
		},
		conflictos: map[string]bool{
			"hab-2": true,
		},
	}

	ahora := time.Date(2026, 12, 11, 12, 0, 0, 0, time.UTC)
	n, err := VencerHabilitacionesConStore(context.Background(), store, ahora)
	if err != nil {
		t.Fatalf("error inesperado: %v", err)
	}
	if n != 1 {
		t.Fatalf("esperaba 1 habilitación vencida, obtuvo %d", n)
	}
	if len(store.marcadas) != 1 || store.marcadas[0] != "hab-1" {
		t.Fatalf("marcadas inesperadas: %v", store.marcadas)
	}
	if len(store.auditorias) != 1 || store.auditorias[0] != "hab-1" {
		t.Fatalf("auditorias inesperadas: %v", store.auditorias)
	}
}

type mockRPTEStore struct {
	registros []RegistroRPTE
}

func (m *mockRPTEStore) ListarParaRPTE(_ context.Context) ([]RegistroRPTE, error) {
	return m.registros, nil
}

func TestExportarRPTEConStore(t *testing.T) {
	store := &mockRPTEStore{
		registros: []RegistroRPTE{
			{
				ID:                 "hab-1",
				NumeroHabilitacion: "HAB-2026-0001",
				Estado:             "HABILITADA",
				TitularNombre:      "Juan Pérez",
				TitularCUIT:        "20-12345678-9",
				VehiculoDominio:    "AB123CD",
				FechaEmision:       time.Date(2026, 1, 10, 0, 0, 0, 0, time.UTC),
				FechaVencimiento:   time.Date(2027, 1, 10, 0, 0, 0, 0, time.UTC),
			},
		},
	}

	var buf bytes.Buffer
	n, err := ExportarRPTEConStore(context.Background(), store, &buf)
	if err != nil {
		t.Fatalf("error inesperado: %v", err)
	}
	if n != 1 {
		t.Fatalf("esperaba 1 registro, obtuvo %d", n)
	}
	salida := buf.String()
	if !strings.Contains(salida, "numero_habilitacion,estado,titular_nombre") {
		t.Fatalf("falta encabezado CSV en salida: %s", salida)
	}
	if !strings.Contains(salida, "HAB-2026-0001,HABILITADA,Juan Pérez,20-12345678-9,AB123CD,2026-01-10,2027-01-10") {
		t.Fatalf("fila CSV inesperada: %s", salida)
	}
}
