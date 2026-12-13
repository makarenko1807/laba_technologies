
const API_URL = "http://localhost:5100/api";

const bookingsList = document.getElementById("bookingsList");
const notificationsList = document.getElementById("notificationsList");
const accountEmail = document.getElementById("accountEmail");

if (accountEmail) {
    accountEmail.textContent =
        localStorage.getItem("userEmail") || "Не вказано";
}

if (!localStorage.getItem("accessToken")) {
    window.location.href = "/Login";
}

//доповнення v1.0 — завантаження сповіщень пасажира
async function loadNotifications() {
    if (!notificationsList) return;

    notificationsList.innerHTML =
        "<p>Завантаження сповіщень...</p>";

    try {
        const response = await fetch(`${API_URL}/notifications`, {
            headers: { ...getAuthHeaders() }
        });

        if (!response.ok) {
            throw new Error("Не вдалося завантажити сповіщення.");
        }

        const notifications = await response.json();

        if (!notifications.length) {
            notificationsList.innerHTML =
                "<p class='empty-message'>Нових сповіщень поки немає.</p>";
            return;
        }

        notificationsList.innerHTML = notifications.map(item => `
            <article class="trip-card notification-card">
                <div>
                    <h3>${escapeHtml(item.title)}</h3>
                    <p>${escapeHtml(item.message)}</p>
                    <small>${formatDate(item.createdAt)}</small>
                    <p>
                        <strong>${item.isRead ? "Прочитано" : "Нове повідомлення"}</strong>
                    </p>
                </div>

                ${!item.isRead ? `
                    <button
                        type="button"
                        class="search-button notification-read-button"
                        data-notification-id="${escapeHtml(item.id)}">
                        Позначити прочитаним
                    </button>
                ` : ""}
            </article>
        `).join("");

    } catch (error) {
        notificationsList.innerHTML =
            `<p class="empty-message">${escapeHtml(error.message)}</p>`;
    }
}

//доповнення v1.0 — позначення сповіщення прочитаним
notificationsList?.addEventListener("click", async event => {
    const button = event.target.closest(".notification-read-button");
    if (!button) return;

    const id = button.dataset.notificationId;
    button.disabled = true;
    button.textContent = "Оновлення...";

    try {
        const response = await fetch(
            `${API_URL}/notifications/${id}/read`,
            {
                method: "POST",
                headers: { ...getAuthHeaders() }
            }
        );

        if (!response.ok) {
            throw new Error("Не вдалося оновити статус сповіщення.");
        }

        await loadNotifications();
    } catch (error) {
        alert(error.message);
        button.disabled = false;
        button.textContent = "Позначити прочитаним";
    }
});

