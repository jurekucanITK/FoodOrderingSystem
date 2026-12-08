const $ = selector => document.querySelector(selector);
const money = new Intl.NumberFormat("sl-SI", { style: "currency", currency: "EUR" });
const date = new Intl.DateTimeFormat("sl-SI", { dateStyle: "medium", timeStyle: "short" });
const auth = $("#auth");
const login = $("#login");
const register = $("#register");
const reviews = $("#reviews");
const tokenKey = "food-ordering-token";

let token = sessionStorage.getItem(tokenKey);
let userId = null;
let dishes = [];
let categories = [];
let activeCategory = null;
let cart = [];
let cartBusy = false;
let cartFailed = false;
let reviewedDish = null;

function element(tag, text, className) {
  const node = document.createElement(tag);
  if (text !== undefined) node.textContent = text;
  if (className) node.className = className;
  return node;
}

function button(label, action, className = "secondary") {
  const node = element("button", label, className);
  node.type = "button";
  node.addEventListener("click", action);
  return node;
}

function notify(text, error = true) {
  Toastify({
    text,
    escapeMarkup: true,
    close: true,
    duration: 4500,
    gravity: "top",
    position: "right",
    ariaLive: "polite",
    style: { background: error ? "var(--ink-black)" : "var(--blue-slate)" }
  }).showToast();
}

function userIdFromToken(value) {
  // Brskalnik potrebuje ID za naslov zahtevka. Podpis preverita gateway in storitev.
  const part = value.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
  const payload = JSON.parse(atob(part));
  const id = Number(payload.sub);
  if (!Number.isSafeInteger(id) || id < 1) throw new Error("Invalid token");
  return id;
}

function openLogin() {
  setAuthForm(false);
  if (location.hash !== "#login") location.hash = "login";
  if (!auth.open) auth.showModal();
}

function setAuthForm(registration) {
  login.hidden = registration;
  register.hidden = !registration;
  $("#auth-title").textContent = registration ? "Ustvari račun" : "Prijava";
  $("#switch-auth").textContent = registration ? "Nazaj na prijavo" : "Ustvari račun";
}

function endSession() {
  token = null;
  userId = null;
  sessionStorage.removeItem(tokenKey);
  cart = [];
  cartFailed = false;
  $("#session-button").textContent = "Prijava";
  if (reviews.open) reviews.close();
  reviewedDish = null;
  $("#review-list").replaceChildren();
  $("#orders").replaceChildren();
  $("#account").replaceChildren();
  renderMenu();
  renderCart();
  showPage();
}

async function api(path, method = "GET", data) {
  const requestToken = token;
  const headers = {};
  if (requestToken) headers.Authorization = "Bearer " + requestToken;
  if (data !== undefined) headers["Content-Type"] = "application/json";

  let response;
  try {
    response = await fetch("/api/" + path, { method, headers, body: JSON.stringify(data) });
  } catch (error) {
    notify("Povezava s strežnikom ni uspela.");
    throw error;
  }

  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    const validation = Object.values(body.errors ?? {}).flat()[0];
    const message = typeof body.detail === "string" ? body.detail : validation ?? "Zahteva ni uspela.";
    if (response.status === 401 && token === requestToken) {
      endSession();
      openLogin();
    }
    notify(message);
    throw Object.assign(new Error(message), { status: response.status });
  }
  return response.status === 204 ? undefined : response.json();
}

function cartPath() {
  return `cart/${userId}`;
}

