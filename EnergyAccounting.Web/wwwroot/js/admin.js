
const API_URL = "http://localhost:5100/api";

const adminTripsList = document.getElementById("adminTripsList");
const passengersTable = document.getElementById("passengersTable");
const bookingsTable = document.getElementById("bookingsTable");
const carriersTable = document.getElementById("carriersTable");

const tripForm = document.getElementById("tripForm");
const tripFormContainer = document.getElementById("tripFormContainer");
const tripFormMessage = document.getElementById("tripFormMessage");

const carrierForm = document.getElementById("carrierForm");
const carrierFormMessage = document.getElementById("carrierFormMessage");

let adminTrips = [];
let adminCarriers = [];

//доповнення v1.0 — перевірка авторизації
if (!localStorage.getItem("accessToken")) {
    window.location.href = "/Login";
}

//доповнення v1.0 — універсальний запит до API
async function adminFetch(url, options = {}) {
    const response = await fetch(`${API_URL}${url}`, {
        ...options,
        headers: {
            ...getAuthHeaders(),
            ...(options.headers || {})
        }
    });

    if (response.status === 401) {
        localStorage.removeItem("accessToken");
        localStorage.removeItem("userEmail");
        window.location.href = "/Login";

        throw new Error("Потрібно повторно увійти в систему.");
    }

    if (response.status === 403) {
        throw new Error("Доступ дозволений тільки адміністратору.");
    }

    return response;
}

//доповнення v1.0 — статистика адміністратора
async function loadDashboard() {
    try {
        const response = await adminFetch("/admin/dashboard");

        if (!response.ok) {
            throw new Error("Не вдалося завантажити статистику.");
        }

        const data = await response.json();

        document.getElementById("statTrips").textContent =
            data.totalTrips ?? 0;

        document.getElementById("statPassengers").textContent =
            data.totalPassengers ?? 0;

        document.getElementById("statBookings").textContent =
            data.totalBookings ?? 0;

        document.getElementById("statActiveBookings").textContent =
            data.activeBookings ?? 0;

        document.getElementById("statOccupied").textContent =
            data.occupiedSeats ?? 0;

        document.getElementById("statAvailable").textContent =
            data.availableSeats ?? 0;

        document.getElementById("statOccupancy").textContent =
            `${Number(data.occupancyPercent ?? 0).toFixed(1)}%`;

    } catch (error) {
        document.getElementById("adminStats").innerHTML =
            `<p>${escapeHtml(error.message)}</p>`;
    }
}

//доповнення v1.0 — завантаження рейсів
async function loadAdminTrips() {
    adminTripsList.innerHTML = "<p>Завантаження рейсів...</p>";

    try {
        const response = await adminFetch("/trips");

        if (!response.ok) {
            throw new Error("Не вдалося завантажити рейси.");
        }

        adminTrips = await response.json();

        if (!adminTrips.length) {
            adminTripsList.innerHTML =
                "<p class='empty-message'>Рейсів поки немає.</p>";

            fillNotificationTripSelect();
            return;
        }

        adminTripsList.innerHTML = `
            <table class="admin-table">
                <thead>
                    <tr>
                        <th>ID</th>
                        <th>Маршрут</th>
                        <th>Тип</th>
                        <th>Перевізник</th>
                        <th>Відправлення</th>
                        <th>Прибуття</th>
                        <th>Ціна</th>
                        <th>Дії</th>
                    </tr>
                </thead>

                <tbody>
                    ${adminTrips.map(trip => `
                        <tr>
                            <td>${trip.id}</td>

                            <td>
                                ${escapeHtml(trip.fromCity)}
                                —
                                ${escapeHtml(trip.toCity)}
                            </td>

                            <td>
                                ${trip.tripType === "International"
                                    ? "Міжнародний"
                                    : "Внутрішній"}
                            </td>

                            <td>
                                ${escapeHtml(trip.carrierName || "Не вказано")}
                            </td>

                            <td>${formatDate(trip.departureAt)}</td>
                            <td>${formatDate(trip.arrivalAt)}</td>
                            <td>${formatPrice(trip.price)} грн</td>

                            <td>
                                <button
                                    type="button"
                                    class="search-button edit-trip-button"
                                    data-trip-id="${trip.id}">
                                    Редагувати
                                </button>

                                <button
                                    type="button"
                                    class="cancel-button cancel-trip-button"
                                    data-trip-id="${trip.id}">
                                    Скасувати рейс
                                </button>
                            </td>
                        </tr>
                    `).join("")}
                </tbody>
            </table>
        `;

        fillNotificationTripSelect();

    } catch (error) {
        adminTripsList.innerHTML =
            `<p class="empty-message">${escapeHtml(error.message)}</p>`;
    }
}

