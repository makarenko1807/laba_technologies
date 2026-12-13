
const API_URL = "http://localhost:5100/api";

const searchForm = document.getElementById("searchForm");
const tripsList = document.getElementById("tripsList");
const journeysList = document.getElementById("journeysList");
const resultsCount = document.getElementById("resultsCount");
const sortTrips = document.getElementById("sortTrips");

let currentTrips = [];
let currentJourneys = [];

//доповнення v1.0 — початкове завантаження
document.addEventListener("DOMContentLoaded", () => {
    const dateInput = document.getElementById("date");

    if (dateInput) {
        dateInput.min = new Date().toISOString().slice(0, 10);
    }

    loadTrips();
});

//доповнення v1.0 — пошук
searchForm?.addEventListener("submit", async event => {
    event.preventDefault();

    await loadTrips();

    document.getElementById("results")
        ?.scrollIntoView({ behavior: "smooth" });
});

//доповнення v1.0 — заміна міст
document.getElementById("swapCities")?.addEventListener("click", () => {
    const from = document.getElementById("departure");
    const to = document.getElementById("destination");

    [from.value, to.value] = [to.value, from.value];
});

//доповнення v1.0 — зміна сортування
sortTrips?.addEventListener("change", () => {
    renderTrips();
    renderJourneys();
});

//доповнення v1.0 — зміна фільтрів
["tripType", "minPrice", "maxPrice"].forEach(id => {
    document.getElementById(id)?.addEventListener("change", loadTrips);
});

//доповнення v1.0 — скидання фільтрів
document.getElementById("resetFilters")?.addEventListener("click", async () => {
    document.getElementById("tripType").value = "";
    document.getElementById("minPrice").value = "";
    document.getElementById("maxPrice").value = "";

    await loadTrips();
});

//доповнення v1.0 — отримання рейсів
async function loadTrips() {
    const from = document.getElementById("departure")?.value.trim() || "";
    const to = document.getElementById("destination")?.value.trim() || "";
    const date = document.getElementById("date")?.value || "";

    const type = document.getElementById("tripType")?.value || "";
    const minPrice = document.getElementById("minPrice")?.value || "";
    const maxPrice = document.getElementById("maxPrice")?.value || "";
    const sort = sortTrips?.value || "date";

    if (minPrice !== "" && Number(minPrice) < 0) {
        showSearchError("Мінімальна ціна не може бути від'ємною.");
        return;
    }

    if (maxPrice !== "" && Number(maxPrice) < 0) {
        showSearchError("Максимальна ціна не може бути від'ємною.");
        return;
    }

    if (
        minPrice !== "" &&
        maxPrice !== "" &&
        Number(minPrice) > Number(maxPrice)
    ) {
        showSearchError("Мінімальна ціна не може бути більшою за максимальну.");
        return;
    }

    const params = new URLSearchParams();

    if (from) params.set("from", from);
    if (to) params.set("to", to);
    if (date) params.set("date", date);
    if (type) params.set("type", type);
    if (minPrice !== "") params.set("minPrice", minPrice);
    if (maxPrice !== "") params.set("maxPrice", maxPrice);
    if (sort) params.set("sort", sort);

    tripsList.innerHTML = `
        <div class="loading-card">
            <span class="loader"></span>
            Шукаємо доступні рейси…
        </div>`;

    journeysList.innerHTML = "";
    resultsCount.textContent = "Оновлюємо список…";

    try {
        const response = await fetch(
            `${API_URL}/trips?${params.toString()}`
        );

        const result = await response.json().catch(() => []);

        if (!response.ok) {
            throw new Error(
                result.message || "Не вдалося завантажити рейси."
            );
        }

        currentTrips = Array.isArray(result) ? result : [];

        renderTrips();

        // Маршрути з пересадками шукаємо, коли задано всі три параметри.
        await loadJourneys(from, to, date, type, minPrice, maxPrice, sort);

    } catch (error) {
        currentTrips = [];
        currentJourneys = [];

        resultsCount.textContent = "Не вдалося завантажити";

        tripsList.innerHTML = `
            <div class="empty-message">
                ${escapeHtml(error.message)}
            </div>`;

        journeysList.innerHTML = "";
    }
}