function renderMenu() {
  const filters = $("#categories");
  const menu = $("#menu");
  filters.replaceChildren();
  menu.replaceChildren();

  for (const category of [{ id: null, name: "Vse jedi" }, ...categories]) {
    const filter = button(category.name, () => {
      activeCategory = category.id;
      renderMenu();
      filters.querySelector('[aria-pressed="true"]').focus();
    });
    filter.setAttribute("aria-pressed", String(activeCategory === category.id));
    filters.append(filter);
  }

  const visible = dishes.filter(dish => activeCategory === null || dish.categoryId === activeCategory);
  for (const dish of visible) {
    const card = element("article", undefined, "card dish");
    const category = categories.find(category => category.id === dish.categoryId);
    const actions = element("div", undefined, "row dish-actions");
    const add = button(dish.isAvailable ? "Dodaj" : "Ni na voljo", () => {
      if (!userId) return openLogin();
      const current = cart.find(item => item.dishId === dish.id);
      if (current) {
        return changeCart(() => api(`${cartPath()}/items/${current.id}`, "PUT", { quantity: current.quantity + 1 }));
      }
      return changeCart(() => api(`${cartPath()}/items`, "POST", { dishId: dish.id, quantity: 1 }));
    }, "add");
    add.disabled = !dish.isAvailable || cartBusy || cartFailed;
    add.setAttribute("aria-label", dish.isAvailable ? `Dodaj ${dish.name}` : `${dish.name} ni na voljo`);
    const controls = element("div", undefined, "actions");
    controls.append(button("Ocene", () => openReviews(dish), "text-button"), add);
    actions.append(element("strong", money.format(dish.price)), controls);
    card.append(element("p", category?.name ?? "", "dish-category"), element("h3", dish.name),
      element("p", dish.description), actions);
    menu.append(card);
  }
  if (!visible.length) menu.append(element("p", "Tu trenutno ni jedi.", "muted"));
}

function renderCart() {
  const list = $("#cart-items");
  const count = $("#cart-count");
  const summary = $("#cart-summary");
  const message = $("#cart-message");
  list.replaceChildren();
  count.hidden = summary.hidden = cart.length === 0;
  count.textContent = cart.reduce((total, item) => total + item.quantity, 0);
  $("#clear").disabled = cartBusy;
  $("#cart-login").hidden = Boolean(userId);

  if (!userId) message.textContent = "Za uporabo košarice se prijavi.";
  else if (cartFailed) message.textContent = "Košarice ni bilo mogoče naložiti.";
  else if (cartBusy) message.textContent = "Posodabljanje košarice …";
  else message.textContent = cart.length ? "" : "Košarica je prazna.";
  message.hidden = !message.textContent;
  if (cartFailed && userId) {
    const row = element("li");
    row.append(button("Poskusi znova", () => changeCart()));
    list.append(row);
  }

  let total = 0;
  let allPricesKnown = true;
  for (const item of cart) {
    const dish = dishes.find(dish => dish.id === item.dishId);
    if (dish) total += dish.price * item.quantity;
    else allPricesKnown = false;

    const name = dish?.name ?? `Jed ${item.dishId}`;
    const row = element("li");
    const controls = element("div", undefined, "actions");
    const quantity = element("input");
    quantity.type = "number";
    quantity.min = "1";
    quantity.max = "2147483647";
    quantity.required = true;
    quantity.value = item.quantity;
    quantity.disabled = cartBusy;
    quantity.setAttribute("aria-label", `Količina za ${name}`);

    const save = button("Shrani", () => {
      if (!quantity.reportValidity()) return;
      const value = quantity.valueAsNumber;
      return changeCart(() => api(`${cartPath()}/items/${item.id}`, "PUT", { quantity: value }));
    });
    const remove = button("Odstrani", () => changeCart(() => api(`${cartPath()}/items/${item.id}`, "DELETE")));
    save.disabled = remove.disabled = cartBusy;
    controls.append(quantity, save, remove);
    row.append(element("strong", name), controls);
    list.append(row);
  }
  $("#total").textContent = allPricesKnown ? `Skupaj ${money.format(total)}` : "Skupna cena ni na voljo.";
}