//доповнення v1.0 — список рейсів у формі сповіщень
function fillNotificationTripSelect() {
    const select = document.getElementById("notifyTripId");

    if (!select) return;

    select.innerHTML = `
        <option value="">Оберіть рейс</option>

        ${adminTrips.map(trip => `
            <option value="${trip.id}">
                #${trip.id} —
                ${escapeHtml(trip.fromCity)} —
                ${escapeHtml(trip.toCity)}
            </option>
        `).join("")}
    `;
}

//доповнення v1.0 — список перевізників
async function loadCarriers() {
    carriersTable.innerHTML = "<p>Завантаження перевізників...</p>";

    try {
        const response = await adminFetch("/carriers");

        if (!response.ok) {
            throw new Error("Не вдалося завантажити перевізників.");
        }

        adminCarriers = await response.json();

        fillCarrierSelect();

        if (!adminCarriers.length) {
            carriersTable.innerHTML =
                "<p class='empty-message'>Перевізників поки немає.</p>";
            return;
        }

        carriersTable.innerHTML = `
            <table class="admin-table">
                <thead>
                    <tr>
                        <th>ID</th>
                        <th>Назва</th>
                        <th>Телефон</th>
                        <th>Email</th>
                        <th>Дії</th>
                    </tr>
                </thead>

                <tbody>
                    ${adminCarriers.map(carrier => `
                        <tr>
                            <td>${carrier.id}</td>
                            <td>${escapeHtml(carrier.name)}</td>
                            <td>${escapeHtml(carrier.phone || "—")}</td>
                            <td>${escapeHtml(carrier.email || "—")}</td>
                            <td>
                                <button
                                    type="button"
                                    class="search-button edit-carrier-button"
                                    data-carrier-id="${carrier.id}">
                                    Редагувати
                                </button>
                            </td>
                        </tr>
                    `).join("")}
                </tbody>
            </table>
        `;

    } catch (error) {
        carriersTable.innerHTML =
            `<p>${escapeHtml(error.message)}</p>`;
    }
}

//доповнення v1.0 — заповнення списку перевізників у формі рейсу
function fillCarrierSelect(selectedId = "") {
    const select = document.getElementById("carrierId");

    if (!select) return;

    select.innerHTML = `
        <option value="">Не обрано</option>

        ${adminCarriers.map(carrier => `
            <option value="${carrier.id}">
                ${escapeHtml(carrier.name)}
            </option>
        `).join("")}
    `;

    select.value = selectedId || "";
}

//доповнення v1.0 — відкрити форму нового рейсу
document.getElementById("newTripButton")
    ?.addEventListener("click", () => {

        resetTripForm();

        tripFormContainer.hidden = false;

        document.getElementById("tripFormTitle").textContent =
            "Створення нового рейсу";

        tripFormContainer.scrollIntoView({
            behavior: "smooth"
        });
    });

//доповнення v1.0 — закрити форму рейсу
document.getElementById("cancelTripEdit")
    ?.addEventListener("click", () => {

        tripFormContainer.hidden = true;
        resetTripForm();
    });

