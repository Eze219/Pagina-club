// Utilidades compartidas de Autenticación y Carrito - Club Atlético Huracán
const API_BASE = "";

function getToken() {
  return localStorage.getItem("huracan_token");
}

function getUsuario() {
  try {
    const raw = localStorage.getItem("huracan_user");
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

function setSession(token, usuario) {
  localStorage.setItem("huracan_token", token);
  localStorage.setItem("huracan_user", JSON.stringify(usuario));
}

function logout() {
  localStorage.removeItem("huracan_token");
  localStorage.removeItem("huracan_user");
  window.location.href = "/pages/login.html";
}

async function apiFetch(url, options = {}) {
  const token = getToken();
  const headers = {
    "Content-Type": "application/json",
    ...(options.headers || {})
  };
  if (token) {
    headers["Authorization"] = `Bearer ${token}`;
  }
  const resp = await fetch(API_BASE + url, { ...options, headers });
  const text = await resp.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { data = { message: text }; }

  if (!resp.ok) {
    const msg = data?.message || data?.title || `Error HTTP ${resp.status}`;
    throw new Error(msg);
  }
  return data;
}

// Carrito persistente en localStorage
function getCarrito() {
  try {
    return JSON.parse(localStorage.getItem("huracan_carrito") || "[]");
  } catch {
    return [];
  }
}

function saveCarrito(carrito) {
  localStorage.setItem("huracan_carrito", JSON.stringify(carrito));
  actualizarBadgeCarrito();
}

function agregarAlCarrito(producto) {
  const carrito = getCarrito();
  const idx = carrito.findIndex(i => i.productoId === producto.id);
  if (idx >= 0) {
    if (carrito[idx].cantidad < producto.stock) {
      carrito[idx].cantidad += 1;
    }
  } else {
    carrito.push({
      productoId: producto.id,
      nombre: producto.nombre,
      precio: Number(producto.precio),
      imagenUrl: producto.imagenUrl,
      cantidad: 1
    });
  }
  saveCarrito(carrito);
}

function actualizarBadgeCarrito() {
  const badge = document.getElementById("cartBadge");
  if (!badge) return;
  const totalItems = getCarrito().reduce((acc, i) => acc + i.cantidad, 0);
  badge.textContent = totalItems;
  badge.style.display = totalItems > 0 ? "inline-flex" : "none";
}

// Inyectar acceso a Login / Admin en el navbar existente
document.addEventListener("DOMContentLoaded", () => {
  const navUl = document.querySelector("header nav ul");
  if (navUl) {
    const user = getUsuario();
    const liUser = document.createElement("li");
    if (user) {
      const destino = user.rol === "Admin" ? "/pages/admin.html" : "/pages/login.html";
      const icono = user.rol === "Admin" ? "fa-user-shield" : "fa-user-check";
      const label = user.rol === "Admin" ? `Admin (${user.nombre})` : user.nombre;
      liUser.innerHTML = `
        <a href="${destino}">
          <i class="fa-solid ${icono}"></i>
          <span class="tooltip">${label}</span>
        </a>`;
    } else {
      liUser.innerHTML = `
        <a href="/pages/login.html">
          <i class="fa-solid fa-right-to-bracket"></i>
          <span class="tooltip">Ingresar</span>
        </a>`;
    }
    navUl.appendChild(liUser);
  }
  actualizarBadgeCarrito();
});
