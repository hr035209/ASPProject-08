
﻿
(function () {
    const card = document.getElementById("authCard");
    if (!card) return;

    const loginForm = document.getElementById("loginForm");
    const registerForm = document.getElementById("registerForm");
    const roleBtns = card.querySelectorAll(".role-btn");
    const modeBtns = card.querySelectorAll(".mode-btn");

    let role = card.dataset.role;
    let tab = card.dataset.tab;

    function render() {
        roleBtns.forEach(b => b.classList.toggle("active", b.dataset.role === role));
        modeBtns.forEach(b => b.classList.toggle("active", b.dataset.tab === tab));

        loginForm.classList.toggle("d-none", tab !== "login");
        registerForm.classList.toggle("d-none", tab !== "register");

        card.querySelectorAll(".role-input").forEach(i => (i.value = role));
        card.querySelectorAll(".role-label").forEach(l => (l.textContent = role));
    }

    function clearAlert() {
        const alert = document.getElementById("authAlert");
        if (alert) alert.remove();
    }

    roleBtns.forEach(b =>
        b.addEventListener("click", () => {
            role = b.dataset.role;
            clearAlert();
            render();
        })
    );

    modeBtns.forEach(b =>
        b.addEventListener("click", () => {
            tab = b.dataset.tab;
            clearAlert();
            render();
        })
    );

    render();
})();