//доповнення v1.0 — редагування або скасування рейсу
adminTripsList.addEventListener("click", async event => {
    const editButton = event.target.closest(".edit-trip-button");
    const cancelButton = event.target.closest(".cancel-trip-button");

    if (cancelButton) {
        const id = cancelButton.dataset.tripId;

        const confirmed = confirm(
            `Ти дійсно хочеш скасувати рейс №${id}? Активні бронювання також будуть скасовані.`
        );

        if (!confirmed) return;

        try {
            const response = await adminFetch(
                `/admin/trips/${id}/cancel`,
                { method: "POST" }
            );

            const result = await response.json().catch(() => ({}));

            if (!response.ok) {
                throw new Error(
                    result.message || "Не вдалося скасувати рейс."
                );
            }

            alert(
                result.message ||
                "Рейс скасовано."
            );

            await refreshAdminData();

        } catch (error) {
            alert(error.message);
        }

        return;
    }

    if (!editButton) return;

    const id = editButton.dataset.tripId;

    try {
        const response = await adminFetch(`/trips/${id}`);

        const trip = await response.json().catch(() => ({}));

        if (!response.ok) {
            throw new Error(
                trip.message || "Не вдалося отримати деталі рейсу."
            );
        }

        document.getElementById("tripId").value = trip.id;
        document.getElementById("fromCity").value = trip.fromCity;
        document.getElementById("toCity").value = trip.toCity;

        document.getElementById("departureAt").value =
            toDateTimeLocal(trip.departureAt);

        document.getElementById("arrivalAt").value =
            toDateTimeLocal(trip.arrivalAt);

        document.getElementById("stops").value =
            trip.stops || "";

        document.getElementById("platform").value =
            trip.platform || "";

        document.getElementById("price").value =
            trip.price;

        document.getElementById("tripType").value =
            trip.tripType || "Local";

        fillCarrierSelect(trip.carrierId);

        document.getElementById("seatNumbers").value =
            (trip.seats || [])
                .map(seat => seat.seatNumber)
                .join(", ");

        document.getElementById("tripFormTitle").textContent =
            `Редагування рейсу №${trip.id}`;

        tripFormMessage.textContent = "";

        tripFormContainer.hidden = false;

        tripFormContainer.scrollIntoView({
            behavior: "smooth"
        });

    } catch (error) {
        alert(error.message);
    }
});

//доповнення v1.0 — створення та редагування рейсу
tripForm.addEventListener("submit", async event => {
    event.preventDefault();

    const id = document.getElementById("tripId").value;
    const seatsText =
        document.getElementById("seatNumbers").value.trim();

    const departureValue =
        document.getElementById("departureAt").value;

    const arrivalValue =
        document.getElementById("arrivalAt").value;

    if (!departureValue || !arrivalValue) {
        tripFormMessage.textContent =
            "Вкажи дату та час відправлення і прибуття.";
        return;
    }

    const departureDate = new Date(departureValue);
    const arrivalDate = new Date(arrivalValue);

    if (arrivalDate <= departureDate) {
        tripFormMessage.textContent =
            "Час прибуття має бути пізніше часу відправлення.";
        return;
    }

    const request = {
        fromCity: document.getElementById("fromCity").value.trim(),
        toCity: document.getElementById("toCity").value.trim(),
        departureAt: departureDate.toISOString(),
        arrivalAt: arrivalDate.toISOString(),
        stops: document.getElementById("stops").value.trim(),
        platform: document.getElementById("platform").value.trim(),
        price: Number(document.getElementById("price").value),

        tripType: document.getElementById("tripType").value,

        carrierId: document.getElementById("carrierId").value
            ? Number(document.getElementById("carrierId").value)
            : null,

        seatNumbers: seatsText
            ? seatsText.split(",").map(item => item.trim()).filter(Boolean)
            : []
    };

    if (!id && request.seatNumbers.length === 0) {
        tripFormMessage.textContent =
            "Для нового рейсу потрібно вказати хоча б одне місце.";
        return;
    }

    const saveButton = document.getElementById("saveTripButton");

    saveButton.disabled = true;
    saveButton.textContent = "Збереження...";
    tripFormMessage.textContent = "";

    try {
        const url = id ? `/trips/${id}` : "/trips";
        const method = id ? "PUT" : "POST";

        const response = await adminFetch(url, {
            method,
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify(request)
        });

        const result = await response.json().catch(() => ({}));

        if (!response.ok) {
            throw new Error(
                result.message || "Не вдалося зберегти рейс."
            );
        }

        alert(
            id
                ? "Рейс успішно оновлено."
                : "Новий рейс успішно створено."
        );

        resetTripForm();
        tripFormContainer.hidden = true;

        await refreshAdminData();

    } catch (error) {
        tripFormMessage.textContent = error.message;
    } finally {
        saveButton.disabled = false;
        saveButton.textContent = "Зберегти рейс";
    }
});

//доповнення v1.0 — очищення форми рейсу
function resetTripForm() {
    tripForm.reset();

    document.getElementById("tripId").value = "";
    document.getElementById("tripType").value = "Local";

    fillCarrierSelect();

    tripFormMessage.textContent = "";
}

//доповнення v1.0 — редагування перевізника
carriersTable.addEventListener("click", event => {
    const button = event.target.closest(".edit-carrier-button");

    if (!button) return;

    const id = Number(button.dataset.carrierId);

    const carrier = adminCarriers.find(item => item.id === id);

    if (!carrier) return;

    document.getElementById("carrierEditId").value = carrier.id;
    document.getElementById("carrierName").value = carrier.name;
    document.getElementById("carrierPhone").value = carrier.phone || "";
    document.getElementById("carrierEmail").value = carrier.email || "";
    document.getElementById("carrierIsActive").checked = carrier.isActive;

    carrierFormMessage.textContent = "";

    carrierForm.scrollIntoView({
        behavior: "smooth"
    });
});