//доповнення v1.0 — пошук маршрутів із пересадками
async function loadJourneys(from, to, date, type, minPrice, maxPrice, sort) {
    currentJourneys = [];
    journeysList.innerHTML = "";

    if (!from || !to || !date) {
        return;
    }

    const params = new URLSearchParams({
        from,
        to,
        date,
        sort: sort || "date"
    });

    if (type) params.set("type", type);
    if (minPrice !== "") params.set("minPrice", minPrice);
    if (maxPrice !== "") params.set("maxPrice", maxPrice);

    try {
        const response = await fetch(
            `${API_URL}/journeys?${params.toString()}`
        );

        const result = await response.json().catch(() => ({}));

        if (!response.ok) {
            throw new Error(
                result.message || "Не вдалося знайти маршрути з пересадками."
            );
        }

        let transfers = Array.isArray(result.transfers)
            ? result.transfers
            : [];

        currentJourneys = transfers;

        renderJourneys();

    } catch (error) {
        journeysList.innerHTML = `
            <div class="empty-message">
                ${escapeHtml(error.message)}
            </div>`;
    }
}

//доповнення v1.0 — відображення прямих рейсів
function renderTrips() {
    const trips = [...currentTrips];
    const sort = sortTrips?.value || "date";

    if (sort === "price") {
        trips.sort((a, b) => Number(a.price) - Number(b.price));
    } else if (sort === "price-desc") {
        trips.sort((a, b) => Number(b.price) - Number(a.price));
    } else if (sort === "arrival") {
        trips.sort(
            (a, b) => new Date(a.arrivalAt) - new Date(b.arrivalAt)
        );
    } else {
        trips.sort(
            (a, b) => new Date(a.departureAt) - new Date(b.departureAt)
        );
    }

    resultsCount.textContent = `Знайдено прямих рейсів: ${trips.length}`;

    if (!trips.length) {
        tripsList.innerHTML = `
            <div class="empty-message">
                Прямих рейсів за цим запитом не знайдено.
                Перевір маршрути з пересадками нижче.
            </div>`;
        return;
    }

    tripsList.innerHTML = trips.map(trip => `
        <article class="trip-card" data-trip-card="${trip.id}">
            <div class="trip-main">
                <div class="trip-route">
                    <div class="trip-point">
                        <strong>${escapeHtml(trip.fromCity)}</strong>
                        <small>
                            ${formatTime(trip.departureAt)}
                            · ${formatDateOnly(trip.departureAt)}
                        </small>
                    </div>

                    <div class="trip-connector">автобус</div>

                    <div class="trip-point">
                        <strong>${escapeHtml(trip.toCity)}</strong>
                        <small>
                            ${formatTime(trip.arrivalAt)}
                            · ${formatDateOnly(trip.arrivalAt)}
                        </small>
                    </div>
                </div>

                <div class="trip-meta">
                    <span>◷ ${duration(trip.departureAt, trip.arrivalAt)}</span>
                    <span>⌖ ${escapeHtml(trip.stops || "Без проміжних зупинок")}</span>
                    <span>▦ ${escapeHtml(trip.platform || "Платформа не вказана")}</span>
                    <span>${trip.tripType === "International" ? "Міжнародний" : "Внутрішній"} рейс</span>
                    ${trip.carrierName
                        ? `<span>Перевізник: ${escapeHtml(trip.carrierName)}</span>`
                        : ""}
                </div>
            </div>

            <div class="trip-side">
                <div>
                    <div class="trip-price">
                        ${formatPrice(trip.price)}
                        <small>грн</small>
                    </div>
                    <div class="trip-available">
                        Переглянути вільні місця
                    </div>
                </div>

                <button
                    class="details-button"
                    type="button"
                    data-trip-id="${trip.id}"
                    data-host-id="details-${trip.id}">
                    Обрати місце <span>→</span>
                </button>
            </div>

            <div class="trip-details-host" id="details-${trip.id}"></div>
        </article>
    `).join("");
}

