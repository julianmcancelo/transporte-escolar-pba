(function () {
    "use strict";

    document.addEventListener("DOMContentLoaded", function () {
        var workspace = document.getElementById("colegios-workspace");
        var mapaEl = document.getElementById("mapa-colegios");
        if (!workspace || !mapaEl || typeof L === "undefined") return;

        var CENTRO_LANUS = [-34.7061, -58.3915];
        var ZOOM_DEFECTO = 14;
        var reduceMotion = typeof window.matchMedia === "function" &&
            window.matchMedia("(prefers-reduced-motion: reduce)").matches;

        function normalizarTexto(texto) {
            return String(texto || "")
                .toLowerCase()
                .normalize("NFD")
                .replace(/[\u0300-\u036f]/g, "")
                .trim();
        }

        function colorPorNivel(nivel) {
            var n = normalizarTexto(nivel);
            if (n.indexOf("inicial") !== -1) return "#d97706";
            if (n.indexOf("secundario") !== -1) return "#059669";
            if (n.indexOf("especial") !== -1) return "#9333ea";
            return "#0284c7";
        }

        function claseGestion(gestion) {
            var g = normalizarTexto(gestion);
            if (g.indexOf("privad") !== -1) return "colegio-badge--privada";
            if (g.indexOf("municipal") !== -1) return "colegio-badge--municipal";
            return "colegio-badge--estatal";
        }

        function normalizarColegio(raw) {
            if (!raw || typeof raw !== "object") return null;
            var lat = Number(raw.Latitud != null ? raw.Latitud : raw.latitud);
            var lng = Number(raw.Longitud != null ? raw.Longitud : raw.longitud);
            if (!Number.isFinite(lat) || !Number.isFinite(lng)) return null;

            return {
                Id: String(raw.Id != null ? raw.Id : (raw.id || "")),
                Cue: String(raw.Cue != null ? raw.Cue : (raw.cue || "")),
                Nombre: String(raw.Nombre != null ? raw.Nombre : (raw.nombre || "Sin nombre")),
                Nivel: String(raw.Nivel != null ? raw.Nivel : (raw.nivel || "Primario")),
                Direccion: String(raw.Direccion != null ? raw.Direccion : (raw.direccion || "")),
                Localidad: String(raw.Localidad != null ? raw.Localidad : (raw.localidad || "Lanús")),
                Partido: String(raw.Partido != null ? raw.Partido : (raw.partido || "Lanús")),
                Telefono: raw.Telefono != null ? String(raw.Telefono) : (raw.telefono != null ? String(raw.telefono) : ""),
                Latitud: lat,
                Longitud: lng,
                Gestion: String(raw.Gestion != null ? raw.Gestion : (raw.gestion || "Estatal")),
                Turno: raw.Turno != null ? String(raw.Turno) : (raw.turno != null ? String(raw.turno) : "")
            };
        }

        var colegios = [];
        var dataEl = document.getElementById("colegios-data");
        if (dataEl && dataEl.textContent) {
            try {
                var parsed = JSON.parse(dataEl.textContent);
                if (Array.isArray(parsed)) {
                    parsed.forEach(function (item) {
                        var norm = normalizarColegio(item);
                        if (norm) colegios.push(norm);
                    });
                }
            } catch (_) {
                colegios = [];
            }
        }

        var colegiosPorCue = new Map();
        colegios.forEach(function (c) {
            colegiosPorCue.set(c.Cue.toLowerCase(), c);
        });

        // Inicialización del mapa Leaflet
        var mapa = L.map(mapaEl, { zoomControl: false }).setView(CENTRO_LANUS, ZOOM_DEFECTO);
        L.control.zoom({ position: "bottomright" }).addTo(mapa);

        var capaIgnGris = L.tileLayer(
            "https://wms.ign.gob.ar/geoserver/gwc/service/tms/1.0.0/mapabase_gris@EPSG%3A3857@png/{z}/{x}/{y}.png",
            {
                tms: true,
                maxNativeZoom: 18,
                maxZoom: 20,
                attribution: '&copy; <a href="https://www.ign.gob.ar/">Instituto Geográfico Nacional (IGN)</a>'
            }
        );

        var capaOsm = L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        });

        var capaSatelite = L.tileLayer(
            "https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}",
            {
                maxZoom: 19,
                attribution: "&copy; Esri, Maxar, Earthstar Geographics"
            }
        );

        var capasBase = {
            "ign-gris": capaIgnGris,
            "osm": capaOsm,
            "satelite": capaSatelite
        };
        var capaActual = "ign-gris";
        capaIgnGris.addTo(mapa);

        // Panes dedicados debajo del overlayPane (400) para que los marcadores siempre queden encima
        var paneLocalidades = mapa.createPane("limitesLocalidadesPane");
        paneLocalidades.style.zIndex = "340";
        var paneBarriosTradicionales = mapa.createPane("barriosTradicionalesPane");
        paneBarriosTradicionales.style.zIndex = "344";
        var paneBarriosPoligonos = mapa.createPane("barriosPoligonosPane");
        paneBarriosPoligonos.style.zIndex = "347";
        var panePartido = mapa.createPane("limitesPartidoPane");
        panePartido.style.zIndex = "350";
        var paneBarriosEtiquetas = mapa.createPane("barriosEtiquetasPane");
        paneBarriosEtiquetas.style.zIndex = "355";
        paneBarriosEtiquetas.style.pointerEvents = "none";

        var marcadoresGroup = L.featureGroup().addTo(mapa);
        var marcadoresPorCue = new Map();

        var partidoFeature = null;
        var localidadFeatures = [];
        var barriosPopularesFeatures = [];
        var barriosTradicionalesFeatures = [];
        var capaLimitePartido = null;
        var capaLocalidades = null;
        var capaBarriosPopulares = null;
        var capaBarriosTradicionales = null;
        var capaBarriosEtiquetas = null;
        var limitesVisibles = true;
        var vistaTerritorial = "barrios";
        var renabapVisible = false;

        // Observar cambios de tamaño del contenedor o workspace para evitar cuadros grises sin tiles
        var invalidarMapa = function () {
            mapa.invalidateSize({ animate: false });
        };

        if (typeof ResizeObserver === "function") {
            var resizeObserver = new ResizeObserver(function () {
                requestAnimationFrame(invalidarMapa);
            });
            resizeObserver.observe(mapaEl);
            resizeObserver.observe(workspace);
        }
        window.addEventListener("resize", invalidarMapa, { passive: true });

        // Referencias DOM
        var buscador = document.getElementById("filtro-mapa-colegios");
        var contadorEl = document.querySelector("[data-contador-colegios]");
        var estadoVacio = document.getElementById("estado-vacio-colegios");
        var estadoVacioTitulo = document.getElementById("estado-vacio-titulo");
        var estadoVacioDesc = document.getElementById("estado-vacio-desc");
        var btnLimpiarFiltros = document.getElementById("btn-limpiar-filtros");
        var listaEl = document.getElementById("lista-colegios-sidebar");
        var itemsSidebar = listaEl ? Array.from(listaEl.querySelectorAll(".colegios-lista__item")) : [];
        var cardsSidebar = listaEl ? Array.from(listaEl.querySelectorAll(".colegio-card")) : [];
        var chipsNivel = Array.from(document.querySelectorAll(".colegios-chip[data-nivel]"));
        var leyendaBtns = Array.from(document.querySelectorAll(".colegios-leyenda__btn[data-leyenda-nivel]"));

        // Ficha flotante de detalle
        var fichaEl = document.getElementById("ficha-colegio");
        var fichaNombre = document.getElementById("ficha-nombre");
        var fichaNivelDot = document.getElementById("ficha-nivel-dot");
        var fichaNivel = document.getElementById("ficha-nivel");
        var fichaGestion = document.getElementById("ficha-gestion");
        var fichaTurno = document.getElementById("ficha-turno");
        var fichaJurisdiccion = document.getElementById("ficha-jurisdiccion");
        var fichaCue = document.getElementById("ficha-cue");
        var fichaDireccion = document.getElementById("ficha-direccion");
        var fichaLocalidad = document.getElementById("ficha-localidad");
        var fichaBarrio = document.getElementById("ficha-barrio");
        var fichaTelefono = document.getElementById("ficha-telefono");
        var fichaCoordenadas = document.getElementById("ficha-coordenadas");
        var fichaGmaps = document.getElementById("ficha-gmaps");
        var fichaCopiar = document.getElementById("ficha-copiar-coords");
        var fichaCerrar = document.getElementById("ficha-cerrar");

        // Barra de herramientas del mapa
        var btnTogglePanel = document.querySelector("[data-toggle-panel]");
        var btnAjustarVista = document.querySelector("[data-ajustar-vista]");
        var btnLimites = document.querySelector("[data-toggle-limites]");
        var limitesEstadoEl = document.querySelector("[data-limites-estado]");
        var btnsVistaTerritorial = Array.from(document.querySelectorAll("[data-vista-territorial]"));
        var btnRenabap = document.querySelector("[data-toggle-renabap]");
        var renabapEstadoEl = document.querySelector("[data-renabap-estado]");
        var btnsMapaBase = Array.from(document.querySelectorAll("[data-mapa-base]"));
        var btnFullscreen = document.querySelector("[data-fullscreen-mapa]");

        // Pestañas y formulario de alta
        var tabListado = document.getElementById("tab-listado");
        var tabNuevo = document.getElementById("tab-nuevo");
        var panelListado = document.getElementById("panel-listado");
        var panelNuevo = document.getElementById("panel-nuevo");
        var latInput = document.getElementById("input-latitud");
        var lngInput = document.getElementById("input-longitud");
        var localidadInput = panelNuevo ? panelNuevo.querySelector('input[name="Alta.Localidad"]') : null;
        var estadoJurisNuevo = document.getElementById("estado-jurisdiccion-nuevo");

        var nivelActivo = "";
        var cueSeleccionado = "";
        var colegioSeleccionado = null;
        var copiarTimer = null;
        var coordsActuales = "";
        var marcadorNuevo = null;

        // Helpers puros de geometría (ray-casting sobre GeoJSON [lng, lat])
        function puntoEnAnillo(lat, lng, ring) {
            if (!Array.isArray(ring) || ring.length < 3) return false;
            var dentro = false;
            for (var i = 0, j = ring.length - 1; i < ring.length; j = i++) {
                var xi = ring[i][0];
                var yi = ring[i][1];
                var xj = ring[j][0];
                var yj = ring[j][1];
                var intersecta = ((yi > lat) !== (yj > lat)) &&
                    (lng < ((xj - xi) * (lat - yi)) / ((yj - yi) || 1e-12) + xi);
                if (intersecta) dentro = !dentro;
            }
            return dentro;
        }

        function puntoEnPoligono(lat, lng, coords) {
            if (!Array.isArray(coords) || coords.length === 0) return false;
            if (!puntoEnAnillo(lat, lng, coords[0])) return false;
            for (var k = 1; k < coords.length; k++) {
                if (puntoEnAnillo(lat, lng, coords[k])) return false;
            }
            return true;
        }

        function puntoEnGeometria(lat, lng, geometry) {
            if (!geometry || !geometry.type || !Array.isArray(geometry.coordinates)) return false;
            if (!Number.isFinite(lat) || !Number.isFinite(lng)) return false;

            if (geometry.type === "Polygon") {
                return puntoEnPoligono(lat, lng, geometry.coordinates);
            }
            if (geometry.type === "MultiPolygon") {
                for (var p = 0; p < geometry.coordinates.length; p++) {
                    if (puntoEnPoligono(lat, lng, geometry.coordinates[p])) return true;
                }
            }
            return false;
        }

        function escaparHtml(texto) {
            return String(texto || "")
                .replace(/&/g, "&amp;")
                .replace(/</g, "&lt;")
                .replace(/>/g, "&gt;")
                .replace(/"/g, "&quot;")
                .replace(/'/g, "&#39;");
        }

        function distanciaMetros(lat1, lng1, lat2, lng2) {
            var R = 6371000;
            var toRad = Math.PI / 180;
            var dLat = (lat2 - lat1) * toRad;
            var dLng = (lng2 - lng1) * toRad;
            var a = Math.sin(dLat / 2) * Math.sin(dLat / 2) +
                Math.cos(lat1 * toRad) * Math.cos(lat2 * toRad) *
                Math.sin(dLng / 2) * Math.sin(dLng / 2);
            return 2 * R * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
        }

        function evaluarJurisdiccion(lat, lng) {
            if (!partidoFeature) {
                return {
                    disponible: false,
                    dentroLanus: false,
                    localidad: "",
                    barrioPopular: "",
                    barrioCercano: ""
                };
            }
            var dentro = puntoEnGeometria(lat, lng, partidoFeature.geometry);
            var locNombre = "";
            var barrioPop = "";
            var barrioTrad = "";

            if (dentro) {
                for (var i = 0; i < localidadFeatures.length; i++) {
                    var featLoc = localidadFeatures[i];
                    if (puntoEnGeometria(lat, lng, featLoc.geometry)) {
                        locNombre = (featLoc.properties && featLoc.properties.nombre) || "";
                        break;
                    }
                }

                for (var j = 0; j < barriosPopularesFeatures.length; j++) {
                    var featPop = barriosPopularesFeatures[j];
                    if (puntoEnGeometria(lat, lng, featPop.geometry)) {
                        barrioPop = (featPop.properties && featPop.properties.nombre) || "";
                        break;
                    }
                }

                for (var k = 0; k < barriosTradicionalesFeatures.length; k++) {
                    var featTrad = barriosTradicionalesFeatures[k];
                    if (puntoEnGeometria(lat, lng, featTrad.geometry)) {
                        barrioTrad = (featTrad.properties && featTrad.properties.nombre) || "";
                        break;
                    }
                }

                if (!barrioTrad) {
                    var mejorDist = 1500;
                    for (var m = 0; m < barriosTradicionalesFeatures.length; m++) {
                        var featFallback = barriosTradicionalesFeatures[m];
                        var centro = featFallback && featFallback.properties && featFallback.properties.centro;
                        if (!Array.isArray(centro) || centro.length < 2) continue;
                        var dist = distanciaMetros(lat, lng, centro[1], centro[0]);
                        if (dist <= mejorDist) {
                            mejorDist = dist;
                            barrioTrad = (featFallback.properties && featFallback.properties.nombre) || "";
                        }
                    }
                }
            }

            return {
                disponible: true,
                dentroLanus: dentro,
                localidad: locNombre,
                barrioPopular: barrioPop,
                barrioCercano: barrioTrad
            };
        }

        function actualizarBadgeJurisdiccionFicha(c) {
            if (!fichaJurisdiccion || !c) return;
            var jur = evaluarJurisdiccion(c.Latitud, c.Longitud);
            if (!jur.disponible) {
                fichaJurisdiccion.hidden = true;
                fichaJurisdiccion.textContent = "";
                fichaJurisdiccion.className = "colegios-ficha__juris-pill";
                if (fichaBarrio) fichaBarrio.textContent = "No informado";
                return;
            }

            if (jur.dentroLanus) {
                fichaJurisdiccion.textContent = jur.localidad ? ("Lanús · " + jur.localidad) : "Dentro de Lanús";
                fichaJurisdiccion.className = "colegios-ficha__juris-pill is-dentro";
                if (fichaBarrio) {
                    if (jur.barrioCercano && jur.barrioPopular) {
                        fichaBarrio.textContent = jur.barrioCercano + " · " + jur.barrioPopular + " (RENABAP)";
                    } else if (jur.barrioCercano) {
                        fichaBarrio.textContent = jur.barrioCercano;
                    } else if (jur.barrioPopular) {
                        fichaBarrio.textContent = jur.barrioPopular + " (RENABAP)";
                    } else {
                        fichaBarrio.textContent = "No informado";
                    }
                }
            } else {
                fichaJurisdiccion.textContent = "Fuera de Lanús";
                fichaJurisdiccion.className = "colegios-ficha__juris-pill is-fuera";
                if (fichaBarrio) fichaBarrio.textContent = "Fuera de Lanús";
            }
            fichaJurisdiccion.hidden = false;
        }

        function actualizarEstadoJurisdiccionNuevo(lat, lng, autocompletarLocalidad) {
            if (!estadoJurisNuevo) return;
            if (!Number.isFinite(lat) || !Number.isFinite(lng)) {
                estadoJurisNuevo.hidden = true;
                return;
            }

            var jur = evaluarJurisdiccion(lat, lng);
            if (!jur.disponible) {
                estadoJurisNuevo.hidden = true;
                return;
            }

            if (jur.dentroLanus) {
                var partes = ["Dentro del Partido de Lanús (Cód. 168)"];
                if (jur.localidad) partes.push("Localidad: " + jur.localidad);
                if (jur.barrioCercano) partes.push("Barrio: " + jur.barrioCercano);
                if (jur.barrioPopular) partes.push("RENABAP: " + jur.barrioPopular);
                estadoJurisNuevo.textContent = partes.join(" · ");
                estadoJurisNuevo.className = "colegios-jurisdiccion is-dentro";
                if (autocompletarLocalidad && jur.localidad && localidadInput) {
                    localidadInput.value = jur.localidad;
                }
            } else {
                estadoJurisNuevo.textContent = "Fuera de los límites de Lanús (extrajurisdiccional · Art. 2 Anexo I / Intercomunal)";
                estadoJurisNuevo.className = "colegios-jurisdiccion is-fuera";
            }
            estadoJurisNuevo.hidden = false;
        }

        function contarColegiosEnPoligono(geom) {
            if (!geom) return 0;
            var total = 0;
            colegios.forEach(function (c) {
                if (puntoEnGeometria(c.Latitud, c.Longitud, geom)) {
                    total += 1;
                }
            });
            return total;
        }

        function contarColegiosEnLocalidad(feature) {
            var nombre = (feature && feature.properties && feature.properties.nombre) || "";
            var nombreNorm = normalizarTexto(nombre);
            var geom = feature ? feature.geometry : null;
            var total = 0;

            colegios.forEach(function (c) {
                var enPoligono = geom ? puntoEnGeometria(c.Latitud, c.Longitud, geom) : false;
                var mismoNombre = nombreNorm !== "" && normalizarTexto(c.Localidad) === nombreNorm;
                if (enPoligono || mismoNombre) {
                    total += 1;
                }
            });

            return total;
        }

        function crearContenidoTooltipLocalidad(feature) {
            var props = (feature && feature.properties) || {};
            var nombre = props.nombre || "Localidad";
            var cantidad = contarColegiosEnLocalidad(feature);
            var etiqueta = cantidad === 1 ? "1 establecimiento" : (cantidad + " establecimientos");

            var cont = document.createElement("div");
            var titulo = document.createElement("strong");
            titulo.textContent = nombre;
            cont.appendChild(titulo);

            var sub = document.createElement("span");
            sub.className = "colegios-localidad-tooltip__sub";
            sub.textContent = etiqueta;
            cont.appendChild(sub);

            return cont;
        }

        function crearContenidoTooltipBarrioPopular(feature) {
            var props = (feature && feature.properties) || {};
            var nombre = props.nombre || "Barrio Popular";
            var loc = props.localidad || "Lanús";
            var cantidad = contarColegiosEnPoligono(feature ? feature.geometry : null);
            var etiquetaCol = cantidad === 1 ? "1 establecimiento" : (cantidad + " establecimientos");

            var cont = document.createElement("div");
            var titulo = document.createElement("strong");
            titulo.textContent = nombre;
            cont.appendChild(titulo);

            var lineaTipo = document.createElement("span");
            lineaTipo.className = "colegios-localidad-tooltip__sub";
            lineaTipo.textContent = "Barrio Popular (RENABAP) · " + loc;
            cont.appendChild(lineaTipo);

            var detalles = [etiquetaCol];
            if (props.familias != null && props.familias !== "") {
                detalles.push(props.familias + " familias aprox.");
            }
            var lineaDet = document.createElement("span");
            lineaDet.className = "colegios-localidad-tooltip__sub";
            lineaDet.textContent = detalles.join(" · ");
            cont.appendChild(lineaDet);

            return cont;
        }

        function crearContenidoTooltipBarrioTradicional(feature) {
            var props = (feature && feature.properties) || {};
            var nombre = props.nombre || "Barrio";
            var loc = props.localidad || "Lanús";
            var cantidad = contarColegiosEnPoligono(feature ? feature.geometry : null);
            var etiquetaCol = cantidad === 1 ? "1 establecimiento" : (cantidad + " establecimientos");

            var cont = document.createElement("div");
            var titulo = document.createElement("strong");
            titulo.textContent = nombre;
            cont.appendChild(titulo);

            var lineaTipo = document.createElement("span");
            lineaTipo.className = "colegios-localidad-tooltip__sub";
            lineaTipo.textContent = "Barrio · " + loc;
            cont.appendChild(lineaTipo);

            var detalles = [etiquetaCol];
            if (typeof props.areaKm2 === "number" && Number.isFinite(props.areaKm2)) {
                detalles.push(props.areaKm2.toFixed(2).replace(".", ",") + " km² aprox.");
            }
            var lineaDet = document.createElement("span");
            lineaDet.className = "colegios-localidad-tooltip__sub";
            lineaDet.textContent = detalles.join(" · ");
            cont.appendChild(lineaDet);

            return cont;
        }

        function crearContenidoPopup(c) {
            var wrap = document.createElement("div");
            wrap.className = "colegio-popup";

            var badges = document.createElement("div");
            badges.className = "colegio-popup__badges";

            var nivel = document.createElement("span");
            nivel.className = "colegio-popup__nivel";
            nivel.style.setProperty("--nivel-color", colorPorNivel(c.Nivel));
            nivel.textContent = c.Nivel;
            badges.appendChild(nivel);

            var gestion = document.createElement("span");
            gestion.className = "colegio-popup__gestion";
            gestion.textContent = c.Gestion;
            badges.appendChild(gestion);

            wrap.appendChild(badges);

            var titulo = document.createElement("strong");
            titulo.className = "colegio-popup__titulo";
            titulo.textContent = c.Nombre;
            wrap.appendChild(titulo);

            var dir = document.createElement("p");
            dir.className = "colegio-popup__dir";
            dir.textContent = c.Localidad ? (c.Direccion + " · " + c.Localidad) : c.Direccion;
            wrap.appendChild(dir);

            var cue = document.createElement("p");
            cue.className = "colegio-popup__cue";
            cue.textContent = "CUE: " + c.Cue;
            wrap.appendChild(cue);

            return wrap;
        }

        function ocultarFicha(cerrarPopup) {
            cueSeleccionado = "";
            colegioSeleccionado = null;
            cardsSidebar.forEach(function (card) {
                card.classList.remove("is-selected");
                card.removeAttribute("aria-current");
            });
            if (fichaEl) fichaEl.hidden = true;
            if (cerrarPopup) mapa.closePopup();
        }

        function mostrarFicha(c) {
            if (!fichaEl || !c) return;
            colegioSeleccionado = c;

            var latStr = c.Latitud.toFixed(6);
            var lngStr = c.Longitud.toFixed(6);
            coordsActuales = latStr + ", " + lngStr;

            if (fichaNombre) fichaNombre.textContent = c.Nombre;
            if (fichaNivelDot) fichaNivelDot.style.backgroundColor = colorPorNivel(c.Nivel);
            if (fichaNivel) fichaNivel.textContent = c.Nivel;

            if (fichaGestion) {
                fichaGestion.textContent = c.Gestion;
                fichaGestion.className = "colegio-badge " + claseGestion(c.Gestion);
            }

            if (fichaTurno) {
                if (c.Turno && c.Turno.trim()) {
                    fichaTurno.textContent = "Turno: " + c.Turno.trim();
                    fichaTurno.hidden = false;
                } else {
                    fichaTurno.textContent = "";
                    fichaTurno.hidden = true;
                }
            }

            if (fichaCue) fichaCue.textContent = c.Cue;
            if (fichaDireccion) fichaDireccion.textContent = c.Direccion;
            if (fichaLocalidad) {
                fichaLocalidad.textContent = [c.Localidad, c.Partido].filter(Boolean).join(", ");
            }
            if (fichaTelefono) {
                fichaTelefono.textContent = c.Telefono && c.Telefono.trim() ? c.Telefono.trim() : "No informado";
            }
            if (fichaCoordenadas) fichaCoordenadas.textContent = coordsActuales;

            if (fichaGmaps) {
                fichaGmaps.href = "https://www.google.com/maps/search/?api=1&query=" + encodeURIComponent(latStr + "," + lngStr);
            }

            if (fichaCopiar) {
                if (copiarTimer) {
                    clearTimeout(copiarTimer);
                    copiarTimer = null;
                }
                fichaCopiar.textContent = "Copiar coordenadas";
            }

            actualizarBadgeJurisdiccionFicha(c);
            fichaEl.hidden = false;
        }

        function seleccionarColegio(c, opciones) {
            if (!c) return;
            var opts = opciones || {};
            var cueKey = c.Cue.toLowerCase();
            cueSeleccionado = cueKey;

            cardsSidebar.forEach(function (card) {
                var coincide = (card.dataset.cue || "").toLowerCase() === cueKey;
                card.classList.toggle("is-selected", coincide);
                if (coincide) {
                    card.setAttribute("aria-current", "true");
                    if (opts.desdeMapa) {
                        card.scrollIntoView({
                            block: "nearest",
                            behavior: reduceMotion ? "auto" : "smooth"
                        });
                    }
                } else {
                    card.removeAttribute("aria-current");
                }
            });

            if (reduceMotion) {
                mapa.setView([c.Latitud, c.Longitud], 16, { animate: false });
            } else {
                mapa.flyTo([c.Latitud, c.Longitud], 16, { duration: 0.6 });
            }

            var marcador = marcadoresPorCue.get(cueKey);
            if (marcador) {
                marcador.openPopup();
            }

            mostrarFicha(c);
        }

        function sincronizarControlesNivel() {
            chipsNivel.forEach(function (chip) {
                var activo = (chip.dataset.nivel || "") === nivelActivo;
                chip.classList.toggle("is-active", activo);
                chip.setAttribute("aria-pressed", String(activo));
            });

            leyendaBtns.forEach(function (btn) {
                var activo = (btn.dataset.leyendaNivel || "") === nivelActivo && nivelActivo !== "";
                btn.classList.toggle("is-active", activo);
                btn.setAttribute("aria-pressed", String(activo));
            });
        }

        function aplicarFiltros() {
            var q = normalizarTexto(buscador ? buscador.value : "");
            var nivelBuscado = normalizarTexto(nivelActivo);

            marcadoresGroup.clearLayers();
            marcadoresPorCue.clear();

            var visibles = [];
            var cuesVisibles = new Set();

            colegios.forEach(function (c) {
                var coincideNivel = !nivelBuscado || normalizarTexto(c.Nivel).indexOf(nivelBuscado) !== -1;
                if (!coincideNivel) return;

                if (q) {
                    var haystack = normalizarTexto(
                        c.Nombre + " " + c.Direccion + " " + c.Localidad + " " + c.Cue + " " + c.Gestion
                    );
                    if (haystack.indexOf(q) === -1) return;
                }

                visibles.push(c);
                var cueKey = c.Cue.toLowerCase();
                cuesVisibles.add(cueKey);

                var color = colorPorNivel(c.Nivel);
                var marker = L.circleMarker([c.Latitud, c.Longitud], {
                    radius: 8,
                    fillColor: color,
                    color: "#ffffff",
                    weight: 2.5,
                    opacity: 1,
                    fillOpacity: 0.94
                });

                marker.bindPopup(crearContenidoPopup(c), { maxWidth: 280 });
                marker.on("click", function () {
                    seleccionarColegio(c, { desdeMapa: true });
                });

                marcadoresGroup.addLayer(marker);
                marcadoresPorCue.set(cueKey, marker);
            });

            itemsSidebar.forEach(function (li) {
                var key = (li.dataset.cue || "").toLowerCase();
                li.hidden = !cuesVisibles.has(key);
            });

            if (contadorEl) {
                contadorEl.textContent = "Mostrando " + visibles.length + " de " + colegios.length;
            }

            if (estadoVacio) {
                estadoVacio.hidden = visibles.length > 0;
                if (visibles.length === 0) {
                    if (colegios.length === 0) {
                        if (estadoVacioTitulo) estadoVacioTitulo.textContent = "Todavía no hay colegios cargados.";
                        if (estadoVacioDesc) estadoVacioDesc.textContent = "Importá el padrón de Lanús desde Georef o cargá un establecimiento manualmente.";
                    } else {
                        if (estadoVacioTitulo) estadoVacioTitulo.textContent = "No encontramos colegios con ese filtro.";
                        if (estadoVacioDesc) estadoVacioDesc.textContent = "Probá con otro nombre, dirección, localidad o nivel educativo.";
                    }
                }
            }

            if (cueSeleccionado && !cuesVisibles.has(cueSeleccionado)) {
                ocultarFicha(true);
            } else if (cueSeleccionado) {
                var activo = marcadoresPorCue.get(cueSeleccionado);
                if (activo) activo.openPopup();
            }

            sincronizarControlesNivel();
        }

        function ajustarVistaMapa() {
            var capas = marcadoresGroup.getLayers();
            if (capas.length > 0) {
                mapa.fitBounds(marcadoresGroup.getBounds(), {
                    padding: [40, 40],
                    maxZoom: 15,
                    animate: !reduceMotion
                });
            } else if (capaLimitePartido && capaLimitePartido.getBounds && capaLimitePartido.getBounds().isValid()) {
                mapa.fitBounds(capaLimitePartido.getBounds(), {
                    padding: [32, 32],
                    maxZoom: 14,
                    animate: !reduceMotion
                });
            } else {
                mapa.setView(CENTRO_LANUS, ZOOM_DEFECTO, { animate: !reduceMotion });
            }
        }

        // Eventos de filtrado
        if (buscador) {
            buscador.addEventListener("input", aplicarFiltros);
        }

        chipsNivel.forEach(function (chip) {
            chip.addEventListener("click", function () {
                nivelActivo = chip.dataset.nivel || "";
                aplicarFiltros();
            });
        });

        leyendaBtns.forEach(function (btn) {
            btn.addEventListener("click", function () {
                var nivelBtn = btn.dataset.leyendaNivel || "";
                nivelActivo = nivelActivo === nivelBtn ? "" : nivelBtn;
                aplicarFiltros();
            });
        });

        if (btnLimpiarFiltros) {
            btnLimpiarFiltros.addEventListener("click", function () {
                if (buscador) buscador.value = "";
                nivelActivo = "";
                aplicarFiltros();
                if (buscador) buscador.focus();
            });
        }

        // Eventos de selección desde el sidebar
        cardsSidebar.forEach(function (card) {
            card.addEventListener("click", function () {
                var cueKey = (card.dataset.cue || "").toLowerCase();
                var colegio = colegiosPorCue.get(cueKey);
                if (colegio) {
                    seleccionarColegio(colegio, { desdeMapa: false });
                    return;
                }
                var lat = parseFloat(card.dataset.lat || "");
                var lng = parseFloat(card.dataset.lng || "");
                if (!isNaN(lat) && !isNaN(lng)) {
                    mapa.flyTo([lat, lng], 16, reduceMotion ? { duration: 0, animate: false } : { duration: 0.6 });
                }
            });
        });

        // Ficha flotante: copiar coordenadas y cerrar
        function copiarTexto(texto) {
            if (navigator.clipboard && typeof navigator.clipboard.writeText === "function") {
                return navigator.clipboard.writeText(texto);
            }
            return new Promise(function (resolve, reject) {
                try {
                    var area = document.createElement("textarea");
                    area.value = texto;
                    area.setAttribute("readonly", "");
                    area.style.position = "fixed";
                    area.style.opacity = "0";
                    document.body.appendChild(area);
                    area.select();
                    document.execCommand("copy");
                    document.body.removeChild(area);
                    resolve();
                } catch (err) {
                    reject(err);
                }
            });
        }

        if (fichaCopiar) {
            fichaCopiar.addEventListener("click", function () {
                if (!coordsActuales) return;
                copiarTexto(coordsActuales).then(function () {
                    fichaCopiar.textContent = "Copiado";
                    if (copiarTimer) clearTimeout(copiarTimer);
                    copiarTimer = setTimeout(function () {
                        fichaCopiar.textContent = "Copiar coordenadas";
                        copiarTimer = null;
                    }, 2000);
                }).catch(function () {
                    fichaCopiar.textContent = "No se pudo copiar";
                });
            });
        }

        if (fichaCerrar) {
            fichaCerrar.addEventListener("click", function () {
                ocultarFicha(true);
            });
        }

        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape" && fichaEl && !fichaEl.hidden) {
                ocultarFicha(true);
            }
        });

        // Barra flotante del mapa
        if (btnTogglePanel) {
            btnTogglePanel.addEventListener("click", function () {
                var colapsado = workspace.classList.toggle("is-panel-collapsed");
                btnTogglePanel.setAttribute("aria-expanded", String(!colapsado));
                btnTogglePanel.textContent = colapsado ? "Mostrar panel" : "Ocultar panel";
                requestAnimationFrame(invalidarMapa);
                setTimeout(invalidarMapa, 240);
            });
        }

        if (btnAjustarVista) {
            btnAjustarVista.addEventListener("click", ajustarVistaMapa);
        }

        function sincronizarControlesLimites() {
            if (btnLimites) {
                btnLimites.setAttribute("aria-pressed", String(limitesVisibles));
                if (limitesEstadoEl) limitesEstadoEl.textContent = limitesVisibles ? "Activo" : "Oculto";
            }
            if (btnRenabap) {
                btnRenabap.setAttribute("aria-pressed", String(renabapVisible));
                if (renabapEstadoEl) renabapEstadoEl.textContent = renabapVisible ? "Activo" : "Oculto";
            }
            btnsVistaTerritorial.forEach(function (btn) {
                var valor = btn.dataset.vistaTerritorial || "";
                var activo = valor === vistaTerritorial;
                btn.classList.toggle("is-active", activo);
                btn.setAttribute("aria-pressed", String(activo));
            });
        }

        function aplicarVisibilidadCapasLimites() {
            var mostrarLocalidades = vistaTerritorial === "localidades" || vistaTerritorial === "ambos";
            var mostrarBarrios = vistaTerritorial === "barrios" || vistaTerritorial === "ambos";

            if (capaLimitePartido) {
                if (limitesVisibles && !mapa.hasLayer(capaLimitePartido)) {
                    capaLimitePartido.addTo(mapa);
                } else if (!limitesVisibles && mapa.hasLayer(capaLimitePartido)) {
                    mapa.removeLayer(capaLimitePartido);
                }
            }
            if (capaLocalidades) {
                if (mostrarLocalidades && !mapa.hasLayer(capaLocalidades)) {
                    capaLocalidades.addTo(mapa);
                } else if (!mostrarLocalidades && mapa.hasLayer(capaLocalidades)) {
                    mapa.removeLayer(capaLocalidades);
                }
            }
            if (capaBarriosPopulares) {
                if (renabapVisible && !mapa.hasLayer(capaBarriosPopulares)) {
                    capaBarriosPopulares.addTo(mapa);
                } else if (!renabapVisible && mapa.hasLayer(capaBarriosPopulares)) {
                    mapa.removeLayer(capaBarriosPopulares);
                }
            }
            if (capaBarriosTradicionales) {
                if (mostrarBarrios && !mapa.hasLayer(capaBarriosTradicionales)) {
                    capaBarriosTradicionales.addTo(mapa);
                } else if (!mostrarBarrios && mapa.hasLayer(capaBarriosTradicionales)) {
                    mapa.removeLayer(capaBarriosTradicionales);
                }
            }
            if (capaBarriosEtiquetas) {
                if (mostrarBarrios && !mapa.hasLayer(capaBarriosEtiquetas)) {
                    capaBarriosEtiquetas.addTo(mapa);
                } else if (!mostrarBarrios && mapa.hasLayer(capaBarriosEtiquetas)) {
                    mapa.removeLayer(capaBarriosEtiquetas);
                }
            }
            sincronizarControlesLimites();
        }

        function refrescarJurisdiccionActiva() {
            if (colegioSeleccionado && fichaEl && !fichaEl.hidden) {
                actualizarBadgeJurisdiccionFicha(colegioSeleccionado);
            }
            if (panelNuevo && !panelNuevo.hidden && latInput && lngInput) {
                var latActual = parseFloat(String(latInput.value || "").replace(",", "."));
                var lngActual = parseFloat(String(lngInput.value || "").replace(",", "."));
                actualizarEstadoJurisdiccionNuevo(latActual, lngActual, false);
            }
        }

        if (btnLimites) {
            btnLimites.addEventListener("click", function () {
                limitesVisibles = !limitesVisibles;
                aplicarVisibilidadCapasLimites();
            });
        }

        if (btnRenabap) {
            btnRenabap.addEventListener("click", function () {
                renabapVisible = !renabapVisible;
                aplicarVisibilidadCapasLimites();
            });
        }

        btnsVistaTerritorial.forEach(function (btn) {
            btn.addEventListener("click", function () {
                vistaTerritorial = btn.dataset.vistaTerritorial || "barrios";
                aplicarVisibilidadCapasLimites();
            });
        });

        function cargarLimitesLanus() {
            fetch("/data/limites-lanus.geojson", { headers: { "Accept": "application/geo+json, application/json" } })
                .then(function (resp) {
                    if (!resp.ok) throw new Error("HTTP " + resp.status);
                    return resp.json();
                })
                .then(function (fc) {
                    if (!fc || !Array.isArray(fc.features)) return;

                    partidoFeature = null;
                    localidadFeatures = [];

                    fc.features.forEach(function (feat) {
                        var tipo = feat && feat.properties ? feat.properties.tipo : "";
                        if (tipo === "partido" && !partidoFeature) {
                            partidoFeature = feat;
                        } else if (tipo === "localidad") {
                            localidadFeatures.push(feat);
                        }
                    });

                    if (partidoFeature) {
                        capaLimitePartido = L.geoJSON(partidoFeature, {
                            pane: "limitesPartidoPane",
                            interactive: false,
                            style: {
                                color: "#0077b6",
                                weight: 3,
                                opacity: 0.92,
                                fillColor: "#0284c7",
                                fillOpacity: 0.035
                            }
                        });
                    }

                    if (localidadFeatures.length > 0) {
                        capaLocalidades = L.geoJSON(localidadFeatures, {
                            pane: "limitesLocalidadesPane",
                            interactive: true,
                            style: function (feat) {
                                var fill = (feat && feat.properties && feat.properties.color) || "#0284c7";
                                return {
                                    color: "#475569",
                                    weight: 1.4,
                                    dashArray: "5 5",
                                    opacity: 0.72,
                                    fillColor: fill,
                                    fillOpacity: 0.05
                                };
                            },
                            onEachFeature: function (feat, layer) {
                                layer.bindTooltip(crearContenidoTooltipLocalidad(feat), {
                                    sticky: true,
                                    className: "colegios-localidad-tooltip"
                                });

                                layer.on("mouseover", function () {
                                    layer.setStyle({
                                        fillOpacity: 0.14,
                                        weight: 2,
                                        color: "#0284c7"
                                    });
                                    layer.setTooltipContent(crearContenidoTooltipLocalidad(feat));
                                });

                                layer.on("mouseout", function () {
                                    if (capaLocalidades) {
                                        capaLocalidades.resetStyle(layer);
                                    }
                                });

                                layer.on("click", function (ev) {
                                    L.DomEvent.stopPropagation(ev);
                                    if (panelNuevo && !panelNuevo.hidden) {
                                        if (ev && ev.latlng) {
                                            colocarPuntoNuevo(ev.latlng.lat, ev.latlng.lng);
                                        }
                                        return;
                                    }
                                    if (layer.getBounds && layer.getBounds().isValid()) {
                                        mapa.fitBounds(layer.getBounds(), {
                                            padding: [36, 36],
                                            animate: !reduceMotion
                                        });
                                    }
                                });
                            }
                        });
                    }

                    aplicarVisibilidadCapasLimites();

                    if (colegios.length === 0 && capaLimitePartido) {
                        ajustarVistaMapa();
                    }

                    refrescarJurisdiccionActiva();
                })
                .catch(function () {
                    // Si el archivo no está disponible, se degradan las capas jurisdiccionales silenciosamente
                });
        }

        function cargarBarriosLanus() {
            fetch("/data/barrios-lanus.geojson", { headers: { "Accept": "application/geo+json, application/json" } })
                .then(function (resp) {
                    if (!resp.ok) throw new Error("HTTP " + resp.status);
                    return resp.json();
                })
                .then(function (fc) {
                    if (!fc || !Array.isArray(fc.features)) return;

                    barriosPopularesFeatures = [];
                    barriosTradicionalesFeatures = [];

                    fc.features.forEach(function (feat) {
                        var tipo = feat && feat.properties ? feat.properties.tipo : "";
                        if (tipo === "barrio_popular") {
                            barriosPopularesFeatures.push(feat);
                        } else if (tipo === "barrio_tradicional") {
                            barriosTradicionalesFeatures.push(feat);
                        }
                    });

                    if (barriosPopularesFeatures.length > 0) {
                        capaBarriosPopulares = L.geoJSON(barriosPopularesFeatures, {
                            pane: "barriosPoligonosPane",
                            interactive: true,
                            style: {
                                color: "#c2410c",
                                weight: 1.8,
                                opacity: 0.9,
                                fillColor: "#f97316",
                                fillOpacity: 0.16
                            },
                            onEachFeature: function (feat, layer) {
                                layer.bindTooltip(crearContenidoTooltipBarrioPopular(feat), {
                                    sticky: true,
                                    className: "colegios-barrio-tooltip"
                                });

                                layer.on("mouseover", function () {
                                    layer.setStyle({
                                        fillOpacity: 0.28,
                                        weight: 2.4
                                    });
                                    layer.setTooltipContent(crearContenidoTooltipBarrioPopular(feat));
                                });

                                layer.on("mouseout", function () {
                                    if (capaBarriosPopulares) {
                                        capaBarriosPopulares.resetStyle(layer);
                                    }
                                });

                                layer.on("click", function (ev) {
                                    L.DomEvent.stopPropagation(ev);
                                    if (panelNuevo && !panelNuevo.hidden) {
                                        if (ev && ev.latlng) {
                                            colocarPuntoNuevo(ev.latlng.lat, ev.latlng.lng);
                                        }
                                        return;
                                    }
                                    if (layer.getBounds && layer.getBounds().isValid()) {
                                        mapa.fitBounds(layer.getBounds(), {
                                            padding: [48, 48],
                                            maxZoom: 16,
                                            animate: !reduceMotion
                                        });
                                    }
                                });
                            }
                        });
                    }

                    if (barriosTradicionalesFeatures.length > 0) {
                        capaBarriosTradicionales = L.geoJSON(barriosTradicionalesFeatures, {
                            pane: "barriosTradicionalesPane",
                            interactive: true,
                            style: function (feat) {
                                var fill = (feat && feat.properties && feat.properties.color) || "#0284c7";
                                return {
                                    color: "#334155",
                                    weight: 1.3,
                                    dashArray: "4 3",
                                    opacity: 0.78,
                                    fillColor: fill,
                                    fillOpacity: 0.14
                                };
                            },
                            onEachFeature: function (feat, layer) {
                                layer.bindTooltip(crearContenidoTooltipBarrioTradicional(feat), {
                                    sticky: true,
                                    className: "colegios-barrio-trad-tooltip"
                                });

                                layer.on("mouseover", function () {
                                    layer.setStyle({
                                        fillOpacity: 0.28,
                                        weight: 2.3,
                                        color: "#00699C",
                                        dashArray: null
                                    });
                                    layer.setTooltipContent(crearContenidoTooltipBarrioTradicional(feat));
                                });

                                layer.on("mouseout", function () {
                                    if (capaBarriosTradicionales) {
                                        capaBarriosTradicionales.resetStyle(layer);
                                    }
                                });

                                layer.on("click", function (ev) {
                                    L.DomEvent.stopPropagation(ev);
                                    if (panelNuevo && !panelNuevo.hidden) {
                                        if (ev && ev.latlng) {
                                            colocarPuntoNuevo(ev.latlng.lat, ev.latlng.lng);
                                        }
                                        return;
                                    }
                                    if (layer.getBounds && layer.getBounds().isValid()) {
                                        mapa.fitBounds(layer.getBounds(), {
                                            padding: [44, 44],
                                            maxZoom: 16,
                                            animate: !reduceMotion
                                        });
                                    }
                                });
                            }
                        });

                        capaBarriosEtiquetas = L.layerGroup();
                        barriosTradicionalesFeatures.forEach(function (feat) {
                            var props = feat.properties || {};
                            var centro = props.centro;
                            if (!Array.isArray(centro) || centro.length < 2) return;
                            var lng = centro[0];
                            var lat = centro[1];
                            var nombre = props.nombre || "Barrio";

                            var markerBarrio = L.marker([lat, lng], {
                                pane: "barriosEtiquetasPane",
                                interactive: false,
                                icon: L.divIcon({
                                    className: "colegios-barrio-pin",
                                    html: '<span class="colegios-barrio-label">' + escaparHtml(nombre) + "</span>",
                                    iconSize: null
                                })
                            });

                            capaBarriosEtiquetas.addLayer(markerBarrio);
                        });
                    }

                    aplicarVisibilidadCapasLimites();
                    refrescarJurisdiccionActiva();
                })
                .catch(function () {
                    // Si el archivo de barrios no está disponible, se degrada silenciosamente
                });
        }

        function seleccionarMapaBase(clave) {
            var nuevaCapa = capasBase[clave];
            if (!nuevaCapa || clave === capaActual) return;

            var anterior = capasBase[capaActual];
            if (anterior && mapa.hasLayer(anterior)) {
                mapa.removeLayer(anterior);
            }
            nuevaCapa.addTo(mapa);
            capaActual = clave;

            btnsMapaBase.forEach(function (btn) {
                var activo = (btn.dataset.mapaBase || "") === clave;
                btn.classList.toggle("is-active", activo);
                btn.setAttribute("aria-pressed", String(activo));
            });
        }

        btnsMapaBase.forEach(function (btn) {
            btn.addEventListener("click", function () {
                seleccionarMapaBase(btn.dataset.mapaBase || "ign-gris");
            });
        });

        var ignCargoOk = false;
        var ignErrorCount = 0;
        capaIgnGris.on("tileload", function () {
            ignCargoOk = true;
            ignErrorCount = 0;
        });
        capaIgnGris.on("tileerror", function () {
            if (capaActual !== "ign-gris" || ignCargoOk) return;
            ignErrorCount += 1;
            if (ignErrorCount > 4) {
                seleccionarMapaBase("osm");
            }
        });

        function actualizarClaseZoom() {
            mapaEl.classList.toggle("colegios-mapa--zoom-bajo", mapa.getZoom() < 13);
        }
        mapa.on("zoomend", actualizarClaseZoom);

        function actualizarEstadoFullscreen() {
            if (!btnFullscreen) return;
            var activo = document.fullscreenElement === workspace ||
                workspace.classList.contains("is-fullscreen-fallback");
            btnFullscreen.setAttribute("aria-pressed", String(activo));
            btnFullscreen.textContent = activo ? "Salir de pantalla completa" : "Pantalla completa";
            requestAnimationFrame(invalidarMapa);
            setTimeout(invalidarMapa, 120);
        }

        if (btnFullscreen) {
            btnFullscreen.addEventListener("click", function () {
                if (document.fullscreenElement === workspace) {
                    if (typeof document.exitFullscreen === "function") {
                        document.exitFullscreen().catch(function () {
                            workspace.classList.remove("is-fullscreen-fallback");
                            actualizarEstadoFullscreen();
                        });
                    }
                    return;
                }

                if (workspace.classList.contains("is-fullscreen-fallback")) {
                    workspace.classList.remove("is-fullscreen-fallback");
                    actualizarEstadoFullscreen();
                    return;
                }

                if (typeof workspace.requestFullscreen === "function") {
                    workspace.requestFullscreen().catch(function () {
                        workspace.classList.add("is-fullscreen-fallback");
                        actualizarEstadoFullscreen();
                    });
                } else {
                    workspace.classList.add("is-fullscreen-fallback");
                    actualizarEstadoFullscreen();
                }
            });

            document.addEventListener("fullscreenchange", actualizarEstadoFullscreen);
        }

        // Pestañas accesibles (Listado / + Nuevo colegio)
        var tabs = [tabListado, tabNuevo].filter(Boolean);

        function activarTab(nombre, moverFoco) {
            var esNuevo = nombre === "nuevo" && tabNuevo && panelNuevo;
            if (tabListado && panelListado) {
                tabListado.setAttribute("aria-selected", String(!esNuevo));
                tabListado.setAttribute("tabindex", !esNuevo ? "0" : "-1");
                panelListado.hidden = esNuevo;
            }
            if (tabNuevo && panelNuevo) {
                tabNuevo.setAttribute("aria-selected", String(esNuevo));
                tabNuevo.setAttribute("tabindex", esNuevo ? "0" : "-1");
                panelNuevo.hidden = !esNuevo;
            }
            if (!esNuevo && marcadorNuevo) {
                mapa.removeLayer(marcadorNuevo);
                marcadorNuevo = null;
            }
            if (esNuevo && latInput && lngInput) {
                var latInit = parseFloat(String(latInput.value || "").replace(",", "."));
                var lngInit = parseFloat(String(lngInput.value || "").replace(",", "."));
                actualizarEstadoJurisdiccionNuevo(latInit, lngInit, false);
            } else if (!esNuevo && estadoJurisNuevo) {
                estadoJurisNuevo.hidden = true;
            }
            if (moverFoco) {
                var targetTab = esNuevo ? tabNuevo : tabListado;
                if (targetTab) targetTab.focus();
            }
        }

        if (tabListado) {
            tabListado.addEventListener("click", function () {
                activarTab("listado", false);
            });
        }
        if (tabNuevo) {
            tabNuevo.addEventListener("click", function () {
                activarTab("nuevo", false);
            });
        }

        tabs.forEach(function (tab, index) {
            tab.addEventListener("keydown", function (event) {
                if (!tabs.length) return;
                var nextIdx = null;
                if (event.key === "ArrowRight") nextIdx = (index + 1) % tabs.length;
                else if (event.key === "ArrowLeft") nextIdx = (index - 1 + tabs.length) % tabs.length;
                else if (event.key === "Home") nextIdx = 0;
                else if (event.key === "End") nextIdx = tabs.length - 1;

                if (nextIdx !== null) {
                    event.preventDefault();
                    var nextTab = tabs[nextIdx];
                    activarTab(nextTab === tabNuevo ? "nuevo" : "listado", true);
                }
            });
        });

        // Marcador temporal arrastrable al hacer clic en el mapa en modo "+ Nuevo colegio"
        function actualizarInputsCoordenadas(lat, lng) {
            if (latInput) latInput.value = lat.toFixed(6);
            if (lngInput) lngInput.value = lng.toFixed(6);
        }

        function colocarMarcadorNuevo(lat, lng) {
            if (marcadorNuevo) {
                marcadorNuevo.setLatLng([lat, lng]);
                return;
            }
            marcadorNuevo = L.marker([lat, lng], { draggable: true }).addTo(mapa);
            marcadorNuevo.on("dragend", function () {
                var pos = marcadorNuevo.getLatLng();
                actualizarInputsCoordenadas(pos.lat, pos.lng);
                actualizarEstadoJurisdiccionNuevo(pos.lat, pos.lng, true);
            });
        }

        function colocarPuntoNuevo(lat, lng) {
            actualizarInputsCoordenadas(lat, lng);
            colocarMarcadorNuevo(lat, lng);
            actualizarEstadoJurisdiccionNuevo(lat, lng, true);
        }

        function manejarCambioManualCoordenadas() {
            if (!latInput || !lngInput) return;
            var latVal = parseFloat(String(latInput.value || "").replace(",", "."));
            var lngVal = parseFloat(String(lngInput.value || "").replace(",", "."));
            if (!Number.isFinite(latVal) || !Number.isFinite(lngVal)) return;
            colocarMarcadorNuevo(latVal, lngVal);
            actualizarEstadoJurisdiccionNuevo(latVal, lngVal, true);
        }

        if (latInput) latInput.addEventListener("change", manejarCambioManualCoordenadas);
        if (lngInput) lngInput.addEventListener("change", manejarCambioManualCoordenadas);

        mapa.on("click", function (event) {
            if (!panelNuevo || panelNuevo.hidden) return;
            colocarPuntoNuevo(event.latlng.lat, event.latlng.lng);
        });

        // Estado inicial
        sincronizarControlesLimites();
        actualizarClaseZoom();
        activarTab(workspace.dataset.tabInicial === "nuevo" ? "nuevo" : "listado", false);
        aplicarFiltros();
        cargarLimitesLanus();
        cargarBarriosLanus();
        if (colegios.length > 0) {
            ajustarVistaMapa();
        }
    });
})();
