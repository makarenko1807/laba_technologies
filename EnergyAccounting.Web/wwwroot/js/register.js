const API_URL = "http://localhost:5100/api";

const registerForm = document.getElementById("registerForm");
const registerMessage = document.getElementById("registerMessage");

registerForm.addEventListener("submit", async function (event) {
    event.preventDefault();

    const email = document.getElementById("email").value.trim();
    const password = document.getElementById("password").value;
    const confirmPassword =
        document.getElementById("confirmPassword").value;

    if (password !== confirmPassword) {
        registerMessage.textContent = "Паролі не збігаються.";
        return;
    }

    try {
        const response = await fetch(`${API_URL}/auth/register`, {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                email: email,
                password: password
            })
        });

        if (!response.ok) {
            const error = await response.json();

            const messages = error.errors
                ? Object.values(error.errors).flat().join(" ")
                : error.detail || error.title || "Не вдалося зареєструватися.";

            throw new Error(messages);
        }

        const roleResponse = await fetch(
            `${API_URL}/auth/assign-passenger?email=${encodeURIComponent(email)}`,
            {
                method: "POST"
            }
        );

        if (!roleResponse.ok) {
            throw new Error("Обліковий запис створено, але не вдалося призначити роль.");
        }

        registerMessage.textContent =
            "Реєстрація успішна! Тепер увійдіть у свій обліковий запис.";

        registerForm.reset();

    } catch (error) {
        registerMessage.textContent = error.message;
    }
});