// Завантаження бронювань поточного користувача
async function loadBookings() {
    bookingsList.innerHTML = "<p>Завантаження бронювань...</p>";

    try {
        const response = await fetch(`${API_URL}/bookings`, {
            method: "GET",
            headers: { ...getAuthHeaders() }
        });

        if (response.status === 401) {
            localStorage.removeItem("accessToken");
            localStorage.removeItem("userEmail");
            alert("Для перегляду бронювань потрібно увійти в систему.");
            window.location.href = "/Login";
            return;
        }

        if (!response.ok) {
            throw new Error("Не вдалося завантажити бронювання.");
        }

        const bookings = await response.json();

        if (!bookings.length) {
            bookingsList.innerHTML =
                "<p class='empty-message'>Бронювань поки немає.</p>";
            return;
        }

        bookingsList.innerHTML = bookings.map(booking => {
            const isActive =
                booking.status === 0 || booking.status === "Active";

            return `
                <article class="trip-card booking-card">
                    <div>
                        <h3>Бронювання</h3>
                        <p><strong>Номер:</strong> ${escapeHtml(booking.id)}</p>
                        <p><strong>ID рейсу:</strong> ${booking.tripId}</p>
                        <p><strong>Місце:</strong> ${escapeHtml(booking.seatId)}</p>
                        <p><strong>Дата створення:</strong> ${formatDate(booking.createdAt)}</p>
                        <p>
                            <strong>Статус:</strong>
                            <span class="${isActive ? "active-status" : "cancelled-status"}">
                                ${isActive ? "Активне" : "Скасоване"}
                            </span>
                        </p>
                        ${booking.cancelledAt
                            ? `<p><strong>Дата скасування:</strong> ${formatDate(booking.cancelledAt)}</p>`
                            : ""}
                    </div>

                    <div class="booking-actions">
                        ${isActive ? `
                            <button
                                type="button"
                                class="search-button ticket-button"
                                data-ticket-id="${escapeHtml(booking.id)}">
                                Електронний квиток
                            </button>

                            <button
                                type="button"
                                class="cancel-button"
                                data-booking-id="${escapeHtml(booking.id)}">
                                Скасувати бронювання
                            </button>
                        ` : ""}
                    </div>

                    <div class="ticket-details"
                         id="ticket-${escapeHtml(booking.id)}"
                         hidden>
                        <h3>Електронний квиток</h3>
                        <p><strong>Номер квитка:</strong> ${escapeHtml(booking.id)}</p>
                        <p><strong>Маршрут:</strong>
                            ${escapeHtml(booking.trip?.fromCity)} —
                            ${escapeHtml(booking.trip?.toCity)}
                        </p>
                        <p><strong>Відправлення:</strong>
                            ${formatDate(booking.trip?.departureAt)}
                        </p>
                        <p><strong>Прибуття:</strong>
                            ${formatDate(booking.trip?.arrivalAt)}
                        </p>
                        <p><strong>Місце:</strong>
                            ${escapeHtml(booking.seat?.seatNumber || booking.seatId)}
                        </p>
                        <p><strong>Платформа:</strong>
                            ${escapeHtml(booking.trip?.platform || "Не вказано")}
                        </p>
                        <p><strong>Проміжні зупинки:</strong>
                            ${escapeHtml(booking.trip?.stops || "Без зупинок")}
                        </p>
                        <p><strong>Вартість:</strong>
                            ${booking.trip?.price ?? "Не вказано"} грн
                        </p>
                    </div>
                </article>
            `;
        }).join("");

    } catch (error) {
        bookingsList.innerHTML =
            `<p class="empty-message">${escapeHtml(error.message)}</p>`;
    }
}

// Перегляд електронного квитка
bookingsList.addEventListener("click", event => {
    const button = event.target.closest(".ticket-button");
    if (!button) return;

    const ticket = document.getElementById(
        `ticket-${button.dataset.ticketId}`
    );

    if (!ticket) return;

    ticket.hidden = !ticket.hidden;
    button.textContent = ticket.hidden
        ? "Електронний квиток"
        : "Сховати квиток";
});

// Скасування бронювання
bookingsList.addEventListener("click", async event => {
    const button = event.target.closest(".cancel-button");
    if (!button) return;

    if (!confirm("Ви дійсно хочете скасувати це бронювання?")) {
        return;
    }

    const bookingId = button.dataset.bookingId;
    button.disabled = true;
    button.textContent = "Скасування...";

    try {
        const response = await fetch(
            `${API_URL}/bookings/${bookingId}/cancel`,
            {
                method: "POST",
                headers: { ...getAuthHeaders() }
            }
        );

        const result = await response.json();

        if (!response.ok) {
            throw new Error(
                result.message || "Не вдалося скасувати бронювання."
            );
        }

        alert(result.message || "Бронювання скасовано.");
        await loadBookings();

    } catch (error) {
        alert(error.message);
        button.disabled = false;
        button.textContent = "Скасувати бронювання";
    }
});

function formatDate(value) {
    if (!value) return "Не вказано";

    return new Date(value).toLocaleString("uk-UA", {
        dateStyle: "short",
        timeStyle: "short"
    });
}

function escapeHtml(value) {
    return String(value ?? "").replace(/[&<>"']/g, character => ({
        "&": "&amp;",
        "<": "&lt;",
        ">": "&gt;",
        '"': "&quot;",
        "'": "&#39;"
    })[character]);
}

void loadBookings();
void loadNotifications();