//доповнення v1.0 — відображення маршрутів із пересадкою
function renderJourneys() {
    const journeys = [...currentJourneys];
    const sort = sortTrips?.value || "date";

    journeys.sort((a, b) => {
        if (sort === "price") {
            return Number(a.totalPrice) - Number(b.totalPrice);
        }

        if (sort === "price-desc") {
            return Number(b.totalPrice) - Number(a.totalPrice);
        }

        if (sort === "arrival") {
            return new Date(a.legs?.[1]?.arrivalAt) -
                new Date(b.legs?.[1]?.arrivalAt);
        }

        return new Date(a.legs?.[0]?.departureAt) -
            new Date(b.legs?.[0]?.departureAt);
    });

    if (!journeys.length) {
        journeysList.innerHTML = "";
        return;
    }

    journeysList.innerHTML = `
        <div class="journeys-heading">
            <span class="section-eyebrow">АЛЬТЕРНАТИВНІ МАРШРУТИ</span>
            <h2>Рейси з пересадками</h2>
            <p>Можна дістатися до пункту призначення через проміжне місто.</p>
        </div>

        ${journeys.map((journey, journeyIndex) => `
            <article class="trip-card transfer-card">
                <div class="transfer-summary">
                    <h3>
                        ${escapeHtml(journey.legs?.[0]?.fromCity || "")}
                        →
                        ${escapeHtml(journey.legs?.[1]?.toCity || "")}
                    </h3>

                    <p>
                        Пересадка у місті:
                        <strong>${escapeHtml(journey.transferCity || "")}</strong>
                    </p>

                    <p>
                        Очікування:
                        ${Math.floor((journey.waitingMinutes || 0) / 60)} год
                        ${(journey.waitingMinutes || 0) % 60} хв
                    </p>

                    <strong class="transfer-price">
                        ${formatPrice(journey.totalPrice)} грн
                    </strong>
                </div>

                <div class="transfer-legs">
                    ${(journey.legs || []).map((leg, legIndex) => `
                        <div class="transfer-leg">
                            <div>
                                <strong>
                                    ${escapeHtml(leg.fromCity)}
                                    →
                                    ${escapeHtml(leg.toCity)}
                                </strong>
                                <p>
                                    ${formatDate(leg.departureAt)}
                                    — ${formatDate(leg.arrivalAt)}
                                </p>
                                <p>
                                    Перевізник:
                                    ${escapeHtml(leg.carrierName || "Не вказано")}
                                </p>
                                <p>
                                    Вільних місць: ${leg.availableSeats}
                                </p>
                            </div>

                            <button
                                type="button"
                                class="details-button"
                                data-trip-id="${leg.tripId}"
                                data-host-id="journey-details-${journeyIndex}-${legIndex}">
                                Переглянути місця
                            </button>

                            <div
                                class="trip-details-host"
                                id="journey-details-${journeyIndex}-${legIndex}">
                            </div>
                        </div>
                    `).join("")}
                </div>

                <p class="search-footnote">
                    Кожен сегмент маршруту бронюється окремо.
                    Перед бронюванням перевір вільні місця на обох рейсах.
                </p>
            </article>
        `).join("")}
    `;
}

