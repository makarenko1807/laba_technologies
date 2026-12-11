function updateNavigation() {
    const token = localStorage.getItem("accessToken");

    document.getElementById("loginNav").style.display =
        token ? "none" : "inline";

    document.getElementById("registerNav").style.display =
        token ? "none" : "inline";

    document.getElementById("accountNav").style.display =
        token ? "inline" : "none";

    document.getElementById("logoutNav").style.display =
        token ? "inline" : "none";
}

function logout() {
    localStorage.removeItem("accessToken");
    localStorage.removeItem("userEmail");

    window.location.href = "/Login";
}

document.addEventListener("DOMContentLoaded", updateNavigation);
function getAuthHeaders() {
    const token = localStorage.getItem("accessToken");

    return token
        ? { "Authorization": `Bearer ${token}` }
        : {};
}