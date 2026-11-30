const userSelect = document.querySelector("#user");
const menu = document.querySelector("#menu");
const cart = document.querySelector("#cart-items");
const clear = document.querySelector("#clear");
const total = document.querySelector("#total");
const status = document.querySelector("#status");
const euros = new Intl.NumberFormat("sl-SI", { style: "currency", currency: "EUR" });

let dishes = [];
let items = [];
let busy = false;

async function api(path, method = "GET", data) {
  const options = { method };
  if (data !== undefined) {
    options.headers = { "Content-Type": "application/json" };
    options.body = JSON.stringify(data);
  }
  const response = await fetch("/api/" + path, options);
  if (!response.ok) {
    const error = await response.json().catch(() => ({}));
    throw new Error(typeof error.detail === "string" ? error.detail : "Zahteva ni uspela.");
  }
  return response.status === 204 ? undefined : response.json();
}

function element(tag, text, className) {
  const node = document.createElement(tag);
  if (text !== undefined) node.textContent = text;
  if (className) node.className = className;
  return node;
}

function button(label, action, disabled = false, style) {
  const control = element("button", label, style);
  control.type = "button";
  control.disabled = disabled || busy;
  control.addEventListener("click", action);
  return control;
}

function cartPath() {
  return `cart/${userSelect.value}`;
}

function render() {
  menu.replaceChildren();
  cart.replaceChildren();
  clear.disabled = busy || items.length === 0;
  let subtotal = 0;
  let allPricesKnown = true;
  total.hidden = items.length === 0;

  for (const dish of dishes) {
    const article = element("article");
    const actions = element("div", undefined, "actions");
    const add = button(dish.isAvailable ? "Dodaj" : "Ni na voljo", () => changeCart(async () => {
      const current = items.find(item => item.dishId === dish.id);
      if (current) {
        await api(`${cartPath()}/items/${current.id}`, "PUT", { quantity: current.quantity + 1 });
      } else {
        await api(`${cartPath()}/items`, "POST", { dishId: dish.id, quantity: 1 });
      }
    }), !dish.isAvailable || !userSelect.value);
    actions.append(element("strong", euros.format(dish.price)), add);
    article.append(element("h3", dish.name), element("p", dish.description), actions);
    menu.append(article);
  }
  if (!dishes.length) menu.append(element("p", "Meni je prazen."));

  for (const item of items) {
    const dish = dishes.find(dish => dish.id === item.dishId);
    if (dish) {
      subtotal += dish.price * item.quantity;
    } else {
      allPricesKnown = false;
    }

    const name = dish?.name ?? `Jed ${item.dishId}`;
    const row = element("li");
    const actions = element("div", undefined, "actions");
    const quantity = element("input");
    quantity.type = "number";
    quantity.min = "1";
    quantity.max = "2147483647";
    quantity.required = true;
    quantity.value = item.quantity;
    quantity.disabled = busy;
    quantity.setAttribute("aria-label", `Količina za ${name}`);

    const save = button("Shrani", () => {
      if (!quantity.reportValidity()) return;
      const value = quantity.valueAsNumber;
      changeCart(() => api(`${cartPath()}/items/${item.id}`, "PUT", { quantity: value }));
    });
    const remove = button("Odstrani", () => {
      changeCart(() => api(`${cartPath()}/items/${item.id}`, "DELETE"));
    }, false, "secondary");
    actions.append(quantity, save, remove);
    row.append(element("strong", name), actions);
    cart.append(row);
  }
  if (!items.length) cart.append(element("li", "Košarica je prazna."));
  total.textContent = allPricesKnown ? `Skupaj ${euros.format(subtotal)}` : "Skupna cena ni na voljo.";
}

async function changeCart(action) {
  if (busy) return;
  busy = true;
  userSelect.disabled = true;
  status.textContent = "";
  render();

  try {
    await action();
  } catch (error) {
    status.textContent = error.message;
  }
  try {
    items = userSelect.value ? await api(cartPath()) : [];
  } catch (error) {
    items = [];
    status.textContent = error.message;
  } finally {
    busy = false;
    userSelect.disabled = !userSelect.value;
    render();
  }
}

userSelect.addEventListener("change", () => {
  items = [];
  changeCart(() => {});
});
clear.addEventListener("click", () => changeCart(() => api(cartPath(), "DELETE")));

async function load() {
  const [menuResult, usersResult] = await Promise.allSettled([api("dishes"), api("users")]);
  if (menuResult.status === "fulfilled") dishes = menuResult.value;
  if (usersResult.status === "fulfilled" && usersResult.value.length) {
    userSelect.replaceChildren();
    for (const user of usersResult.value) {
      const option = element("option", `${user.firstName} ${user.lastName}`);
      option.value = user.id;
      userSelect.append(option);
    }
    await changeCart(() => {});
  } else {
    userSelect.options[0].textContent = "Uporabniki niso na voljo";
    status.textContent = usersResult.reason?.message ?? "";
  }
  if (menuResult.status === "rejected") status.textContent = menuResult.reason.message;
  render();
}

load();