//доповнення v1.0 — обробка кнопок рейсів і бронювання
document.addEventListener("click", async event => {
    const bookButton = event.target.closest(".book-seat-button");

    if (bookButton) {
        await createBooking(
            bookButton.dataset.tripId,
            bookButton.dataset.seatId,
            bookButton.dataset.hostId
        );
        return;
    }

    const closeButton = event.target.closest("[data-close-details]");

    if (closeButton) {
        const hostId = closeButton.dataset.hostId;
        const tripId = closeButton.dataset.tripId;
        const host = document.getElementById(hostId);

        if (host) host.innerHTML = "";

        const button = document.querySelector(
            `.details-button[data-trip-id="${tripId}"][data-host-id="${hostId}"]`
        );

        if (button) {
            button.innerHTML = "Переглянути місця";
        }

        return;
    }

    const detailsButton = event.target.closest(".details-button");

    if (detailsButton) {
        const tripId = detailsButton.dataset.tripId;
        const hostId = detailsButton.dataset.hostId;
        const host = document.getElementById(hostId);

        if (!host) return;

        if (host.innerHTML.trim()) {
            host.innerHTML = "";
            detailsButton.innerHTML = "Переглянути місця";
        } else {
            await showTripDetails(tripId, hostId);
            detailsButton.innerHTML = "Сховати місця";
        }
    }
});

//доповнення v1.0 — детальна інформація про рейс
async function showTripDetails(tripId, hostId, message = "", isError = false) {
    const host = document.getElementById(hostId);

    if (!host) return;

    host.innerHTML = `
        <div class="loading-card">
            <span class="loader"></span>
            Завантажуємо схему місць…
        </div>`;

    try {
        const response = await fetch(`${API_URL}/trips/${tripId}`);
        const trip = await response.json().catch(() => ({}));

        if (!response.ok) {
            throw new Error(
                trip.message || "Не вдалося завантажити деталі рейсу."
            );
        }

        const seatsHtml = (trip.seats || []).map(seat => {
            if (seat.isAvailable) {
                return `
                    <button
                        type="button"
                        class="seat bookable book-seat-button"
                        data-trip-id="${trip.id}"
                        data-seat-id="${escapeHtml(seat.seatNumber)}"
                        data-host-id="${escapeHtml(hostId)}"
                        title="Забронювати місце ${escapeHtml(seat.seatNumber)}">
                        ${escapeHtml(seat.seatNumber)}
                    </button>`;
            }

            return `
                <button
                    type="button"
                    class="seat occupied"
                    disabled
                    title="Місце зайняте">
                    ${escapeHtml(seat.seatNumber)}
                </button>`;
        }).join("");

        host.innerHTML = `
            <section class="trip-details">
                <div class="details-top">
                    <div>
                        <span class="section-eyebrow">ДЕТАЛІ ПОЇЗДКИ</span>
                        <h3>
                            ${escapeHtml(trip.fromCity)}
                            —
                            ${escapeHtml(trip.toCity)}
                        </h3>
                    </div>

                    <button
                        type="button"
                        class="details-close"
                        data-close-details="true"
                        data-trip-id="${trip.id}"
                        data-host-id="${escapeHtml(hostId)}"
                        aria-label="Закрити деталі">
                        ×
                    </button>
                </div>

                <div class="details-grid">
                    <div class="detail-tile">
                        <small>Відправлення</small>
                        <strong>${formatDate(trip.departureAt)}</strong>
                    </div>

                    <div class="detail-tile">
                        <small>Прибуття</small>
                        <strong>${formatDate(trip.arrivalAt)}</strong>
                    </div>

                    <div class="detail-tile">
                        <small>Платформа</small>
                        <strong>${escapeHtml(trip.platform || "Не вказано")}</strong>
                    </div>

                    <div class="detail-tile">
                        <small>Вартість</small>
                        <strong>${formatPrice(trip.price)} грн</strong>
                    </div>

                    <div class="detail-tile">
                        <small>Тип рейсу</small>
                        <strong>
                            ${trip.tripType === "International"
                                ? "Міжнародний"
                                : "Внутрішній"}
                        </strong>
                    </div>

                    <div class="detail-tile">
                        <small>Перевізник</small>
                        <strong>${escapeHtml(trip.carrierName || "Не вказано")}</strong>
                    </div>
                </div>

                <div class="detail-tile">
                    <small>Проміжні зупинки</small>
                    <strong>${escapeHtml(trip.stops || "Без зупинок")}</strong>
                </div>

                <div class="seat-heading">
                    <h4>Обери місце в автобусі</h4>
                    <div class="seat-legend">
                        <span><i class="legend-dot"></i> Вільне</span>
                        <span><i class="legend-dot busy"></i> Зайняте</span>
                    </div>
                </div>

                <div class="seats-list">
                    ${seatsHtml || "<span>Місць поки немає.</span>"}
                </div>

                ${message ? `
                    <div class="seat-message ${isError ? "error" : ""}">
                        ${escapeHtml(message)}
                    </div>
                ` : ""}

                <p class="search-footnote">
                    Натисни на вільне місце, щоб створити бронювання.
                    Для цього потрібно увійти в акаунт.
                </p>
            </section>`;
    } catch (error) {
        host.innerHTML = `
            <div class="seat-message error">
                ${escapeHtml(error.message)}
            </div>`;
    }
}

