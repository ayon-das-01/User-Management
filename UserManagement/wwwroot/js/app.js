const banner = document.getElementById("banner");
const authSection = document.getElementById("authSection");
const adminSection = document.getElementById("adminSection");
const btnLogout = document.getElementById("btnLogout");
const loginForm = document.getElementById("loginForm");
const registerForm = document.getElementById("registerForm");
const tabLogin = document.getElementById("tabLogin");
const tabRegister = document.getElementById("tabRegister");
const usersBody = document.getElementById("usersBody");
const selectAll = document.getElementById("selectAll");
const btnBlock = document.getElementById("btnBlock");
const btnUnblock = document.getElementById("btnUnblock");
const btnDelete = document.getElementById("btnDelete");
const btnDeleteUnverified = document.getElementById("btnDeleteUnverified");

[...document.querySelectorAll('[data-bs-toggle="tooltip"]')].forEach(
    (el) => new bootstrap.Tooltip(el)
);

function escapeHtml(value) {
    return String(value ?? "")
        .replaceAll("&", "&amp;")
        .replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;")
        .replaceAll('"', "&quot;")
        .replaceAll("'", "&#39;");
}

function formatLocalTime(value) {
    if (!value) return "Never";
    const normalized =
        typeof value === "string" && !/(?:Z|[+-]\d{2}:?\d{2})$/i.test(value)
            ? `${value}Z`
            : value;
    const date = new Date(normalized);
    return Number.isNaN(date.getTime()) ? "Never" : date.toLocaleString();
}

function showBanner(type, text, linkUrl = null, linkLabel = "Click here to verify") {
    banner.className = `alert alert-${type}`;
    banner.textContent = text;

    if (linkUrl) {
        try {
            const parsed = new URL(linkUrl, window.location.origin);
            if (parsed.protocol === "http:" || parsed.protocol === "https:") {
                const link = document.createElement("a");
                link.href = parsed.href;
                link.target = "_blank";
                link.rel = "noopener noreferrer";
                link.className = "alert-link ms-2";
                link.textContent = linkLabel;
                banner.appendChild(link);
            }
        } catch {

        }
    }

    banner.classList.remove("d-none");
}

function showAuth() {
    authSection.classList.remove("d-none");
    adminSection.classList.add("d-none");
    btnLogout.classList.add("d-none");
}

function showAdmin() {
    authSection.classList.add("d-none");
    adminSection.classList.remove("d-none");
    btnLogout.classList.remove("d-none");
}

tabLogin.addEventListener("click", () => {
    tabLogin.classList.add("active");
    tabRegister.classList.remove("active");
    loginForm.classList.remove("d-none");
    registerForm.classList.add("d-none");
});

tabRegister.addEventListener("click", () => {
    tabRegister.classList.add("active");
    tabLogin.classList.remove("active");
    registerForm.classList.remove("d-none");
    loginForm.classList.add("d-none");
});

function selectedIds() {
    return [...document.querySelectorAll(".row-check:checked")].map((c) => c.value);
}

function syncToolbar() {
    const checks = [...document.querySelectorAll(".row-check")];
    const count = checks.filter((c) => c.checked).length;
    selectAll.checked = checks.length > 0 && count === checks.length;
    selectAll.indeterminate = count > 0 && count < checks.length;
    btnBlock.disabled = btnUnblock.disabled = btnDelete.disabled = count === 0;
}

selectAll.addEventListener("change", () => {
    document.querySelectorAll(".row-check").forEach((c) => {
        c.checked = selectAll.checked;
    });
    syncToolbar();
});

async function loadUsers() {
    try {
        const res = await fetch("/api/users", { credentials: "include" });
        if (res.status === 401) {
            showAuth();
            return;
        }
        if (!res.ok) {
            showBanner("danger", "Failed to load users.");
            return;
        }
        const users = await res.json();
        usersBody.innerHTML = users
            .map(
                (u) => `
            <tr>
              <td class="text-center">
                <input type="checkbox" class="form-check-input row-check" value="${escapeHtml(u.id)}" aria-label="Select ${escapeHtml(u.email)}" />
              </td>
              <td>${escapeHtml(u.name)}</td>
              <td>${escapeHtml(u.email)}</td>
              <td>${escapeHtml(formatLocalTime(u.lastLoginAt))}</td>
              <td>${escapeHtml(u.status)}</td>
            </tr>
          `
            )
            .join("");
        document.querySelectorAll(".row-check").forEach((c) => c.addEventListener("change", syncToolbar));
        showAdmin();
        syncToolbar();
    } catch {
        showBanner("danger", "Network error while loading users.");
    }
}

loginForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    const res = await fetch("/api/auth/login", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "include",
        body: JSON.stringify({
            email: document.getElementById("loginEmail").value,
            password: document.getElementById("loginPassword").value
        })
    });
    const data = await res.json().catch(() => ({}));
    if (!res.ok) return showBanner("danger", data.message || "Login failed.");
    banner.classList.add("d-none");
    await loadUsers();
});

registerForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    const res = await fetch("/api/auth/register", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "include",
        body: JSON.stringify({
            name: document.getElementById("regName").value,
            email: document.getElementById("regEmail").value,
            password: document.getElementById("regPassword").value
        })
    });
    const data = await res.json().catch(() => ({}));
    if (!res.ok) return showBanner("danger", data.message || "Registration failed.");
    showBanner("success", data.message || "Registration successful!", data.verifyLink);
    registerForm.reset();
});

async function runBulk(url, ids) {
    const res = await fetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "include",
        body: JSON.stringify({ ids })
    });
    const data = await res.json().catch(() => ({}));
    if (res.status === 401 || data.redirectToLogin) {
        showAuth();
        showBanner("warning", data.message || "Session ended. Please sign in again.");
        return;
    }
    if (!res.ok) return showBanner("danger", data.message || "Action failed.");
    showBanner("success", data.message || "Done.");
    await loadUsers();
}

btnBlock.addEventListener("click", () => runBulk("/api/users/block", selectedIds()));
btnUnblock.addEventListener("click", () => runBulk("/api/users/unblock", selectedIds()));
btnDelete.addEventListener("click", () => runBulk("/api/users/delete", selectedIds()));
btnDeleteUnverified.addEventListener("click", () => runBulk("/api/users/delete-unverified", []));

btnLogout.addEventListener("click", async () => {
    await fetch("/api/auth/logout", { method: "POST", credentials: "include" });
    showAuth();
});

loadUsers();