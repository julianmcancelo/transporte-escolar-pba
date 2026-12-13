package main

import (
	"context"
	"fmt"
	"log"
	"os"
	"os/signal"
	"path/filepath"
	"syscall"
	"time"

	"github.com/jackc/pgx/v5/pgxpool"

	"transporte-escolar/go-tareas/internal/tareas"
)

func main() {
	dsn := os.Getenv("DATABASE_URL")
	if dsn == "" {
		dsn = "postgres://postgres:postgres@postgres:5432/transporte_escolar?sslmode=disable"
	}

	intervalo := 1 * time.Hour
	if raw := os.Getenv("INTERVALO_BARRIDO"); raw != "" {
		if d, err := time.ParseDuration(raw); err == nil && d > 0 {
			intervalo = d
		}
	}

	rpteDir := os.Getenv("RPTE_SALIDA_DIR")
	if rpteDir == "" {
		rpteDir = "/tmp/rpte"
	}

	modo := os.Getenv("MODO")
	if modo == "" {
		modo = "daemon"
	}

	ctx, stop := signal.NotifyContext(context.Background(), syscall.SIGINT, syscall.SIGTERM)
	defer stop()

	pool, err := pgxpool.New(ctx, dsn)
	if err != nil {
		log.Fatalf("no se pudo conectar a PostgreSQL: %v", err)
	}
	defer pool.Close()

	ejecutarCiclo := func() {
		ahora := time.Now().UTC()
		vencidas, err := tareas.VencerHabilitaciones(ctx, pool, ahora)
		if err != nil {
			log.Printf("error en barrido de vencimientos: %v", err)
		} else {
			log.Printf("barrido completado: %d habilitaciones marcadas como VENCIDA", vencidas)
		}

		if err := os.MkdirAll(rpteDir, 0o755); err != nil {
			log.Printf("error creando directorio RPTE %s: %v", rpteDir, err)
			return
		}
		ruta := filepath.Join(rpteDir, fmt.Sprintf("rpte-%s.csv", ahora.Format("20060102-150405")))
		f, err := os.Create(ruta)
		if err != nil {
			log.Printf("error creando archivo RPTE %s: %v", ruta, err)
			return
		}
		defer f.Close()

		total, err := tareas.ExportarRPTE(ctx, pool, f)
		if err != nil {
			log.Printf("error exportando RPTE: %v", err)
		} else {
			log.Printf("RPTE art. 8 exportado en %s (%d registros)", ruta, total)
		}
	}

	ejecutarCiclo()
	if modo == "once" {
		return
	}

	ticker := time.NewTicker(intervalo)
	defer ticker.Stop()

	for {
		select {
		case <-ctx.Done():
			log.Println("apagando go-tareas ordenadamente")
			return
		case <-ticker.C:
			ejecutarCiclo()
		}
	}
}
