
function getAuthHeaders() {
    const token = localStorage.getItem("accessToken");

    return token
        ? { "Authorization": `Bearer ${token}` }
        : {};
}

async function getCurrentUser() {
    const token = localStorage.getItem("accessToken");

    if (!token) {
        return null;
    }

    try {
        const response = await fetch(
            "http://localhost:5100/api/auth/me",
            {
                headers: getAuthHeaders()
            }
        );

        if (!response.ok) {
            return null;
        }

        return await response.json();
    } catch (error) {
        console.error("Помилка перевірки користувача:", error);
        return null;
    }
}

async function updateNavigation() {
    const loginNav = document.getElementById("loginNav");
    const registerNav = document.getElementById("registerNav");
    const accountNav = document.getElementById("accountNav");
    const logoutNav = document.getElementById("logoutNav");
    const adminNav = document.getElementById("adminNav");

    const user = await getCurrentUser();

    const isLoggedIn = user !== null;
    const isAdmin = isLoggedIn &&
        Array.isArray(user.roles) &&
        user.roles.includes("Admin");

    if (loginNav) {
        loginNav.style.display = isLoggedIn ? "none" : "inline";
    }

    if (registerNav) {
        registerNav.style.display = isLoggedIn ? "none" : "inline";
    }

    if (accountNav) {
        accountNav.style.display = isLoggedIn ? "inline" : "none";
    }

    if (logoutNav) {
        logoutNav.style.display = isLoggedIn ? "inline" : "none";
    }

    if (adminNav) {
        adminNav.style.display = isAdmin ? "inline" : "none";
    }
}

function logout() {
    localStorage.removeItem("accessToken");
    localStorage.removeItem("userEmail");

    window.location.href = "/Login";
}

document.addEventListener("DOMContentLoaded", updateNavigation);
