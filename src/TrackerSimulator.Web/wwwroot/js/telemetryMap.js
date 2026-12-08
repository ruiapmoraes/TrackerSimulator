window.telemetryMap = (() => {
    let map = null;
    let connection = null;
    let fittedInitialBounds = false;
    let trailsVisible = true;
    const markers = new Map();
    const trails = new Map();
    const originMarkers = new Map();
    const trailDots = new Map();

    function getStatusColor(telemetry) {
        if (!telemetry.ignitionOn) return "#64748b";
        return telemetry.speedKmh > 0 ? "#22c55e" : "#f59e0b";
    }

    function formatTimestamp(isoString) {
        if (!isoString) return "-";
        return new Date(isoString).toLocaleString("pt-BR", {
            day: "2-digit",
            month: "2-digit",
            year: "numeric",
            hour: "2-digit",
            minute: "2-digit",
            second: "2-digit"
        });
    }

    function buildAddressHtml(address) {
        if (!address) return "";

        const rows = [];
        if (address.street) {
            rows.push(`<div class="popup-row"><span>Logradouro</span><strong>${address.street}</strong></div>`);
        }
        if (address.neighborhood) {
            rows.push(`<div class="popup-row"><span>Bairro</span><strong>${address.neighborhood}</strong></div>`);
        }
        const cepCity = [address.postalCode, address.city].filter(Boolean).join(" · ");
        if (cepCity) {
            rows.push(`<div class="popup-row"><span>CEP / Cidade</span><strong>${cepCity}</strong></div>`);
        }

        return rows.length > 0 ? `<div class="popup-address">${rows.join("")}</div>` : "";
    }

    function buildPopupHtml(telemetry) {
        const ignitionText = telemetry.ignitionOn ? "Ligada" : "Desligada";
        return `
            <div class="map-popup">
                <div class="popup-header">
                    <strong>${telemetry.deviceId}</strong>
                    <span class="popup-pill">Seq #${telemetry.sequenceNumber}</span>
                </div>
                <div class="popup-grid">
                    <div class="popup-row"><span>Velocidade</span><strong>${telemetry.speedKmh.toFixed(1)} km/h</strong></div>
                    <div class="popup-row"><span>Altitude</span><strong>${telemetry.altitudeMeters.toFixed(1)} m</strong></div>
                    <div class="popup-row"><span>Ignição</span><strong>${ignitionText}</strong></div>
                    <div class="popup-row"><span>Bateria</span><strong>${telemetry.batteryPercent}%</strong></div>
                    <div class="popup-row"><span>Odômetro</span><strong>${telemetry.odometerKm.toFixed(2)} km</strong></div>
                </div>
                ${buildAddressHtml(telemetry.address)}
                <div class="popup-footer">
                    <span>Captura: ${formatTimestamp(telemetry.timestampUtc)}</span>
                </div>
            </div>
        `;
    }

    function buildTrailPointPopupHtml(deviceId, point) {
        return `
            <div class="map-popup">
                <div class="popup-header">
                    <strong>${deviceId}</strong>
                    <span class="popup-pill">Seq #${point.sequenceNumber}</span>
                </div>
                <div class="popup-grid">
                    <div class="popup-row"><span>Velocidade</span><strong>${point.speedKmh.toFixed(1)} km/h</strong></div>
                    <div class="popup-row"><span>Altitude</span><strong>${point.altitudeMeters.toFixed(1)} m</strong></div>
                    <div class="popup-row"><span>Coords</span><strong>${point.latitude.toFixed(5)}, ${point.longitude.toFixed(5)}</strong></div>
                </div>
                ${buildAddressHtml(point.address)}
                <div class="popup-footer">
                    <span>Captura: ${formatTimestamp(point.timestampUtc)}</span>
                </div>
            </div>
        `;
    }

    function upsertDevice(state) {
        if (!map || !state || !state.latest) return;

        const t = state.latest;
        const latLng = [t.latitude, t.longitude];
        const color = getStatusColor(t);

        let marker = markers.get(t.deviceId);
        if (!marker) {
            marker = L.circleMarker(latLng, {
                radius: 8,
                color: "#ffffff",
                weight: 2,
                fillColor: color,
                fillOpacity: 0.95
            }).addTo(map);
            marker.bindPopup(buildPopupHtml(t));
            markers.set(t.deviceId, marker);
        } else {
            marker.setLatLng(latLng);
            marker.setStyle({ fillColor: color });
            marker.setPopupContent(buildPopupHtml(t));
        }

        if (Array.isArray(state.trail) && state.trail.length > 0) {
            const path = state.trail.map(p => [p.latitude, p.longitude]);

            if (path.length > 1) {
                let polyline = trails.get(t.deviceId);
                if (!polyline) {
                    polyline = L.polyline(path, {
                        color: color,
                        weight: 3.5,
                        opacity: 0.75
                    });
                    if (trailsVisible) {
                        polyline.addTo(map);
                    }
                    trails.set(t.deviceId, polyline);
                } else {
                    polyline.setLatLngs(path);
                    polyline.setStyle({ color: color });
                }

                let origin = originMarkers.get(t.deviceId);
                if (!origin) {
                    origin = L.circleMarker(path[0], {
                        radius: 4,
                        color: color,
                        weight: 2,
                        fillColor: "#0f172a",
                        fillOpacity: 1
                    });
                    if (trailsVisible) {
                        origin.addTo(map);
                    }
                    originMarkers.set(t.deviceId, origin);
                } else {
                    origin.setLatLng(path[0]);
                    origin.setStyle({ color: color });
                }
            }

            let dotGroup = trailDots.get(t.deviceId);
            if (!dotGroup) {
                dotGroup = { layer: L.layerGroup(), renderedCount: 0, lastSeq: -1 };
                if (trailsVisible) {
                    dotGroup.layer.addTo(map);
                }
                trailDots.set(t.deviceId, dotGroup);
            }

            // Rebuild if trail was cleared or capped/shifted
            if (state.trail.length < dotGroup.renderedCount) {
                dotGroup.layer.clearLayers();
                dotGroup.renderedCount = 0;
                dotGroup.lastSeq = -1;
            }

            for (let i = dotGroup.renderedCount; i < state.trail.length; i++) {
                const pt = state.trail[i];
                if (pt.sequenceNumber <= dotGroup.lastSeq) continue;

                const dot = L.circleMarker([pt.latitude, pt.longitude], {
                    radius: 3.5,
                    color: "#ffffff",
                    weight: 1.5,
                    fillColor: color,
                    fillOpacity: 0.9
                });
                dot.bindPopup(buildTrailPointPopupHtml(t.deviceId, pt));
                dot.addTo(dotGroup.layer);
                dotGroup.lastSeq = pt.sequenceNumber;
            }
            dotGroup.renderedCount = state.trail.length;
        }
    }

    async function loadInitialSnapshot() {
        try {
            const response = await fetch("/api/telemetry");
            if (!response.ok) return;
            const snapshot = await response.json();
            snapshot.forEach(upsertDevice);

            if (!fittedInitialBounds && snapshot.length > 0) {
                const group = L.featureGroup(Array.from(markers.values()));
                map.fitBounds(group.getBounds().pad(0.2), { maxZoom: 15 });
                fittedInitialBounds = true;
            }
        } catch (err) {
            console.warn("Falha ao carregar snapshot inicial:", err);
        }
    }

    async function startSignalR() {
        if (connection) return;

        connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/telemetry")
            .withAutomaticReconnect()
            .build();

        connection.on("TelemetryUpdated", (state) => {
            upsertDevice(state);
            if (!fittedInitialBounds && markers.size > 0) {
                const first = markers.values().next().value;
                map.setView(first.getLatLng(), 14);
                fittedInitialBounds = true;
            }
        });

        try {
            await connection.start();
        } catch (err) {
            console.error("Erro ao conectar ao SignalR:", err);
        }
    }

    async function init(elementId) {
        if (map) return;

        map = L.map(elementId).setView([-23.55052, -46.633308], 13);
        L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
            attribution: "&copy; OpenStreetMap contributors",
            maxZoom: 19
        }).addTo(map);

        await loadInitialSnapshot();
        await startSignalR();
    }

    function focusDevice(deviceId) {
        if (!map) return;
        const marker = markers.get(deviceId);
        if (!marker) return;

        map.setView(marker.getLatLng(), Math.max(map.getZoom(), 15), { animate: true });
        marker.openPopup();
    }

    function clearTrails() {
        trails.forEach(polyline => polyline.remove());
        trails.clear();
        originMarkers.forEach(origin => origin.remove());
        originMarkers.clear();
        trailDots.forEach(dotGroup => dotGroup.layer.remove());
        trailDots.clear();
    }

    function setTrailsVisible(visible) {
        trailsVisible = Boolean(visible);
        if (!map) return;

        trails.forEach(polyline => {
            if (trailsVisible) {
                polyline.addTo(map);
            } else {
                polyline.remove();
            }
        });

        originMarkers.forEach(origin => {
            if (trailsVisible) {
                origin.addTo(map);
            } else {
                origin.remove();
            }
        });

        trailDots.forEach(dotGroup => {
            if (trailsVisible) {
                dotGroup.layer.addTo(map);
            } else {
                dotGroup.layer.remove();
            }
        });
    }

    return {
        init,
        focusDevice,
        clearTrails,
        setTrailsVisible
    };
})();
