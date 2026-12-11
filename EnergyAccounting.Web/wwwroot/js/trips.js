const API_URL = "http://localhost:5100/api";

const searchForm = document.getElementById("searchForm");
const tripsList = document.getElementById("tripsList");

// Пошук рейсів
searchForm.addEventListener("submit", async function (event) {
    event.preventDefault();

    const from = document.getElementById("departure").value.trim();
    const to = document.getElementById("destination").value.trim();
    const date = document.getElementById("date").value;

    const params = new URLSearchParams();

    if (from) params.append("from", from);
    if (to) params.append("to", to);
    if (date) params.append("date", date);

    tripsList.innerHTML = "<p>Завантаження рейсів...</p>";

    try {
        const response = await fetch(
            `${API_URL}/trips?${params.toString()}`
        );

        if (!response.ok) {
            throw new Error("Не вдалося завантажити рейси.");
        }

        const trips = await response.json();

        if (!trips.length) {
            tripsList.innerHTML =
                "<p class='empty-message'>За вашим запитом рейсів не знайдено.</p>";
            return;
        }

        tripsList.innerHTML = trips.map(trip => `
            <article class="trip-card">
                <div>
                    <h3>${escapeHtml(trip.fromCity)} → ${escapeHtml(trip.toCity)}</h3>
                    <p>Відправлення: ${formatDate(trip.departureAt)}</p>
                    <p>Прибуття: ${formatDate(trip.arrivalAt)}</p>
                    <p>Проміжні зупинки: ${escapeHtml(trip.stops)}</p>
                    <p>Платформа: ${escapeHtml(trip.platform)}</p>
                    <p><strong>Вартість: ${trip.price} грн</strong></p>
                </div>

                <button
                    class="search-button details-button"
                    type="button"
                    data-trip-id="${trip.id}">
                    Детальніше
                </button>
            </article>
        `).join("");

    } catch (error) {
        tripsList.innerHTML =
            `<p class="empty-message">${escapeHtml(error.message)}</p>`;
    }
});

// Обробка натискання кнопок у списку рейсів і деталях
tripsList.addEventListener("click", async function (event) {

    // Натискання кнопки бронювання
    const bookButton = event.target.closest(".book-seat-button");

    if (bookButton) {
        await createBooking(
            bookButton.dataset.tripId,
            bookButton.dataset.seatId,
            bookButton
        );

        return;
    }

    // Натискання кнопки перегляду деталей
    const detailsButton = event.target.closest(".details-button");

    if (detailsButton) {
        await showTripDetails(detailsButton.dataset.tripId);
    }
});

// Завантаження детальної інформації про рейс
async function showTripDetails(tripId, message = "") {
    const oldDetails = tripsList.querySelector(".trip-details");

    if (oldDetails) {
        oldDetails.remove();
    }

    try {
        const response = await fetch(`${API_URL}/trips/${tripId}`);

        if (!response.ok) {
            throw new Error("Не вдалося завантажити інформацію про рейс.");
        }

        const trip = await response.json();

        const seatsHtml = (trip.seats || []).map(seat => {
            if (seat.isAvailable) {
                return `
                    <button
                        type="button"
                        class="seat bookable book-seat-button"
                        data-trip-id="${trip.id}"
                        data-seat-id="${escapeHtml(seat.seatNumber)}">
                        Місце ${escapeHtml(seat.seatNumber)} — забронювати
                    </button>
                `;
            }

            return `
                <span class="seat occupied">
                    Місце ${escapeHtml(seat.seatNumber)} — зайняте
                </span>
            `;
        }).join("");

        const details = document.createElement("div");
        details.className = "trip-details";

        details.innerHTML = `
            <h3>Інформація про рейс №${trip.id}</h3>

            ${message
                ? `<p class="booking-message">${escapeHtml(message)}</p>`
                : ""}

            <p><strong>Маршрут:</strong>
                ${escapeHtml(trip.fromCity)} → ${escapeHtml(trip.toCity)}
            </p>

            <p><strong>Відправлення:</strong>
                ${formatDate(trip.departureAt)}
            </p>

            <p><strong>Прибуття:</strong>
                ${formatDate(trip.arrivalAt)}
            </p>

            <p><strong>Вартість:</strong> ${trip.price} грн</p>

            <p><strong>Усього місць:</strong> ${trip.totalSeats}</p>

            <p><strong>Вільних місць:</strong> ${trip.availableSeats}</p>

            <h4>Оберіть вільне місце для бронювання</h4>

            <div class="seats-list">
                ${seatsHtml || "<p>Місць немає.</p>"}
            </div>
        `;

        tripsList.appendChild(details);

    } catch (error) {
        alert(error.message);
    }
}

// Створення бронювання

async function createBooking(tripId, seatId, button) {
    const token = localStorage.getItem("accessToken");

    if (!token) {
        alert("Для бронювання потрібно увійти в систему.");
        window.location.href = "/Login";
        return;
    }

    button.disabled = true;
    button.textContent = "Бронювання...";

    try {
        const response = await fetch(`${API_URL}/bookings`, {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                ...getAuthHeaders()
            },
            body: JSON.stringify({
                tripId: Number(tripId),
                seatId: seatId
            })
        });

        const result = await response.json();

        if (response.status === 401) {
            localStorage.removeItem("accessToken");
            localStorage.removeItem("userEmail");
            alert("Сесія завершилася. Увійдіть у систему повторно.");
            window.location.href = "/Login";
            return;
        }

        if (!response.ok) {
            throw new Error(
                result.message || "Не вдалося створити бронювання."
            );
        }

        await showTripDetails(
            tripId,
            `Бронювання успішно створено! Номер бронювання: ${result.id}`
        );

    } catch (error) {
        alert(error.message);

        button.disabled = false;
        button.textContent = `Місце ${seatId} — забронювати`;
    }
}


// Форматування дати
function formatDate(value) {
    if (!value) return "Не вказано";

    return new Date(value).toLocaleString("uk-UA", {
        dateStyle: "short",
        timeStyle: "short"
    });
}

// Захист тексту, який виводиться в HTML
function escapeHtml(value) {
    return String(value ?? "").replace(/[&<>"']/g, character => ({
        "&": "&amp;",
        "<": "&lt;",
        ">": "&gt;",
        '"': "&quot;",
        "'": "&#39;"
    })[character]);
}