//доповнення v1.0 — створення та редагування перевізника
carrierForm.addEventListener("submit", async event => {
    event.preventDefault();

    const id = document.getElementById("carrierEditId").value;

    const request = {
        name: document.getElementById("carrierName").value.trim(),
        phone: document.getElementById("carrierPhone").value.trim(),
        email: document.getElementById("carrierEmail").value.trim(),
        isActive: document.getElementById("carrierIsActive").checked
    };

    if (!request.name) {
        carrierFormMessage.textContent =
            "Вкажи назву перевізника.";
        return;
    }

    const saveButton =
        document.getElementById("saveCarrierButton");

    saveButton.disabled = true;
    saveButton.textContent = "Збереження...";

    try {
        const response = await adminFetch(
            id ? `/admin/carriers/${id}` : "/admin/carriers",
            {
                method: id ? "PUT" : "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify(request)
            }
        );

        const result = await response.json().catch(() => ({}));

        if (!response.ok) {
            throw new Error(
                result.message || "Не вдалося зберегти перевізника."
            );
        }

        carrierFormMessage.textContent =
            id
                ? "Дані перевізника оновлено."
                : "Перевізника додано.";

        resetCarrierForm();

        await loadCarriers();
        await loadAdminTrips();

    } catch (error) {
        carrierFormMessage.textContent = error.message;
    } finally {
        saveButton.disabled = false;
        saveButton.textContent = "Зберегти перевізника";
    }
});

//доповнення v1.0 — очищення форми перевізника
function resetCarrierForm() {
    carrierForm.reset();

    document.getElementById("carrierEditId").value = "";
    document.getElementById("carrierIsActive").checked = true;

    carrierFormMessage.textContent = "";
}

//доповнення v1.0 — кнопка очищення форми перевізника
document.getElementById("cancelCarrierEdit")
    ?.addEventListener("click", resetCarrierForm);

//доповнення v1.0 — завантаження пасажирів
async function loadPassengers() {
    passengersTable.innerHTML = "<p>Завантаження пасажирів...</p>";

    try {
        const response = await adminFetch("/admin/passengers");

        if (!response.ok) {
            throw new Error("Не вдалося завантажити пасажирів.");
        }

        const passengers = await response.json();

        if (!passengers.length) {
            passengersTable.innerHTML =
                "<p class='empty-message'>Пасажирів поки немає.</p>";
            return;
        }

        passengersTable.innerHTML = `
            <table class="admin-table">
                <thead>
                    <tr>
                        <th>Email</th>
                        <th>Усі бронювання</th>
                        <th>Активні</th>
                        <th>Скасовані</th>
                    </tr>
                </thead>

                <tbody>
                    ${passengers.map(item => `
                        <tr>
                            <td>${escapeHtml(item.email || "—")}</td>
                            <td>${item.totalBookings ?? 0}</td>
                            <td>${item.activeBookings ?? 0}</td>
                            <td>${item.cancelledBookings ?? 0}</td>
                        </tr>
                    `).join("")}
                </tbody>
            </table>
        `;

    } catch (error) {
        passengersTable.innerHTML =
            `<p>${escapeHtml(error.message)}</p>`;
    }
}

//доповнення v1.0 — завантаження всіх бронювань
async function loadBookings() {
    bookingsTable.innerHTML = "<p>Завантаження бронювань...</p>";

    try {
        const response = await adminFetch("/admin/bookings");

        if (!response.ok) {
            throw new Error("Не вдалося завантажити бронювання.");
        }

        const bookings = await response.json();

        if (!bookings.length) {
            bookingsTable.innerHTML =
                "<p class='empty-message'>Бронювань поки немає.</p>";
            return;
        }

        bookingsTable.innerHTML = `
            <table class="admin-table">
                <thead>
                    <tr>
                        <th>Пасажир</th>
                        <th>Маршрут</th>
                        <th>Місце</th>
                        <th>Дата створення</th>
                        <th>Статус</th>
                        <th>Дії</th>
                    </tr>
                </thead>

                <tbody>
                    ${bookings.map(item => `
                        <tr>
                            <td>
                                ${escapeHtml(item.passengerEmail || "Невідомо")}
                            </td>

                            <td>
                                ${escapeHtml(item.trip?.fromCity || "")}
                                —
                                ${escapeHtml(item.trip?.toCity || "")}
                            </td>

                            <td>
                                ${escapeHtml(
                                    item.seat?.seatNumber || item.seatId || "—"
                                )}
                            </td>

                            <td>${formatDate(item.createdAt)}</td>

                            <td>${escapeHtml(item.status || "—")}</td>

                            <td>
                                ${item.status === "Active"
                                    ? `
                                        <button
                                            type="button"
                                            class="cancel-button cancel-booking-button"
                                            data-booking-id="${escapeHtml(item.id)}">
                                            Скасувати
                                        </button>
                                    `
                                    : "—"}
                            </td>
                        </tr>
                    `).join("")}
                </tbody>
            </table>
        `;

    } catch (error) {
        bookingsTable.innerHTML =
            `<p>${escapeHtml(error.message)}</p>`;
    }
}