async function changeCart(action = () => {}) {
  if (cartBusy || !userId) return;
  const startedWith = token;
  cartBusy = true;
  cartFailed = false;
  renderMenu();
  renderCart();
  try {
    await action();
  } catch {
    // Po neuspelem zapisu ponovno preberemo trenutno stanje košarice.
  }
  try {
    if (token === startedWith) {
      const updated = await api(cartPath());
      if (token === startedWith) cart = updated;
    }
  } catch {
    if (token === startedWith) cartFailed = true;
  } finally {
    cartBusy = false;
    renderMenu();
    renderCart();
    if (token && token !== startedWith) changeCart();
  }
}

async function loadReviews(dish) {
  const list = $("#review-list");
  list.replaceChildren(element("li", "Nalaganje ocen …"));
  try {
    const result = await api(`reviews/dish/${dish.id}`);
    if (reviewedDish !== dish || !reviews.open) return;
    list.replaceChildren();
    for (const review of result) {
      const row = element("li");
      row.append(element("strong", `${review.rating}/5`));
      if (review.comment) row.append(element("p", review.comment));
      list.append(row);
    }
    if (!result.length) list.append(element("li", "Ta jed še nima ocen."));
  } catch {
    list.replaceChildren(element("li", "Ocen ni bilo mogoče naložiti."));
  }
}

function openReviews(dish) {
  if (!userId) return openLogin();
  reviewedDish = dish;
  $("#reviews-title").textContent = `Ocene · ${dish.name}`;
  $("#review-form").reset();
  if (!reviews.open) reviews.showModal();
  loadReviews(dish);
}

const statusLabel = {
  Pending: "V obdelavi", Confirmed: "Potrjeno", Preparing: "V pripravi",
  OnTheWay: "Na poti", Delivered: "Dostavljeno", Cancelled: "Preklicano"
};

async function showDelivery(orderId, destination, trigger) {
  trigger.disabled = true;
  destination.textContent = "Nalaganje dostave …";
  try {
    const delivery = await api(`deliveries/order/${orderId}`);
    const state = statusLabel[delivery.status] ?? delivery.status;
    destination.textContent = delivery.status === "Delivered"
      ? state
      : `${state} · predvidoma ${delivery.estimatedTime} min · ${delivery.address}`;
  } catch (error) {
    destination.textContent = error.status === 404 ? "Za to naročilo dostava še ni evidentirana." : "Dostava ni na voljo.";
  } finally {
    trigger.disabled = false;
  }
}

async function loadOrders(destination) {
  const startedWith = token;
  destination.replaceChildren(element("p", "Nalaganje naročil …"));
  try {
    const orders = await api(`orders/user/${userId}`);
    if (token !== startedWith) return;
    destination.replaceChildren();

    for (const order of orders) {
      const card = element("article", undefined, "order card");
      const heading = element("div", undefined, "row");
      heading.append(element("h2", `Naročilo #${order.id}`), element("span", statusLabel[order.status] ?? order.status, "pill"));
      const list = element("ul", undefined, "items");
      for (const item of order.items) {
        list.append(element("li", `${item.quantity} × ${item.dishName} · ${money.format(item.priceAtOrder * item.quantity)}`));
      }
      const delivery = element("p", undefined, "muted");
      delivery.setAttribute("aria-live", "polite");
      const tracking = button("Preveri dostavo", () => showDelivery(order.id, delivery, tracking));
      card.append(heading, element("p", date.format(new Date(order.createdAt)), "muted"), list,
        element("p", `Skupaj ${money.format(order.totalPrice)}`, "cart-total"), tracking, delivery);
      destination.append(card);
    }
    if (!orders.length) destination.append(element("p", "Zgodovina naročil je prazna.", "muted"));
  } catch {
    if (token === startedWith) destination.replaceChildren(element("p", "Naročil ni bilo mogoče naložiti."));
  }
}

