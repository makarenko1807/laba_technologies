
function updateNavigation() {
    const token = localStorage.getItem("accessToken");

    const loginNav = document.getElementById("loginNav");
    const registerNav = document.getElementById("registerNav");
    const accountNav = document.getElementById("accountNav");
    const logoutNav = document.getElementById("logoutNav");
    const adminNav = document.getElementById("adminNav");

    if (loginNav) loginNav.style.display = token ? "none" : "inline";
    if (registerNav) registerNav.style.display = token ? "none" : "inline";
    if (accountNav) accountNav.style.display = token ? "inline" : "none";
    if (logoutNav) logoutNav.style.display = token ? "inline" : "none";

    //доповнення v1.0 — посилання на адмінпанель для авторизованих користувачів
    if (adminNav) adminNav.style.display = token ? "inline" : "none";
}

function logout() {
    localStorage.removeItem("accessToken");
    localStorage.removeItem("userEmail");
    window.location.href = "/Login";
}

function getAuthHeaders() {
    const token = localStorage.getItem("accessToken");

    return token
        ? { "Authorization": `Bearer ${token}` }
        : {};
}

document.addEventListener("DOMContentLoaded", updateNavigation);