//доповнення v1.0 — скасування окремого бронювання
bookingsTable.addEventListener("click", async event => {
    const button = event.target.closest(".cancel-booking-button");

    if (!button) return;

    const id = button.dataset.bookingId;

    if (!confirm("Скасувати це бронювання?")) return;

    try {
        const response = await adminFetch(
            `/admin/bookings/${id}/cancel`,
            { method: "POST" }
        );

        const result = await response.json().catch(() => ({}));

        if (!response.ok) {
            throw new Error(
                result.message || "Не вдалося скасувати бронювання."
            );
        }

        alert(result.message || "Бронювання скасовано.");

        await loadBookings();
        await loadDashboard();

    } catch (error) {
        alert(error.message);
    }
});

//доповнення v1.0 — ручне надсилання сповіщень
document.getElementById("notifyForm")
    .addEventListener("submit", async event => {

        event.preventDefault();

        const tripId =
            document.getElementById("notifyTripId").value;

        const resultElement =
            document.getElementById("notifyMessageResult");

        const request = {
            title: document.getElementById("notifyTitle").value.trim(),
            message: document.getElementById("notifyMessage").value.trim()
        };

        if (!tripId) {
            resultElement.textContent = "Оберіть рейс.";
            return;
        }

        try {
            const response = await adminFetch(
                `/admin/trips/${tripId}/notify`,
                {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json"
                    },
                    body: JSON.stringify(request)
                }
            );

            const result = await response.json().catch(() => ({}));

            if (!response.ok) {
                throw new Error(
                    result.message || "Не вдалося надіслати сповіщення."
                );
            }

            resultElement.textContent =
                result.message ||
                `Сповіщення створено для ${result.sent ?? 0} пасажирів.`;

            event.target.reset();

        } catch (error) {
            resultElement.textContent = error.message;
        }
    });

//доповнення v1.0 — оновлення всіх адміністративних даних
async function refreshAdminData() {
    await Promise.all([
        loadDashboard(),
        loadAdminTrips(),
        loadPassengers(),
        loadBookings(),
        loadCarriers()
    ]);
}

//доповнення v1.0 — форматування дати
function formatDate(value) {
    if (!value) return "—";

    return new Date(value).toLocaleString("uk-UA", {
        dateStyle: "short",
        timeStyle: "short"
    });
}

//доповнення v1.0 — форматування ціни
function formatPrice(value) {
    return Number(value || 0).toLocaleString("uk-UA");
}

//доповнення v1.0 — перетворення дати для datetime-local
function toDateTimeLocal(value) {
    const date = new Date(value);
    const offset = date.getTimezoneOffset();

    return new Date(date.getTime() - offset * 60000)
        .toISOString()
        .slice(0, 16);
}

//доповнення v1.0 — захист HTML
function escapeHtml(value) {
    return String(value ?? "").replace(/[&<>"']/g, character => ({
        "&": "&amp;",
        "<": "&lt;",
        ">": "&gt;",
        '"': "&quot;",
        "'": "&#39;"
    })[character]);
}

// Перевірка доступу до адмінпанелі
async function checkAdminAccess() {
    const user = await getCurrentUser();

    if (!user) {
        window.location.href = "/Login";
        return;
    }

    const isAdmin =
        Array.isArray(user.roles) &&
        user.roles.includes("Admin");

    if (!isAdmin) {
        alert("Доступ дозволений тільки адміністратору.");
        window.location.href = "/";
        return;
    }

    await refreshAdminData();
}

// Початкова перевірка та завантаження
void checkAdminAccess();