//доповнення v1.0 — створення бронювання
async function createBooking(tripId, seatId, hostId) {
    const token = localStorage.getItem("accessToken");

    if (!token) {
        alert("Щоб забронювати квиток, спочатку увійди у свій акаунт.");
        window.location.href = "/Login";
        return;
    }

    try {
        const response = await fetch(`${API_URL}/bookings`, {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                ...getAuthHeaders()
            },
            body: JSON.stringify({
                tripId: Number(tripId),
                seatId
            })
        });

        const result = await response.json().catch(() => ({}));

        if (response.status === 401) {
            localStorage.removeItem("accessToken");
            localStorage.removeItem("userEmail");
            window.location.href = "/Login";
            return;
        }

        if (!response.ok) {
            throw new Error(
                result.message || "Не вдалося створити бронювання."
            );
        }

        alert(
            `Місце ${seatId} успішно заброньовано. Квиток доступний в особистому кабінеті.`
        );

        await loadTrips();

        // Оновлюємо схему місць у відповідному блоці.
        await showTripDetails(tripId, hostId);

    } catch (error) {
        await showTripDetails(
            tripId,
            hostId,
            error.message,
            true
        );
    }
}

//доповнення v1.0 — повідомлення про помилку пошуку
function showSearchError(message) {
    resultsCount.textContent = "Перевір параметри пошуку";

    tripsList.innerHTML = `
        <div class="empty-message">
            ${escapeHtml(message)}
        </div>`;

    journeysList.innerHTML = "";
}

// Форматування дати й часу
function formatDate(value) {
    if (!value) return "Не вказано";

    return new Date(value).toLocaleString("uk-UA", {
        day: "2-digit",
        month: "long",
        year: "numeric",
        hour: "2-digit",
        minute: "2-digit"
    });
}

function formatDateOnly(value) {
    if (!value) return "";

    return new Date(value).toLocaleDateString("uk-UA", {
        day: "2-digit",
        month: "short"
    });
}

function formatTime(value) {
    if (!value) return "--:--";

    return new Date(value).toLocaleTimeString("uk-UA", {
        hour: "2-digit",
        minute: "2-digit"
    });
}

function duration(start, end) {
    const minutes = Math.max(
        0,
        Math.round((new Date(end) - new Date(start)) / 60000)
    );

    return `${Math.floor(minutes / 60)} год ${minutes % 60} хв`;
}

function formatPrice(value) {
    return Number(value || 0).toLocaleString("uk-UA");
}

// Захист HTML
function escapeHtml(value) {
    return String(value ?? "").replace(/[&<>"']/g, character => ({
        "&": "&amp;",
        "<": "&lt;",
        ">": "&gt;",
        '"': "&quot;",
        "'": "&#39;"
    })[character]);
}