async function loadAccount(destination) {
  const startedWith = token;
  destination.replaceChildren(element("p", "Nalaganje računa …"));
  try {
    const user = await api(`users/${userId}`);
    if (token !== startedWith) return;
    destination.replaceChildren(
      element("h2", `${user.firstName} ${user.lastName}`),
      element("p", user.email),
      element("p", user.phoneNumber),
      element("p", `${user.address}, ${user.postalCode} ${user.city}`)
    );
  } catch {
    if (token === startedWith) destination.replaceChildren(element("p", "Podatkov računa ni bilo mogoče naložiti."));
  }
}

function showPage() {
  const hash = location.hash.slice(1);
  const page = ["orders", "account"].includes(hash) ? hash : "menu";
  for (const name of ["menu", "orders", "account"]) {
    $(`#${name}-page`).hidden = name !== page;
    const link = $(`[data-page="${name}"]`);
    if (name === page) link.setAttribute("aria-current", "page");
    else link.removeAttribute("aria-current");
  }
  if (page === "menu") return;
  const view = $(`#${page}`);
  if (!userId) {
    view.replaceChildren(element("p", "Za ogled se prijavi."), button("Prijava", openLogin));
  } else if (page === "orders") {
    loadOrders(view);
  } else {
    loadAccount(view);
  }
}

async function signIn(credentials) {
  const result = await api("auth/login", "POST", credentials);
  userId = userIdFromToken(result.token);
  token = result.token;
  sessionStorage.setItem(tokenKey, token);
  $("#session-button").textContent = "Odjava";
  login.reset();
  register.reset();
  auth.close();
  showPage();
  changeCart();
}

async function submit(form, action) {
  const send = form.querySelector('button[type="submit"]');
  send.disabled = true;
  try {
    await action(Object.fromEntries(new FormData(form)));
  } catch {
    // Napake zahtevka so že prikazane kot obvestila.
  } finally {
    send.disabled = false;
  }
}

login.addEventListener("submit", event => {
  event.preventDefault();
  submit(login, signIn);
});
register.addEventListener("submit", event => {
  event.preventDefault();
  submit(register, async fields => {
    await api("users", "POST", fields);
    await signIn({ email: fields.email, password: fields.password });
  });
});
$("#review-form").addEventListener("submit", event => {
  event.preventDefault();
  const dish = reviewedDish;
  submit(event.currentTarget, async fields => {
    await api("reviews", "POST", { dishId: dish.id, rating: Number(fields.rating), comment: fields.comment });
    if (reviewedDish === dish && reviews.open) {
      $("#review-form").reset();
      notify("Ocena je objavljena.", false);
      await loadReviews(dish);
    }
  });
});
$("#clear").addEventListener("click", () => changeCart(() => api(cartPath(), "DELETE")));
$("#session-button").addEventListener("click", () => userId ? endSession() : openLogin());
$("#close-auth").addEventListener("click", () => auth.close());
$("#switch-auth").addEventListener("click", () => setAuthForm(register.hidden));
$("#close-reviews").addEventListener("click", () => reviews.close());
auth.addEventListener("close", () => {
  if (location.hash === "#login") history.replaceState(null, "", "#menu");
});
window.addEventListener("hashchange", () => {
  showPage();
  if (location.hash === "#login" && !userId && !auth.open) openLogin();
});

async function load() {
  if (token) {
    try {
      userId = userIdFromToken(token);
      $("#session-button").textContent = "Odjava";
    } catch {
      endSession();
      openLogin();
      notify("Invalid token");
    }
  }
  showPage();
  if (location.hash === "#login" && !userId && !auth.open) openLogin();
  if (userId) changeCart();
  const [menuResult, categoryResult] = await Promise.allSettled([api("dishes"), api("categories")]);
  if (categoryResult.status === "fulfilled") categories = categoryResult.value;
  if (menuResult.status === "fulfilled") {
    dishes = menuResult.value;
    renderMenu();
    renderCart();
  } else {
    $("#menu").replaceChildren(element("p", "Menija ni bilo mogoče naložiti.", "muted"), button("Poskusi znova", load));
  }
}

load();
