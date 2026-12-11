const API_URL = "http://localhost:5100/api";

const loginForm = document.getElementById("loginForm");
const loginMessage = document.getElementById("loginMessage");

loginForm.addEventListener("submit", async function (event) {
    event.preventDefault();

    const email = document.getElementById("email").value.trim();
    const password = document.getElementById("password").value;

    try {
        const response = await fetch(
            `${API_URL}/auth/login?useCookies=false`,            {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    email: email,
                    password: password
                })
            }
        );

        const result = await response.json();

        if (!response.ok) {
            throw new Error(
                result.detail || result.title || "Неправильна пошта або пароль."
            );
        }

        if (!result.accessToken) {
            throw new Error("Сервер не повернув токен авторизації.");
        }

        localStorage.setItem("accessToken", result.accessToken);
        localStorage.setItem("userEmail", email);

        loginMessage.textContent = "Вхід успішний!";

        window.location.href = "/";

    } catch (error) {
        loginMessage.textContent = error.message;
    }
});